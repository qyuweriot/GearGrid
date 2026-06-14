using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StateMemento
{
    public readonly int turn;
    public readonly int px;
    public readonly int py;
    public readonly List<int[]> kaitenWalls;

    public StateMemento(int turn, int px, int py, List<int[]> kaitenWalls)
    {
        this.turn = turn;
        this.px = px;
        this.py = py;
        // ディープコピー
        this.kaitenWalls = new List<int[]>();
        foreach (var w in kaitenWalls)
        {
            this.kaitenWalls.Add((int[])w.Clone());
        }
    }
}

public class StateOriginator
{
    public int turn { get; private set; }
    public int px   { get; private set; }
    public int py   { get; private set; }
    public List<int[]> kaitenWalls { get; private set; }

    public StateOriginator(int sx, int sy, List<int[]> kaitenWalls)
    {
        turn = 0;
        px = sx;
        py = sy;
        this.kaitenWalls = kaitenWalls;
    }

    public void MovePlayer(int dx, int dy) { px += dx; py -= dy; }
    public void IncrementTurn() => turn++;
    public void UpdateKaitenWall(int index, int[] wall) => kaitenWalls[index] = wall;

    public StateMemento SaveState()
    {
        return new StateMemento(turn, px, py, kaitenWalls);
    }

    public void RestoreState(StateMemento memento)
    {
        if (memento == null) return;

        turn = memento.turn;
        px = memento.px;
        py = memento.py;

        kaitenWalls = new List<int[]>();
        foreach (var w in memento.kaitenWalls)
        {
            kaitenWalls.Add((int[])w.Clone());
        }
    }
}

public class StateCaretaker
{
    private Stack<StateMemento> history = new Stack<StateMemento>();
    public int Count => history.Count;

    public void Push(StateMemento memento)
    {
        history.Push(memento);
    }

    public StateMemento Pop()
    {
        if (history.Count == 0) return null;
        return history.Pop();
    }

    public StateMemento Peek()
    {
        if (history.Count == 0) return null;
        return history.Peek();
    }

    // restart用
    public StateMemento GetFirstAndReset()
    {
        if (history.Count == 0) return null;
        var first = history.ToArray()[history.Count - 1];
        history.Clear();
        // 最初の状態をスタックに戻す
        history.Push(first);
        return first;
    }
}
