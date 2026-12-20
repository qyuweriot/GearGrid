using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

// 状態や移動の Tween とは別に、見た目だけを管理する。
public sealed class VisualFeedback
{
    private readonly Dictionary<Transform, (Vector3 scale, Tween tween)> scales = new();
    private readonly Dictionary<SpriteRenderer, (Color color, Tween tween)> colors = new();

    public static float IntroItemDuration(float total) => Mathf.Min(GameConfig.StageIntroItemDuration, total / 2);

    public static float IntroDelay(int y, int x, float total)
    {
        int[] start = StageManager.GetStart();
        int[] size = StageManager.GetStageSize();
        float distance = Mathf.Abs(y - start[0]) + Mathf.Abs(x - start[1]);
        float farthest = Mathf.Max(start[0], size[0] - 1 - start[0])
            + Mathf.Max(start[1], size[1] - 1 - start[1]);
        // 最後のマスが出終わってからプレイヤーを出し、全体の長さに収める。
        return distance / Mathf.Max(1, farthest) * Mathf.Max(0, total - 2 * IntroItemDuration(total));
    }

    public void Appear(Transform target, int y, int x, float total)
    {
        ResetScale(target);
        Vector3 original = target.localScale;
        target.localScale = Vector3.zero;
        Tween tween = target.DOScale(original, IntroItemDuration(total))
            .SetDelay(IntroDelay(y, x, total)).SetEase(Ease.OutBack)
            .SetLink(target.gameObject, LinkBehaviour.KillOnDisable);
        scales[target] = (original, tween);
    }

    public void ResetScale(Transform target)
    {
        if (!scales.TryGetValue(target, out var entry)) return;
        entry.tween.Kill();
        if (target != null) target.localScale = entry.scale;
        scales.Remove(target);
    }

    // 前のふくらみの途中でも、元の大きさを基準にする。
    public void Punch(Transform target, float ratio, float duration, int vibrato, float elasticity)
    {
        ResetScale(target);
        Vector3 original = target.localScale;
        Tween tween = target.DOPunchScale(original * ratio, duration, vibrato, elasticity)
            .SetLink(target.gameObject, LinkBehaviour.KillOnDisable)
            .OnComplete(() => target.localScale = original);
        scales[target] = (original, tween);
    }

    // 前の光りの途中でも、元の色を基準にする。
    public void Tint(SpriteRenderer renderer, Color to, float mix, float duration)
    {
        ResetColor(renderer);
        Color original = renderer.color;
        colors[renderer] = (original, DOTween.Sequence()
            .Append(renderer.DOColor(Color.Lerp(original, to, mix), duration / 2))
            .Append(renderer.DOColor(original, duration / 2))
            .SetLink(renderer.gameObject, LinkBehaviour.KillOnDisable));
    }

    public void Flash(SpriteRenderer renderer) => Tint(renderer, Color.white, GameConfig.UndoFlashMix, GameConfig.UndoFlashDuration);

    public void ResetColor(SpriteRenderer renderer)
    {
        if (!colors.TryGetValue(renderer, out var entry)) return;
        entry.tween.Kill();
        if (renderer != null) renderer.color = entry.color;
        colors.Remove(renderer);
    }

    public void Clear()
    {
        foreach (var entry in scales)
        {
            entry.Value.tween.Kill();
            if (entry.Key != null) entry.Key.localScale = entry.Value.scale;
        }
        scales.Clear();
        foreach (var entry in colors)
        {
            entry.Value.tween.Kill();
            if (entry.Key != null) entry.Key.color = entry.Value.color;
        }
        colors.Clear();
    }
}
