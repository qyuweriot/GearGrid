using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class PlayerController : MonoBehaviour
{
    private Vector3 baseScale;
    private Tween scaleTween;
    private readonly VisualFeedback feedback = new VisualFeedback();
    private readonly List<GameObject> effects = new List<GameObject>();
    private Sprite squareSprite;
    private Texture2D squareTexture;
    private SpriteRenderer playerRenderer;
    private Color baseColor;
    private bool isStuck;
    private Tween stuckColorTween;
    private Tween stuckScaleTween;
    public Color Color => baseColor;

    private void Awake()
    {
        playerRenderer = GetComponentInChildren<SpriteRenderer>();
        baseColor = playerRenderer.color;
        baseScale = transform.localScale;
    }

    public void SetStuck(bool stuck)
    {
        if (isStuck == stuck) return;
        isStuck = stuck;
        stuckColorTween?.Kill();
        stuckScaleTween?.Kill();
        stuckColorTween = null;
        stuckScaleTween = null;
        if (stuck)
        {
            ResetScale();
            feedback.ResetColor(playerRenderer);
            stuckColorTween = playerRenderer.DOColor(UnityEngine.Color.Lerp(baseColor, GameConfig.StuckGray, GameConfig.StuckGrayMix),
                GameConfig.StuckDuration).SetEase(Ease.OutQuad).SetLink(gameObject);
            stuckScaleTween = transform.DOScale(baseScale * GameConfig.StuckScale, GameConfig.StuckDuration)
                .SetEase(Ease.OutQuad).SetLink(gameObject);
        }
        else
        {
            if (playerRenderer != null) playerRenderer.color = baseColor;
            transform.localScale = baseScale;
        }
    }

    public void Init(StateOriginator state)
    {
        Cleanup();
        StageManager.ApplyTransform(transform, state.py, state.px, GameConfig.PlayerScale);
        baseScale = transform.localScale;
    }

    public void PlayIntro(float total)
    {
        ResetScale();
        transform.localScale = Vector3.zero;
        float duration = VisualFeedback.IntroItemDuration(total);
        scaleTween = transform.DOScale(baseScale, duration).SetDelay(total - duration)
            .SetEase(Ease.OutBack).SetLink(gameObject, LinkBehaviour.KillOnDisable);
    }

    public void FlashUndo()
    {
        foreach (var renderer in GetComponentsInChildren<SpriteRenderer>()) feedback.Flash(renderer);
    }

    public void Move(MoveResult step, MoveAnimator animator, float duration)
    {
        ResetScale();
        Vector3 target = StageManager.CellToWorld(step.toY, step.toX);
        animator.Join(transform.DOMove(target, duration).SetEase(Ease.InOutQuad)
            .OnStart(() =>
            {
                ResetScale();
                if (step.fromIce) CreateTrail();
                transform.localScale = DirectionScale(step.dx, 1 + GameConfig.PlayerStretch, GameConfig.PlayerStretchCross);
            })
            .OnComplete(() =>
            {
                transform.localScale = DirectionScale(step.dx, 1 - GameConfig.PlayerSquash, 1 + GameConfig.PlayerSquash);
                scaleTween = transform.DOScale(baseScale, GameConfig.PlayerSquashDuration).SetLink(gameObject);
            }));
    }

    private Vector3 DirectionScale(int x, float along, float across) =>
        Vector3.Scale(baseScale, x != 0 ? new Vector3(along, across, 1) : new Vector3(across, along, 1));

    public void ReboundMove(int x, int y, MoveAnimator animator)
    {
        ResetScale();
        animator.Join(transform.DOPunchPosition(
            StageManager.GridToWorld(y, x) * GameConfig.PlayerReboundOffset,
            GameConfig.ReboundDuration).SetEase(Ease.InOutQuad));
    }

    private SpriteRenderer CreateEffect(string name, Sprite sprite, Color color)
    {
        var obj = new GameObject(name, typeof(SpriteRenderer));
        effects.Add(obj);
        var renderer = obj.GetComponent<SpriteRenderer>();
        var source = GetComponentInChildren<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder;
        obj.transform.position = source.transform.position;
        obj.transform.rotation = source.transform.rotation;
        obj.transform.localScale = source.transform.lossyScale;
        return renderer;
    }

    private void CreateTrail()
    {
        var source = GetComponentInChildren<SpriteRenderer>();
        Color color = baseColor;
        color.a = GameConfig.TrailAlpha;
        var trail = CreateEffect("IceTrail", source.sprite, color);
        trail.DOFade(0, GameConfig.TrailDuration).SetLink(trail.gameObject, LinkBehaviour.KillOnDisable)
            .OnComplete(() => RemoveEffect(trail.gameObject));
    }

    public void Celebrate(Color wallColor)
    {
        ResetScale();
        scaleTween = transform.DOPunchScale(baseScale * GameConfig.GoalPunchScale,
            GameConfig.GoalPunchDuration, GameConfig.ScalePunchVibrato, GameConfig.ScalePunchElasticity)
            .SetLink(gameObject).OnComplete(() => transform.localScale = baseScale);
        if (squareSprite == null)
        {
            squareTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            squareTexture.SetPixel(0, 0, UnityEngine.Color.white);
            squareTexture.Apply();
            squareSprite = Sprite.Create(squareTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1);
        }
        float cell = StageManager.GetCellSize();
        for (int i = 0; i < GameConfig.GoalParticleCount; i++)
        {
            var particle = CreateEffect("GoalParticle", squareSprite, i % 2 == 0 ? Color : wallColor);
            particle.sortingOrder = GetComponentInChildren<SpriteRenderer>().sortingOrder + 1;
            particle.transform.localScale = Vector3.one * cell * GameConfig.GoalParticleSize;
            float angle = i * Mathf.PI * 2 / GameConfig.GoalParticleCount;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0)
                * cell * Random.Range(GameConfig.GoalParticleMinDistance, GameConfig.GoalParticleMaxDistance);
            DOTween.Sequence().SetLink(particle.gameObject, LinkBehaviour.KillOnDisable)
                .Join(particle.transform.DOMove(particle.transform.position + offset, GameConfig.GoalParticleDuration).SetEase(Ease.OutQuad))
                .Join(particle.transform.DORotate(new Vector3(0, 0, GameConfig.GoalParticleRotation), GameConfig.GoalParticleDuration).SetRelative())
                .Join(particle.DOFade(0, GameConfig.GoalParticleDuration))
                .OnComplete(() => RemoveEffect(particle.gameObject));
        }
    }

    private void RemoveEffect(GameObject obj)
    {
        effects.Remove(obj);
        Destroy(obj);
    }
    private void ResetScale()
    {
        scaleTween?.Kill();
        scaleTween = null;
        transform.localScale = baseScale;
    }
    public void Cleanup()
    {
        SetStuck(false);
        ResetScale();
        feedback.Clear();
        transform.DOKill();
        foreach (var obj in effects)
        {
            if (obj == null) continue;
            obj.SetActive(false);
            Destroy(obj);
        }
        effects.Clear();
    }
    private void OnDisable() => Cleanup();
    private void OnDestroy()
    {
        Cleanup();
        if (squareSprite != null) Destroy(squareSprite);
        if (squareTexture != null) Destroy(squareTexture);
    }
}
