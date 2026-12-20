using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SettingsMenu : MonoBehaviour
{
    public bool IsOpen { get; private set; }
    private MazeController maze;
    private SoundManager sound;
    private HudStyle style;
    private GameObject root;
    private CanvasGroup panel;
    private Image menuIcon;
    private Image hintImage;
    private Image speakerIcon;
    private GameplayController gameplay;
    private Text stageLabel;
    private int chapter = -1, stage = -1;
    private Tween fade;
    private Tween scale;

    public void Initialize(MazeController controller)
    {
        if (maze != null && maze.Hint != null) maze.Hint.Changed -= SyncHint;
        if (gameplay != null) gameplay.StateChanged -= OnStateChanged;
        maze = controller;
        gameplay = maze.Gameplay;
        gameplay.StateChanged += OnStateChanged;
        chapter = stage = -1;
        if (maze.Hint != null) maze.Hint.Changed += SyncHint;
        if (root != null) { SyncHint(); OnStateChanged(); return; }
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null) return;
        style = new HudStyle(canvas);
        sound = SoundManager.Instance;
        root = new GameObject("SettingsMenu", typeof(RectTransform));
        root.layer = canvas.gameObject.layer;
        root.transform.SetParent(canvas.transform, false);
        Stretch((RectTransform)root.transform);
        root.transform.SetAsLastSibling();
        float size = GameConfig.HudButtonSize, gap = GameConfig.HudButtonGap, margin = GameConfig.HudMargin;
        // 三本線の下に、ボタンを縦に並べる
        var column = new GameObject("MenuPanel", typeof(RectTransform), typeof(CanvasGroup));
        column.layer = root.layer;
        var columnRect = (RectTransform)column.transform;
        columnRect.SetParent(root.transform, false);
        TopRight(columnRect, new Vector2(-margin, -(margin + size + gap)));
        columnRect.sizeDelta = new Vector2(size, size * 6 + gap * 5);
        panel = column.GetComponent<CanvasGroup>();
        Button hint = AddRow("Hint", null, () => maze.Hint.ToggleHint(), 0, "H");
        hintImage = hint.GetComponent<Image>();
        Text label = HudFactory.CreateText("Label", hint.transform, style.Font, style.TextColor);
        label.text = "?";
        label.fontSize = GameConfig.HintLabelFontSize;
        Stretch(label.rectTransform);
        AddRow("Undo", UiIcons.Undo, () => maze.Undo(true), 1, "Z");
        AddRow("Restart", UiIcons.Restart, () => maze.Restart(), 2, "R");
        AddRow("StageSelect", UiIcons.StageSelect, () => maze.Exit(), 3, "Esc");
        Button speaker = AddRow("Sound", UiIcons.Speaker, () => sound.ToggleMute(), 4, "M");
        speakerIcon = speaker.transform.GetChild(0).GetComponent<Image>();
        stageLabel = HudFactory.CreateText("StageLabel", panel.transform, style.Font, style.TextColor);
        stageLabel.fontSize = GameConfig.HudStageLabelFontSize;
        stageLabel.rectTransform.sizeDelta = Vector2.one * size;
        TopRight(stageLabel.rectTransform, new Vector2(0, -5 * (size + gap)));
        OnStateChanged();
        Button menu = HudFactory.CreateButton(root.transform, "MenuButton", UiIcons.Menu, Toggle, style);
        TopRight((RectTransform)menu.transform, new Vector2(-margin, -margin));
        menu.gameObject.AddComponent<KeyHint>().Setup("Tab", style);
        menuIcon = menu.transform.GetChild(0).GetComponent<Image>();
        sound.SettingsChanged += SyncSound;
        SyncSound();
        SyncHint();
        panel.gameObject.SetActive(false);
        if (PlayerPrefs.GetInt("MenuOpen", 0) == 1) Open(false);
    }

    private void OnStateChanged()
    {
        if (stageLabel == null || maze == null) return;
        if (chapter == maze.chapterIndex && stage == maze.stageIndex) return;
        chapter = maze.chapterIndex;
        stage = maze.stageIndex;
        stageLabel.text = $"{chapter + 1}-{stage + 1}";
    }

    private Button AddRow(string name, Sprite icon, UnityEngine.Events.UnityAction action, int row, string key)
    {
        Button button = HudFactory.CreateButton(panel.transform, name, icon, action, style);
        TopRight((RectTransform)button.transform, new Vector2(0, -row * (GameConfig.HudButtonSize + GameConfig.HudButtonGap)));
        button.gameObject.AddComponent<KeyHint>().Setup(key, style);
        return button;
    }

    // M キーで切り替えたときも、アイコンを合わせる
    private void SyncSound() => speakerIcon.sprite = sound.Muted ? UiIcons.SpeakerMuted : UiIcons.Speaker;

    // ON の間はプレイヤーの色にする（面が変わって OFF に戻ったときも呼ばれる）
    private void SyncHint()
    {
        if (hintImage == null || maze == null || maze.Hint == null) return;
        hintImage.color = maze.Hint.IsOn ? maze.Hint.OnColor : style.ButtonColor;
    }

    public void Toggle()
    {
        if (IsOpen) Close(); else Open();
        PlayerPrefs.SetInt("MenuOpen", IsOpen ? 1 : 0);
        PlayerPrefs.Save();
    }
    public void Open(bool animate = true)
    {
        if (IsOpen || root == null) return;
        IsOpen = true;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        root.transform.SetAsLastSibling();
        panel.gameObject.SetActive(true);
        menuIcon.sprite = UiIcons.Close;
        fade?.Kill();
        scale?.Kill();
        panel.alpha = 1;
        panel.transform.localScale = Vector3.one;
        if (!animate) return;
        panel.alpha = 0;
        panel.transform.localScale = Vector3.one * GameConfig.MenuOpenScale;
        fade = panel.DOFade(1, GameConfig.MenuOpenDuration).SetUpdate(true).SetLink(panel.gameObject);
        scale = panel.transform.DOScale(1, GameConfig.MenuOpenDuration).SetUpdate(true).SetLink(panel.gameObject);
        sound.Play(GameSound.UiMove);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        fade?.Kill();
        scale?.Kill();
        panel.gameObject.SetActive(false);
        menuIcon.sprite = UiIcons.Menu;
        sound.Play(GameSound.UiMove);
    }

    private static void TopRight(RectTransform rect, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.anchoredPosition = position;
    }
    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
    private void OnDestroy()
    {
        if (gameplay != null) gameplay.StateChanged -= OnStateChanged;
        if (sound != null) sound.SettingsChanged -= SyncSound;
        if (maze != null && maze.Hint != null) maze.Hint.Changed -= SyncHint;
        fade?.Kill();
        scale?.Kill();
        if (root != null) Destroy(root);
    }
}
