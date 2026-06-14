using System.Threading.Tasks;
using UnityEngine;

public class GameplayController
{
    private readonly MoveController moveController;
    private readonly ClearMenuController clearMenuController;
    private readonly PlayerController playerController;
    private readonly KaitenController kaitenController;

    private StateOriginator state;
    private StateCaretaker history;
    private readonly MazeLogicManager logicManager;
    private readonly MoveExecutor moveExecutor;

    private bool isMove = false;
    private bool isUndo = false;
    public bool IsGoal { get; private set; } = false;

    private int chapterIndex;
    private int stageIndex;

    public GameplayController(MoveController moveController, ClearMenuController clearMenuController,
                               PlayerController playerController, KaitenController kaitenController)
    {
        this.moveController = moveController;
        this.clearMenuController = clearMenuController;
        this.playerController = playerController;
        this.kaitenController = kaitenController;
        logicManager = new MazeLogicManager();
        moveExecutor = new MoveExecutor();
    }

    public void Init(int chapterIndex, int stageIndex)
    {
        this.chapterIndex = chapterIndex;
        this.stageIndex = stageIndex;
        isMove = false;
        IsGoal = false;

        state = new StateOriginator(StageManager.GetStart()[1], StageManager.GetStart()[0], StageManager.GetKaitenWalls());
        history = new StateCaretaker();
        history.Push(state.SaveState());

        playerController.Init(state);
        kaitenController.Init(state);
    }

    public async Task TryMove(Direction dir)
    {
        if (isMove || isUndo) return;
        if (IsGoal) return;
        if (moveController.IsAnimating()) return;
        if (dir == Direction.None) return;

        isMove = true;

        bool movedAtLeastOnce = false;

        while (true)
        {
            if (!logicManager.CanMove(state, dir))
            {
                await moveController.AnimateRebound(moveExecutor.ComputeRebound(state, dir));
                break;
            }

            await moveController.Animate(moveExecutor.Execute(state, dir));
            movedAtLeastOnce = true;

            if (!StageManager.IsIce(state.py, state.px)) break;
        }

        if (movedAtLeastOnce)
        {
            state.IncrementTurn();
            history.Push(state.SaveState());
            Debug.Log("Turn: " + state.turn);

            if (StageManager.IsGoal(state.py, state.px))
            {
                IsGoal = true;
                Debug.Log("Goal!");
                SaveData.AddClear(chapterIndex, stageIndex);
                clearMenuController.SetActiveClearMenu(chapterIndex, stageIndex);
            }
        }

        isMove = false;
    }

    public Task Undo()
    {
        if (isMove || isUndo) return Task.CompletedTask;
        if (history == null || history.Count <= 1) return Task.CompletedTask;

        isUndo = true;

        IsGoal = false;
        clearMenuController.SetActive(false);

        history.Pop();
        state.RestoreState(history.Peek());

        playerController.Init(state);
        kaitenController.Init(state);
        Debug.Log("Turn: " + state.turn);

        isUndo = false;
        return Task.CompletedTask;
    }

    public Task Restart()
    {
        if (isMove || isUndo) return Task.CompletedTask;
        IsGoal = false;
        clearMenuController.SetActive(false);

        history.GetFirstAndReset();
        state.RestoreState(history.Peek());

        playerController.Init(state);
        kaitenController.Init(state);
        return Task.CompletedTask;
    }
}
