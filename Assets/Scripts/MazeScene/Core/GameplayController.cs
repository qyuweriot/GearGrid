using System;
using System.Collections.Generic;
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
    private readonly MoveExecutor moveExecutor;

    // 動いている間の入力を押した順に覚える（GameConfig.InputBufferSize まで）
    private readonly Queue<Direction> queue = new Queue<Direction>();
    private int generation;
    private bool running;
    public bool IsGoal { get; private set; } = false;

    public event Action StateChanged;
    public event Action MoveStarted;
    public event Action VisualsCancelled;
    public StateOriginator CurrentState => state;
    public bool IsMoving => running || moveController.IsAnimating();

    private int chapterIndex;
    private int stageIndex;
    private int stageCount;

    public GameplayController(MoveController moveController, ClearMenuController clearMenuController,
                               PlayerController playerController, KaitenController kaitenController)
    {
        this.moveController = moveController;
        this.clearMenuController = clearMenuController;
        this.playerController = playerController;
        this.kaitenController = kaitenController;
        moveExecutor = new MoveExecutor();
    }

    public void Init(int chapterIndex, int stageIndex, int stageCount)
    {
        Cancel();
        this.chapterIndex = chapterIndex;
        this.stageIndex = stageIndex;
        this.stageCount = stageCount;
        IsGoal = false;

        state = new StateOriginator(StageManager.GetStart()[1], StageManager.GetStart()[0], StageManager.GetKaitenWalls());
        history = new StateCaretaker();
        history.Push(state.SaveState());

        playerController.Init(state);
        kaitenController.Init(state);
        StateChanged?.Invoke();
    }

    public void Move(Direction dir)
    {
        if (dir == Direction.None || IsGoal || history == null) return;
        if (running)
        {
            if (queue.Count < GameConfig.InputBufferSize) queue.Enqueue(dir);
            return;
        }
        _ = RunMoves(dir);
    }

    private async Task RunMoves(Direction dir)
    {
        running = true;
        int gen = generation;
        try
        {
            while (true)
            {
                MoveStarted?.Invoke();
                // 論理を進め、その手を見た目の再生より先に確定する。
                MoveSimulation sim = moveExecutor.Simulate(state, dir);
                if (sim.Moved)
                {
                    state.IncrementTurn();
                    history.Push(state.SaveState());
                    if (StageManager.IsGoal(state.py, state.px))
                    {
                        IsGoal = true;
                        queue.Clear();
                        int clearedBefore = SaveData.ClearedCount(chapterIndex, stageCount);
                        SaveData.AddClear(chapterIndex, stageIndex);
                        if (clearedBefore < stageCount && SaveData.ClearedCount(chapterIndex, stageCount) == stageCount &&
                            GameSession.Instance != null)
                            GameSession.Instance.completedChapter = chapterIndex;
                    }
                    StateChanged?.Invoke();
                }

                await Play(sim, gen);
                if (gen != generation) return;
                if (IsGoal)
                {
                    SoundManager.Instance.Play(GameSound.Goal);
                    playerController.Celebrate(kaitenController.WallColor);
                    clearMenuController.SetActiveClearMenu(chapterIndex, stageIndex);
                    break;
                }
                if (queue.Count == 0) break;
                dir = queue.Dequeue();
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }
        finally
        {
            if (gen == generation) running = false;
        }
    }

    private async Task Play(MoveSimulation sim, int gen)
    {
        bool slidePlayed = false;
        foreach (MoveResult step in sim.Steps)
        {
            bool enteringIce = StageManager.IsIce(step.toY, step.toX);
            if ((step.fromIce || enteringIce) && !slidePlayed)
            {
                SoundManager.Instance.Play(GameSound.Slide);
                slidePlayed = true;
            }
            if (step.rotations.Count > 0)
                SoundManager.Instance.Play(GameSound.Rotate, step.rotations.Count > 1);
            else if (!slidePlayed) SoundManager.Instance.Play(GameSound.Move);
            await moveController.Animate(step, step == sim.Steps[0]);
            if (gen != generation) return;
        }
        if (sim.Rebound != null)
        {
            SoundManager.Instance.Play(GameSound.Blocked);
            await moveController.AnimateRebound(sim.Rebound);
        }
    }

    // 古い await の続きが、次の面の状態を触らないように世代を変える。
    public void Cancel()
    {
        generation++;
        queue.Clear();
        running = false;
        if (moveController != null) moveController.Cancel();
        if (playerController != null) playerController.Cleanup();
        if (kaitenController != null) kaitenController.CancelFeedback();
        VisualsCancelled?.Invoke();
    }

    // flash: 戻った物を光らせるか。長押しで続けて戻るときは光らせない（点滅に見えるため）。
    public void Undo(bool flash = true)
    {
        if (history == null || (!running && history.Count <= 1)) return;
        StateMemento before = state.SaveState();
        Cancel();
        SoundManager.Instance.Play(GameSound.Undo);
        IsGoal = false;
        clearMenuController.SetActive(false);

        // 再生中でもその手は確定済みなので、履歴を一つ戻す。
        if (history.Count > 1) history.Pop();
        state.RestoreState(history.Peek());
        playerController.Init(state);
        kaitenController.Init(state);
        if (flash)
        {
            if (before.px != state.px || before.py != state.py) playerController.FlashUndo();
            kaitenController.FlashUndo(before, state);
        }
        Debug.Log("Turn: " + state.turn);
        StateChanged?.Invoke();
    }

    public void Restart()
    {
        if (history == null) return;
        bool wasGoal = IsGoal;
        Cancel();
        SoundManager.Instance.Play(GameSound.Restart);
        IsGoal = false;
        clearMenuController.SetActive(false);

        StateMemento first = history.PeekFirst();
        if (wasGoal)
            history.ResetToFirst();
        else if (!StateMemento.SameBoard(history.Peek(), first))
        {
            state.RestoreState(first);
            history.Push(state.SaveState());
        }
        state.RestoreState(history.Peek());

        playerController.Init(state);
        kaitenController.Init(state);
        kaitenController.PlayIntro(GameConfig.RestartIntroDuration);
        playerController.PlayIntro(GameConfig.RestartIntroDuration);
        StateChanged?.Invoke();
    }
}
