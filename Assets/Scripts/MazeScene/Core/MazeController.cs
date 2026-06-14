using UnityEngine;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;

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

    private GameplayController gameplay;

    public static MazeController mazeController;

    private void Awake()
    {
        mazeController = this;
        gameplay = new GameplayController(moveController, clearMenuController, playerController, kaitenController);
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
        gameplay.Init(chapterIndex, stageIndex);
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

        StageManager.SetStage(stageData);

        chapterIndex = chapter;
        stageIndex = stage;

        Debug.Log($"Load Chapter {chapter} Stage {stage}");
    }

    public async Task TryMove(Direction dir) => await gameplay.TryMove(dir);
    public Task Undo()                        => gameplay.Undo();
    public Task Restart()                     => gameplay.Restart();

    public Task Exit()
    {
        SceneManager.LoadScene("StageSelectScene");
        return Task.CompletedTask;
    }

    public async Task NextStage()
    {
        if (stageIndex + 1 >= chaptersDatabase.GetChapter(chapterIndex).StageCount())
        {
            await Exit();
            return;
        }

        wallController.DestroyWall();
        kaitenController.DestroyKaitenWall();

        stageIndex++;
        if (GameSession.Instance != null) GameSession.Instance.stageIndex = stageIndex;
        Init(chapterIndex, stageIndex);
    }
}
