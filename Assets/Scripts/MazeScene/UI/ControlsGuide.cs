using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class ControlsGuide : MonoBehaviour
{
    public static bool? TouchOverride;
    private Sequence swipe;
    private static readonly (int chapter, int stage, bool movement)[] guides = { (0, 0, true), (0, 3, false) };
    private MazeController maze;
    private GameplayController gameplay;
    private Canvas canvas;
    private RectTransform root;
    private CanvasGroup group;
    private HudStyle style;
    private Tween fade;
    private int chapter = -1, stage = -1, screenWidth, screenHeight;
    private bool hasGuide;

    public void Initialize(MazeController controller)
    {
        if (gameplay != null) gameplay.StateChanged -= OnStateChanged;
        maze = controller;
        gameplay = maze.Gameplay;
        if (root == null)
        {
            canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;
            style = new HudStyle(canvas);
            var obj = new GameObject("ControlsGuide", typeof(RectTransform), typeof(CanvasGroup));
            obj.layer = canvas.gameObject.layer;
            root = (RectTransform)obj.transform;
            root.SetParent(canvas.transform, false);
            root.SetAsFirstSibling();
            group = obj.GetComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
        }
        gameplay.StateChanged += OnStateChanged;
        OnStateChanged();
    }

    public void Refresh()
    {
        chapter = stage = -1;
        OnStateChanged();
    }

    private void OnStateChanged()
    {
        if (maze == null || maze.CurrentStage == null || StageManager.stageData == null || root == null) return;
        if (chapter == maze.chapterIndex && stage == maze.stageIndex) return;
        chapter = maze.chapterIndex;
        stage = maze.stageIndex;
        fade?.Kill();
        swipe?.Kill();
        swipe = null;
        foreach (Transform child in root) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        hasGuide = false;
        foreach (var entry in guides)
        {
            if (entry.chapter != chapter || entry.stage != stage) continue;
            bool touch = TouchOverride.HasValue ? TouchOverride.Value : Application.isMobilePlatform;
            if (touch && !entry.movement) break;
            hasGuide = true;
            if (touch) CreateSwipe();
            else if (entry.movement) CreateMovement();
            else CreateActions();
            break;
        }
        Reposition();
        group.alpha = 0;
        if (hasGuide) fade = group.DOFade(1, GameConfig.GuideFadeDuration).SetUpdate(true).SetLink(root.gameObject);
    }

    private Color GuideColor
    {
        get { Color color = style.TextColor; color.a = GameConfig.GuideAlpha; return color; }
    }
    private void Key(string label, Vector2 position, float width, int fontSize)
    {
        RectTransform key = HudFactory.CreateKey(root, label, width, fontSize, GuideColor, style);
        key.anchoredPosition = position;
    }
    private void CreateMovement()
    {
        float key = GameConfig.GuideKeySize, step = key + GameConfig.GuideKeyGap;
        root.sizeDelta = new Vector2(key * 3 + GameConfig.GuideKeyGap * 2, key * 2 + GameConfig.GuideKeyGap);
        Key("W", new Vector2(0, step / 2), key, GameConfig.GuideFontSize);
        Key("A", new Vector2(-step, -step / 2), key, GameConfig.GuideFontSize);
        Key("S", new Vector2(0, -step / 2), key, GameConfig.GuideFontSize);
        Key("D", new Vector2(step, -step / 2), key, GameConfig.GuideFontSize);
    }
    private void CreateSwipe()
    {
        float extent = Mathf.Max(GameConfig.GuideSwipeArrowDistance + GameConfig.GuideSwipeArrowSize / 2,
            GameConfig.GuideSwipeTravel + GameConfig.GuideSwipeDotSize / 2);
        root.sizeDelta = Vector2.one * extent * 2;
        Image dot = HudFactory.CreateImage("Dot", root, UiIcons.Dot, GuideColor);
        dot.rectTransform.sizeDelta = Vector2.one * GameConfig.GuideSwipeDotSize;
        Vector2[] directions = { Vector2.right, Vector2.down, Vector2.left, Vector2.up };
        swipe = DOTween.Sequence().SetLoops(-1).SetUpdate(true).SetLink(root.gameObject);
        for (int i = 0; i < directions.Length; i++)
        {
            Image arrow = HudFactory.CreateImage("Arrow", root, UiIcons.Arrow, GuideColor);
            arrow.rectTransform.sizeDelta = Vector2.one * GameConfig.GuideSwipeArrowSize;
            arrow.rectTransform.anchoredPosition = directions[i] * GameConfig.GuideSwipeArrowDistance;
            arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, -90 * (i + 1));
            swipe.Append(dot.rectTransform.DOAnchorPos(directions[i] * GameConfig.GuideSwipeTravel,
                GameConfig.GuideSwipeStepDuration).From(Vector2.zero, false).SetEase(Ease.OutQuad));
            swipe.Join(dot.DOFade(GameConfig.GuideSwipeDotFadeAlpha, GameConfig.GuideSwipeStepDuration).From(GuideColor.a, false));
            swipe.AppendCallback(() =>
            {
                dot.rectTransform.anchoredPosition = Vector2.zero;
                dot.color = GuideColor;
            });
            swipe.AppendInterval(GameConfig.GuideSwipePause);
        }
    }

    private void CreateActions()
    {
        float width = GameConfig.GuideEscWidth + GameConfig.GuideKeyGap + GameConfig.GuideIconSize;
        root.sizeDelta = new Vector2(width, GameConfig.GuideKeySize * 3 + GameConfig.GuideKeyGap * 2);
        string[] labels = { "Z", "R", "Esc" };
        Sprite[] icons = { UiIcons.Undo, UiIcons.Restart, UiIcons.StageSelect };
        for (int i = 0; i < labels.Length; i++)
        {
            float keyWidth = i == 2 ? GameConfig.GuideEscWidth : GameConfig.GuideKeySize;
            float y = (1 - i) * (GameConfig.GuideKeySize + GameConfig.GuideKeyGap);
            Key(labels[i], new Vector2(-width / 2 + GameConfig.GuideEscWidth - keyWidth / 2, y), keyWidth,
                i == 2 ? GameConfig.GuideEscFontSize : GameConfig.GuideFontSize);
            Image icon = HudFactory.CreateImage("Icon", root, icons[i], GuideColor);
            icon.rectTransform.sizeDelta = Vector2.one * GameConfig.GuideIconSize;
            icon.rectTransform.anchoredPosition = new Vector2(width / 2 - GameConfig.GuideIconSize / 2, y);
        }
    }
    private void LateUpdate()
    {
        if (screenWidth != Screen.width || screenHeight != Screen.height) Reposition();
    }
    private void Reposition()
    {
        screenWidth = Screen.width;
        screenHeight = Screen.height;
        if (root == null) return;
        root.gameObject.SetActive(false);
        if (!hasGuide || StageManager.stageData == null || Camera.main == null) return;
        Canvas.ForceUpdateCanvases();
        var canvasRect = (RectTransform)canvas.transform;
        Vector3 board = Camera.main.WorldToScreenPoint(new Vector3(-StageManager.GetStageSize()[1] * StageManager.GetCellSize() / 2, 0, 0));
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, board, canvas.worldCamera, out Vector2 boardLocal) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, new Vector2(0, Screen.height / 2f), canvas.worldCamera, out Vector2 left)) return;
        float scale = Mathf.Min(1, (boardLocal.x - left.x - GameConfig.HudMargin * 2) / root.sizeDelta.x);
        if (scale < GameConfig.GuideMinScale) return;
        root.localPosition = new Vector3((boardLocal.x + left.x) / 2, boardLocal.y, 0);
        root.localScale = Vector3.one * scale;
        root.gameObject.SetActive(true);
    }
    private void OnDestroy()
    {
        if (gameplay != null) gameplay.StateChanged -= OnStateChanged;
        fade?.Kill();
        swipe?.Kill();
        swipe = null;
        if (root != null) Destroy(root.gameObject);
    }
}
