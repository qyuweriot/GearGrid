using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StateMemento
{
    public readonly int turn;
    public readonly int px;
    public readonly int py;
    public readonly List<int[]> kaitenWalls;

    public static bool SameBoard(StateMemento a, StateMemento b)
    {
        if (a == null || b == null) return a == b;
        if (a.px != b.px || a.py != b.py || a.kaitenWalls.Count != b.kaitenWalls.Count) return false;
        for (int i = 0; i < a.kaitenWalls.Count; i++)
        {
            if (a.kaitenWalls[i].Length != b.kaitenWalls[i].Length) return false;
            for (int j = 0; j < a.kaitenWalls[i].Length; j++)
                if (a.kaitenWalls[i][j] != b.kaitenWalls[i][j]) return false;
        }
        return true;
    }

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

    // 最初の盤を読む
    public StateMemento PeekFirst()
    {
        if (history.Count == 0) return null;
        return history.ToArray()[history.Count - 1];
    }

    public void ResetToFirst()
    {
        var first = PeekFirst();
        if (first == null) return;
        history.Clear();
        // 最初の状態をスタックに戻す
        history.Push(first);
    }
}
