using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using DG.Tweening;

public class StageSelectUI : MonoBehaviour
{
    public static StageSelectUI stageSelectUI;
    public ChaptersDatabase chaptersDatabase;

    public GameObject stageButtonPrefab;
    public GameObject clearedStageButtonPrefab;
    public Transform gridParent;
    [SerializeField] private GameObject nextChapterButton;
    [SerializeField] private GameObject prevChapterButton;
    [SerializeField] private Text chapterText;

    private int currentChapter;
    private List<GameObject> stageButtons = new List<GameObject>();

    private GameObject lastSelected;
    private int selectionChangedFrame = -1;
    private readonly Dictionary<GameObject, Vector3> buttonScales = new();
    private readonly Dictionary<GameObject, Tween> buttonTweens = new();
    private Vector2 gridOrigin;
    private Vector2 titleOrigin;
    private Tween gridTween;
    private Tween titleTween;
    private Tween sceneDelay;
    private bool ready;
    private bool loading;
    private bool celebrating;
    private bool bandShown;
    private Sequence celebration;
    private Tween bandClose;
    private GameObject celebrationInput;
    private CanvasGroup celebrationBand;
    private Vector3 titleScale;
    private readonly List<GameObject> celebrationParticles = new();
    private RectTransform GridRect => (RectTransform)gridParent;



    void Awake()
    {
        stageSelectUI = this;
        nextChapterButton.GetComponent<Button>().onClick.AddListener(NextChapter);
        prevChapterButton.GetComponent<Button>().onClick.AddListener(PrevChapter);
        buttonScales[nextChapterButton] = nextChapterButton.transform.localScale;
        buttonScales[prevChapterButton] = prevChapterButton.transform.localScale;
    }

    void Start()
    {
        int chapter = GameSession.Instance != null ? GameSession.Instance.chapterIndex : 0;

        OpenChapter(chapter);
        Canvas.ForceUpdateCanvases();
        gridOrigin = GridRect.anchoredPosition;
        titleOrigin = chapterText.rectTransform.anchoredPosition;
        ready = true;
        if (GameSession.Instance != null && GameSession.Instance.completedChapter == chapter)
        {
            GameSession.Instance.completedChapter = -1;
            CelebrateChapter(chapter);
        }
    }

    void Update()
    {
        // 章完了の演出は自分で進める。画面を読み込んだ直後の長いコマでも、進めるのは上限まで
        if (celebration != null)
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, GameConfig.ChapterCompleteMaxStep);
            DOTween.ManualUpdate(step, step);
        }
        if (loading || celebrating) return;
        // セレクタのnext上かつ右入力で、次チャプターに移動する
        // セレクタのprev上かつ左入力で、前チャプターに移動する
        DetectSelectionChange();
        MoveChapterWithSelector();
    }

    public void OpenChapter(int chapterIndex)
    {
        if (loading || celebrating) return;
        int direction = chapterIndex.CompareTo(currentChapter);
        if (ready) ResetChapterSlide();
        currentChapter = chapterIndex;

        foreach (GameObject button in stageButtons)
        {
            ResetButton(button);
            buttonScales.Remove(button);
            button.SetActive(false);
            Destroy(button);
        }
        stageButtons.Clear();
        
        UIButtonUpdate();

        StagesDatabase chapter = chaptersDatabase.GetChapter(chapterIndex);

        UpdateChapterTitle(chapterIndex, true);

        for (int i = 0; i < chapter.StageCount(); i++)
        {
            int stageIndex = i;

            GameObject obj;
            if (SaveData.IsCleared(chapterIndex, stageIndex))
            {
                obj = Instantiate(clearedStageButtonPrefab, gridParent);
            }
            else
            {
                obj = Instantiate(stageButtonPrefab, gridParent);
            }

            var btn = obj.GetComponent<Button>();
            var text = obj.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            text.text = (i + 1).ToString();

            buttonScales[obj] = obj.transform.localScale;
            btn.onClick.AddListener(() => DecideStage(obj, chapterIndex, stageIndex));

            stageButtons.Add(obj);
        }

        updateSelector(currentChapter);
        updateNavigationConnections();
        DetectSelectionChange(false);
        if (ready && direction != 0)
        {
            SoundManager.Instance.Play(GameSound.UiMove);
            Vector2 offset = Vector2.right * direction * GameConfig.ChapterSlideDistance;
            GridRect.anchoredPosition = gridOrigin + offset;
            chapterText.rectTransform.anchoredPosition = titleOrigin + offset;
            gridTween = GridRect.DOAnchorPos(gridOrigin, GameConfig.ChapterSlideDuration)
                .SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
            titleTween = chapterText.rectTransform.DOAnchorPos(titleOrigin, GameConfig.ChapterSlideDuration)
                .SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        }
    }

    private void UpdateChapterTitle(int chapterIndex, bool highlightComplete)
    {
        StagesDatabase chapter = chaptersDatabase.GetChapter(chapterIndex);
        int total = chapter.StageCount();
        int cleared = SaveData.ClearedCount(chapterIndex, total);
        string count = $"{cleared} / {total}";
        if (highlightComplete && cleared == total)
            count = $"<color=#{ColorUtility.ToHtmlStringRGB(GameConfig.ChapterCompleteColor)}>{count}</color>";
        chapterText.text = $"{chapterIndex + 1}. {chapter.chapterName}  <size={GameConfig.ChapterCountFontSize}>{count}</size>";
        chapterText.horizontalOverflow = HorizontalWrapMode.Overflow;
    }

    private void CelebrateChapter(int chapter)
    {
        celebrating = true;
        bandShown = false;
        ScaleButton(lastSelected, false);
        // 最初の弾みと選択解除の tween が重ならないようにする。
        ResetButton(lastSelected);
        lastSelected = null;
        titleScale = chapterText.rectTransform.localScale;
        UpdateChapterTitle(chapter, false);

        Image input = HudFactory.CreateImage("ChapterCompleteInput", chapterText.canvas.transform, null, Color.clear);
        celebrationInput = input.gameObject;
        input.rectTransform.anchorMin = Vector2.zero;
        input.rectTransform.anchorMax = Vector2.one;
        input.rectTransform.offsetMin = input.rectTransform.offsetMax = Vector2.zero;
        input.transform.SetAsLastSibling();
        input.raycastTarget = true;
        Button dismiss = celebrationInput.AddComponent<Button>();
        dismiss.targetGraphic = input;
        dismiss.transition = Selectable.Transition.None;
        dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
        dismiss.onClick.AddListener(CloseCelebration);
        EventSystem.current.SetSelectedGameObject(celebrationInput);

        Image band = HudFactory.CreateImage("ChapterCompleteBand", input.transform, null, GameConfig.ChapterCompleteBandColor);
        RectTransform rect = band.rectTransform;
        rect.anchorMin = new Vector2(0, 0.5f);
        rect.anchorMax = new Vector2(1, 0.5f);
        rect.sizeDelta = new Vector2(-GameConfig.ChapterCompleteBandMargin * 2, GameConfig.ChapterCompleteBandHeight);
        celebrationBand = band.gameObject.AddComponent<CanvasGroup>();
        celebrationBand.alpha = 0;
        rect.localScale = Vector3.one * GameConfig.ClearPanelScale;
        Text label = HudFactory.CreateText("Label", band.transform, chapterText.font, chapterText.color);
        label.text = "Complete!";
        label.fontSize = GameConfig.ChapterCompleteFontSize;
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;

        celebration = DOTween.Sequence().SetUpdate(UpdateType.Manual, true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
        // 重なった音の大きさはボタンの数の平方根に比例するので、1 回ごとの音量を平方根で割り、何面の章でも全体の大きさをそろえる
        float tickScale = 1 / Mathf.Sqrt(stageButtons.Count);
        for (int i = 0; i < stageButtons.Count; i++)
        {
            GameObject button = stageButtons[i];
            ResetButton(button);
            Vector3 original = buttonScales[button];
            Tween punch = button.transform.DOPunchScale(original * GameConfig.ChapterCompleteButtonPunch,
                GameConfig.ChapterCompleteButtonPunchDuration, GameConfig.ScalePunchVibrato, GameConfig.ScalePunchElasticity)
                .SetUpdate(true).SetLink(button, LinkBehaviour.KillOnDisable);
            buttonTweens[button] = punch;
            float time = GameConfig.ChapterCompleteStartDelay + i * GameConfig.ChapterCompleteButtonInterval;
            celebration.InsertCallback(time, () => SoundManager.Instance.Play(GameSound.ChapterTick, volumeScale: tickScale));
            celebration.Insert(time, punch);
        }
        celebration.AppendCallback(() => UpdateChapterTitle(chapter, true));
        celebration.Append(chapterText.rectTransform.DOPunchScale(titleScale * GameConfig.ChapterCompleteTitlePunch,
            GameConfig.ChapterCompleteButtonPunchDuration, GameConfig.ScalePunchVibrato, GameConfig.ScalePunchElasticity));
        celebration.AppendInterval(GameConfig.ChapterCompleteBandDelay);
        celebration.AppendCallback(() =>
        {
            SoundManager.Instance.Play(GameSound.Goal);
            CreateCelebrationParticles();
        });
        celebration.Append(rect.DOScale(Vector3.one, GameConfig.ClearPanelDuration).SetEase(Ease.OutBack));
        celebration.Join(celebrationBand.DOFade(1, GameConfig.ClearPanelDuration));
        celebration.AppendCallback(() => bandShown = true);
    }

    private void CreateCelebrationParticles()
    {
        for (int i = 0; i < GameConfig.GoalParticleCount; i++)
        {
            Image particle = HudFactory.CreateImage("ChapterCompleteParticle", celebrationInput.transform, null,
                i % 2 == 0 ? new Color(1f, 0.3137f, 1f) : GameConfig.ChapterCompleteColor);
            particle.rectTransform.sizeDelta = Vector2.one * GameConfig.ChapterCompleteParticleSize;
            celebrationParticles.Add(particle.gameObject);
            float angle = i * Mathf.PI * 2 / GameConfig.GoalParticleCount;
            Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) *
                Random.Range(GameConfig.ChapterCompleteParticleMinDistance, GameConfig.ChapterCompleteParticleMaxDistance);
            DOTween.Sequence().SetUpdate(true).SetLink(particle.gameObject, LinkBehaviour.KillOnDisable)
                .Join(particle.rectTransform.DOAnchorPos(offset, GameConfig.GoalParticleDuration).SetEase(Ease.OutQuad))
                .Join(particle.transform.DORotate(new Vector3(0, 0, GameConfig.GoalParticleRotation), GameConfig.GoalParticleDuration).SetRelative())
                .Join(particle.DOFade(0, GameConfig.GoalParticleDuration))
                .OnComplete(() =>
                {
                    celebrationParticles.Remove(particle.gameObject);
                    Destroy(particle.gameObject);
                });
        }
    }

    private void CloseCelebration()
    {
        if (!bandShown) return;
        bandShown = false;
        SoundManager.Instance.Play(GameSound.UiDecide);
        bandClose = celebrationBand.DOFade(0, GameConfig.ChapterCompleteCloseDuration)
            .SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable).OnComplete(() =>
            {
                CleanupCelebration();
                GameObject target = nextChapterButton.activeInHierarchy ? nextChapterButton : null;
                if (target == null && stageButtons.Count > 0)
                {
                    int stage = GameSession.Instance != null ? GameSession.Instance.stageIndex : -1;
                    if (stage < 0 || stage >= stageButtons.Count) stage = stageButtons.Count - 1;
                    target = stageButtons[stage];
                }
                EventSystem.current.SetSelectedGameObject(target);
                DetectSelectionChange(false);
            });
    }

    private void CleanupCelebration()
    {
        celebration?.Kill();
        celebration = null;
        bandClose?.Kill();
        bandClose = null;
        if (celebrating && chapterText != null) chapterText.rectTransform.localScale = titleScale;
        foreach (GameObject particle in celebrationParticles)
        {
            if (particle == null) continue;
            particle.SetActive(false);
            Destroy(particle);
        }
        celebrationParticles.Clear();
        if (celebrationInput != null)
        {
            celebrationInput.SetActive(false);
            Destroy(celebrationInput);
        }
        celebrationInput = null;
        celebrationBand = null;
        celebrating = bandShown = false;
    }

    public void NextChapter()
    {
        if (currentChapter >= chaptersDatabase.ChapterCount() - 1)
        {
            return;
        }
        OpenChapter(currentChapter + 1);
    }

    public void PrevChapter()
    {
        if (currentChapter <= 0)
        {
            return;
        }
        OpenChapter(currentChapter - 1);
    }

    public void UIButtonUpdate()
    {
        if (currentChapter == 0)
        {
            prevChapterButton.SetActive(false);
        }
        else
        {
            prevChapterButton.SetActive(true);
        }

        if (currentChapter == chaptersDatabase.ChapterCount() - 1)
        {
            nextChapterButton.SetActive(false);
        }
        else
        {
            nextChapterButton.SetActive(true);
        }
    }


    void updateSelector(int chapterIndex)
    {
        var pchapterIndex = GameSession.Instance != null ? GameSession.Instance.chapterIndex : 0;
        var pstageIndex   = GameSession.Instance != null ? GameSession.Instance.stageIndex  : 0;

        // nextとprevにセレクタが当たっている時は更新させない
        // 例外として、1ページ目のprevの場合はnextに、最終ページのnextの場合はprevに移動
        var currentSelected = EventSystem.current.currentSelectedGameObject;
        if (currentSelected == nextChapterButton)
        {
            if (chapterIndex == chaptersDatabase.ChapterCount() - 1)
            {
                EventSystem.current.SetSelectedGameObject(prevChapterButton);
            }
            return;
        }
        if (currentSelected == prevChapterButton)
        {
            if (chapterIndex == 0)
            {
                EventSystem.current.SetSelectedGameObject(nextChapterButton);
            }
            return;
        }
        // ステージボタンにセレクタを移動させる
        // セレクタの位置は、前回選択したステージにする
        // ただし、前回選択したステージが現在のページにない場合は、最初のステージにする
        for (int i = 0; i < stageButtons.Count; i++)
        {
            var obj = stageButtons[i];
            if (i == 0)
            {
                EventSystem.current.SetSelectedGameObject(obj);
            }
            if (i == pstageIndex && chapterIndex == pchapterIndex)
            {
                EventSystem.current.SetSelectedGameObject(obj);
            }
        }
    }

    private void updateNavigationConnections()
    {
        // prevとnextのナビゲーションを更新する
        // prevの右はnext、下はステージボタンの1つ目
        // nextの左はprev、下はステージボタンの1行目の最後

        var prevNav = new Navigation { mode = Navigation.Mode.Explicit };
        var nextNav = new Navigation { mode = Navigation.Mode.Explicit };

        if (stageButtons.Count > 0)
        {
            prevNav.selectOnRight = nextChapterButton.GetComponent<Button>();
            prevNav.selectOnDown = stageButtons[0].GetComponent<Button>();
            prevChapterButton.GetComponent<Button>().navigation = prevNav;

            nextNav.selectOnLeft = prevChapterButton.GetComponent<Button>();
            nextNav.selectOnDown = stageButtons[Mathf.Min(stageButtons.Count - 1, 4)].GetComponent<Button>();
            nextChapterButton.GetComponent<Button>().navigation = nextNav;
        }
    }

    
    private void DetectSelectionChange(bool playSound = true)
    {
        var current = EventSystem.current.currentSelectedGameObject;

        if (current != lastSelected)
        {
            ScaleButton(lastSelected, false);
            ScaleButton(current, true);
            if (playSound && current != null && buttonScales.ContainsKey(current))
                SoundManager.Instance.Play(GameSound.UiMove);
            lastSelected = current;
            selectionChangedFrame = Time.frameCount;
        }
    }
    
    private void MoveChapterWithSelector()
    {
        // 選択変更された直後のフレームは入力を無視する
        if (Time.frameCount == selectionChangedFrame)
        {
            return;
        }
        
        // セレクタのnext上かつ右入力で、次チャプターに移動する
        // セレクタのprev上かつ左入力で、前チャプターに移動する
        var currentSelected = EventSystem.current.currentSelectedGameObject;
        if (currentSelected == nextChapterButton && currentChapter != chaptersDatabase.ChapterCount() - 1)
        {
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            {
                OpenChapter(currentChapter + 1);
            }
        }
        else if (currentSelected == prevChapterButton && currentChapter != 0)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            {
                OpenChapter(currentChapter - 1);
            }
        }
    } 

    private void ResetButton(GameObject button)
    {
        if (button == null) return;
        if (buttonTweens.TryGetValue(button, out var tween)) tween.Kill();
        buttonTweens.Remove(button);
        if (buttonScales.TryGetValue(button, out var original)) button.transform.localScale = original;
    }

    private void ScaleButton(GameObject button, bool selected)
    {
        if (button == null || !buttonScales.TryGetValue(button, out var original)) return;
        ResetButton(button);
        // 選択解除は選択時の倍率から戻す。連打でも途中の値を基準にしない。
        button.transform.localScale = original * (selected ? 1 : GameConfig.SelectionScale);
        buttonTweens[button] = button.transform.DOScale(original * (selected ? GameConfig.SelectionScale : 1),
            GameConfig.SelectionDuration).SetUpdate(true).SetLink(button, LinkBehaviour.KillOnDisable);
    }

    private void DecideStage(GameObject button, int chapter, int stage)
    {
        if (loading || celebrating) return;
        loading = true;
        ResetButton(button);
        Vector3 original = buttonScales[button];
        button.transform.localScale = original * GameConfig.SelectionScale;
        buttonTweens[button] = button.transform.DOPunchScale(-original * GameConfig.DecidePunchScale,
            GameConfig.DecidePunchDuration, GameConfig.ScalePunchVibrato, GameConfig.ScalePunchElasticity)
            .SetUpdate(true).SetLink(button, LinkBehaviour.KillOnDisable);
        SoundManager.Instance.Play(GameSound.UiDecide);
        // 弾みが終わるのを待たず、指定の遅れだけでシーンを読む。
        sceneDelay = DOVirtual.DelayedCall(GameConfig.DecideSceneDelay, () =>
        {
            GameSession.Instance.stageIndex = stage;
            GameSession.Instance.chapterIndex = chapter;
            UnityEngine.SceneManagement.SceneManager.LoadScene("MazeScene");
        }).SetUpdate(true).SetLink(gameObject, LinkBehaviour.KillOnDisable);
    }

    private void ResetChapterSlide()
    {
        gridTween?.Kill();
        titleTween?.Kill();
        gridTween = null;
        titleTween = null;
        // シーンを抜けるときは UI が先に破棄されていることがある
        if (gridParent != null) GridRect.anchoredPosition = gridOrigin;
        if (chapterText != null) chapterText.rectTransform.anchoredPosition = titleOrigin;
    }

    private void OnDisable()
    {
        CleanupCelebration();
        sceneDelay?.Kill();
        sceneDelay = null;
        loading = false;
        if (ready) ResetChapterSlide();
        foreach (var button in buttonScales.Keys) ResetButton(button);
        lastSelected = null;
    }

    // デバッグ用
    // 全てのステージのクリア状態をリセットする
    [ContextMenu("Clear All")]
    public void ClearAll()
    {
        SaveData.ClearAll();
    }
}