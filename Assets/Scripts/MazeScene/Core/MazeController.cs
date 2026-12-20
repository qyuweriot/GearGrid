using UnityEngine;
using UnityEngine.SceneManagement;

public class MazeController : MonoBehaviour
{
    public ChaptersDatabase chaptersDatabase;
    [SerializeField] private WallController wallController;
    [SerializeField] private PlayerController playerController;
    [SerializeField] private KaitenController kaitenController;
    [SerializeField] private MoveController moveController;
    [SerializeField] private ClearMenuController clearMenuController;

    public int chapterIndex;
    public int stageIndex;
    public bool IsGoal => gameplay.IsGoal;
    public bool CanGoNext => gameplay.IsGoal && !gameplay.IsMoving;

    public GameplayController Gameplay => gameplay;
    public StageData CurrentStage { get; private set; }
    public HintController Hint { get; private set; }
    public SettingsMenu Menu { get; private set; }
    public ControlsGuide Guide { get; private set; }

    private GameplayController gameplay;

    public static MazeController mazeController;

    private void Awake()
    {
        mazeController = this;
        gameplay = new GameplayController(moveController, clearMenuController, playerController, kaitenController);
        gameplay.VisualsCancelled += wallController.CancelIntro;
        // Unity の「無い部品」は ?? では null と見なされないので、== null で確かめる
        Hint = GetComponent<HintController>();
        if (Hint == null) Hint = gameObject.AddComponent<HintController>();
        Hint.Initialize(this);
        Menu = GetComponent<SettingsMenu>();
        if (Menu == null) Menu = gameObject.AddComponent<SettingsMenu>();
        Menu.Initialize(this);
        Guide = GetComponent<ControlsGuide>();
        if (Guide == null) Guide = gameObject.AddComponent<ControlsGuide>();
        Guide.Initialize(this);
    }

    void Start()
    {
        chapterIndex = GameSession.Instance != null ? GameSession.Instance.chapterIndex : 0;
        stageIndex   = GameSession.Instance != null ? GameSession.Instance.stageIndex   : 0;
        Init(chapterIndex, stageIndex);
        clearMenuController.Init(NextStage);
    }

    public void Init(int chapter, int stage)
    {
        clearMenuController.SetActive(false);
        LoadStage(chapter, stage);
        wallController.GenerateWall();
        gameplay.Init(chapterIndex, stageIndex, chaptersDatabase.GetChapter(chapterIndex).StageCount());
        wallController.PlayIntro();
        kaitenController.PlayIntro(GameConfig.StageIntroDuration, true);
        playerController.PlayIntro(GameConfig.StageIntroDuration);
    }

    public void LoadStage(int chapter, int stage)
    {
        StagesDatabase ch = chaptersDatabase.GetChapter(chapter);
        StageData stageData = ch.GetStage(stage);

        if (stageData == null)
        {
            Debug.LogError("Stage not found");
            return;
        }

        CurrentStage = stageData;
        StageManager.SetStage(stageData);

        chapterIndex = chapter;
        stageIndex = stage;

        Debug.Log($"Load Chapter {chapter} Stage {stage}");
    }

    public void Move(Direction dir) => gameplay.Move(dir);
    public void Undo() => gameplay.Undo();
    public void Undo(bool flash) => gameplay.Undo(flash);
    public void Restart() => gameplay.Restart();

    public void Exit()
    {
        gameplay.Cancel();
        SceneManager.LoadScene("StageSelectScene");
    }

    private void OnDestroy() => gameplay?.Cancel();

    public void NextStage()
    {
        SoundManager.Instance.Play(GameSound.UiDecide);
        if (stageIndex + 1 >= chaptersDatabase.GetChapter(chapterIndex).StageCount())
        {
            Exit();
            return;
        }

        wallController.DestroyWall();
        kaitenController.DestroyKaitenWall();

        stageIndex++;
        if (GameSession.Instance != null) GameSession.Instance.stageIndex = stageIndex;
        Init(chapterIndex, stageIndex);
    }
}
