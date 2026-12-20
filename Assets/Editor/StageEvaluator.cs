using System;
using System.Collections.Generic;
using System.Text;
using GearGrid.Solver;
using SolverDirection = GearGrid.Solver.Direction;

public static class StageEvaluator
{
    private const int MaxStates = 200000;

    public sealed class Result
    {
        public readonly List<StageRules.Problem> Problems = new List<StageRules.Problem>();
        public bool Solved;
        public int MinMoves = -1;
        public string Moves = "";
        public int Pushes;
        public int ReachableStates;
        public int MinRotations = -1;
        public string Error = "";
    }

    public static Result Evaluate(int width, int height, string[] walls, IList<int[]> arms, IList<bool> douzi)
    {
        var result = new Result();
        using (var work = Begin(width, height, walls, arms, douzi, result, true))
            while (work.MoveNext()) { }
        return result;
    }

    // update から一状態ずつ進められる。例外も結果として返す。
    public static IEnumerator<int> Begin(int width, int height, string[] walls, IList<int[]> arms,
                                        IList<bool> douzi, Result result, bool synchronous = false)
    {
        using (var work = Run(width, height, walls, arms, douzi, result, synchronous))
        {
            while (true)
            {
                bool more;
                try { more = work.MoveNext(); }
                catch (Exception ex)
                {
                    result.Solved = false;
                    result.Error = ex is IndexOutOfRangeException ? "回転軌道が盤外です（ゲーム側も範囲外参照）。" : ex.Message;
                    StageRules.Add(result.Problems, true, result.Error);
                    yield break;
                }
                if (!more) yield break;
                yield return 0;
            }
        }
    }

    private static IEnumerator<int> Run(int width, int height, string[] walls, IList<int[]> arms,
                                       IList<bool> douzi, Result result, bool synchronous)
    {
        result.Problems.AddRange(StageRules.Check(width, height, walls, arms, douzi));
        if (result.Problems.Exists(p => p.Blocking)) yield break;
        var stage = new SolverStage(width, height, walls, arms, douzi);
        var data = new StepData(stage, walls, douzi);
        var search = synchronous ? SolverSearch.Solve(stage, stage.StartState, MaxStates)
                                 : new SolverSearch(stage, stage.StartState, MaxStates);
        while (search.Status == SearchStatus.Running)
        {
            search.Step(1);
            yield return 0;
        }
        if (search.Status == SearchStatus.Found)
        {
            var path = search.GetPath();
            result.MinMoves = path.Count;
            var moves = new StringBuilder();
            long state = stage.StartState;
            foreach (var dir in path)
            {
                stage.TryStep(state, dir, out long next);
                if ((state >> data.Bits) != (next >> data.Bits)) result.Pushes++;
                state = next;
                moves.Append(dir.ToString());
            }
            result.Moves = moves.ToString();
            result.Solved = true;
        }
        else result.Error = search.Status == SearchStatus.LimitExceeded ? "探索の上限 200,000 状態を超えた" : "解けない（解なし）";

        var seen = new HashSet<long> { stage.StartState };
        var queue = new Queue<long>();
        queue.Enqueue(stage.StartState);
        while (queue.Count > 0)
        {
            long state = queue.Dequeue();
            StageRules.CheckState(stage, walls, state, result.Problems);
            if (result.Problems.Exists(p => p.Blocking)) yield break;
            for (int d = 0; d < 4; d++)
                if (stage.TryStep(state, (SolverDirection)(d * 2), out long next) && seen.Add(next))
                {
                    if (seen.Count > MaxStates) throw new InvalidOperationException("到達状態数の上限超過");
                    queue.Enqueue(next);
                }
            yield return 0;
        }
        result.ReachableStates = seen.Count;
        if (!result.Solved) { StageRules.Add(result.Problems, search.Status == SearchStatus.LimitExceeded, search.Status == SearchStatus.LimitExceeded ? "到達状態数の上限超過" : "解なし"); yield break; }
        // 回転させる手の割合（30%）は生成のときの目安で、作者の条件ではないので知らせにしない（数の欄に出す）。

        var distances = new Dictionary<long, int> { [stage.StartState] = 0 };
        var heap = new MinHeap();
        heap.Add(stage.StartState, 0);
        while (heap.Count > 0)
        {
            var entry = heap.Pop();
            if (distances[entry.State] != entry.Cost) continue;
            // 最初に取り出したゴールで最少回転数が確定する。
            if (stage.IsGoal(entry.State)) { result.MinRotations = entry.Cost; yield break; }
            for (int d = 0; d < 4; d++)
                if (data.StepCounting(entry.State, (SolverDirection)(d * 2), out long next, out int rotations))
                {
                    int cost = entry.Cost + rotations;
                    if (distances.TryGetValue(next, out int known) && known <= cost) continue;
                    distances[next] = cost;
                    if (distances.Count > MaxStates) throw new InvalidOperationException("回転探索の上限 200,000 状態を超えた");
                    heap.Add(next, cost);
                }
            yield return 0;
        }
        throw new InvalidOperationException("解なし（回転の最少回数）");
    }

    public static bool UselessIce(string[] walls, int x, int y)
    {
        return (Stops(walls, x, y - 1) || Stops(walls, x, y + 1)) &&
               (Stops(walls, x - 1, y) || Stops(walls, x + 1, y));
    }

    private static bool Stops(string[] walls, int x, int y)
    {
        return y < 0 || y >= walls.Length || x < 0 || x >= walls[y].Length ||
               walls[y][x] == '#' || char.IsDigit(walls[y][x]);
    }

    private sealed class StepData
    {
        public readonly int Bits = 1;
        private readonly long mask;
        private readonly SolverStage stage;
        private readonly string[] walls;
        private readonly int[] pivotX, pivotY;
        private readonly bool[][][] occupied;
        private readonly int[][] groups;

        public StepData(SolverStage stage, string[] walls, IList<bool> douzi)
        {
            this.stage = stage;
            this.walls = walls;
            while ((1L << Bits) < (long)stage.Width * stage.Height) Bits++;
            mask = (1L << Bits) - 1;
            pivotX = new int[stage.WallCount]; pivotY = new int[stage.WallCount];
            occupied = new bool[stage.WallCount][][];
            groups = new int[stage.WallCount][];
            for (int n = 0; n < stage.WallCount; n++)
            {
                bool found = false;
                for (int y = 0; y < stage.Height && !found; y++)
                    for (int x = 0; x < stage.Width; x++)
                        if (walls[y][x] == (char)('0' + n))
                        { pivotX[n] = x; pivotY[n] = y; found = true; break; }
                occupied[n] = new bool[stage.GetPeriod(n)][];
                for (int r = 0; r < stage.GetPeriod(n); r++)
                {
                    var cells = new bool[stage.Width * stage.Height];
                    foreach (var cell in stage.GetArmCells(n, r))
                        if (InBounds(cell.x, cell.y)) cells[cell.y * stage.Width + cell.x] = true;
                    occupied[n][r] = cells;
                }
                var group = new List<int>();
                for (int j = 0; j < stage.WallCount; j++) if (douzi[n] ? douzi[j] : j == n) group.Add(j);
                groups[n] = group.ToArray();
            }
        }

        private bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < stage.Width && y < stage.Height;
        private int Rotation(long state, int wall) => (int)((state >> (Bits + wall * 3)) & 7);

        public bool StepCounting(long state, SolverDirection dir, out long next, out int rotations)
        {
            bool expectedMoved = stage.TryStep(state, dir, out long expected);
            next = state; rotations = 0;
            bool moved = false;
            int cell = (int)(state & mask), px = cell % stage.Width, py = cell / stage.Width;
            int dx = dir == SolverDirection.L ? -1 : dir == SolverDirection.R ? 1 : 0;
            int dy = dir == SolverDirection.U ? 1 : dir == SolverDirection.D ? -1 : 0;
            while (true)
            {
                int nx = px + dx, ny = py - dy;
                if (!InBounds(nx, ny) || Stops(walls, nx, ny)) break;
                int target = ny * stage.Width + nx, pushed = -1;
                for (int n = 0; n < stage.WallCount; n++)
                    if (occupied[n][Rotation(next, n)][target]) { pushed = n; break; }
                if (pushed >= 0)
                {
                    int torque = dx * (pivotY[pushed] - py) + dy * (pivotX[pushed] - px);
                    if (torque == 0) break;
                    bool cw = torque > 0, blocked = false;
                    foreach (int n in groups[pushed])
                    {
                        sbyte overlap = stage.RotationBlocked(n, Rotation(next, n), cw);
                        if (overlap < 0) throw new IndexOutOfRangeException("回転軌道が盤外です（ゲーム側も範囲外参照）。");
                        if (overlap != 0) { blocked = true; break; }
                    }
                    if (blocked) break;
                    foreach (int n in groups[pushed])
                    {
                        int shift = Bits + n * 3, period = stage.GetPeriod(n);
                        int r = (Rotation(next, n) + (cw ? 1 : period - 1)) % period;
                        next = (next & ~(7L << shift)) | ((long)r << shift);
                    }
                    rotations++;
                }
                next = (next & ~mask) | (long)target;
                px = nx; py = ny; moved = true;
                if (walls[py][px] != '_') break;
            }
            if (moved != expectedMoved || next != expected)
                throw new InvalidOperationException($"StepCounting と TryStep が不一致: state={state} dir={dir}");
            return moved;
        }
    }

    // Unity の標準ライブラリでも使える二分ヒープ。
    private sealed class MinHeap
    {
        internal struct Entry { public long State; public int Cost; }
        private readonly List<Entry> items = new List<Entry>();
        public int Count => items.Count;
        public void Add(long state, int cost)
        {
            var entry = new Entry { State = state, Cost = cost };
            int i = items.Count;
            items.Add(entry);
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (items[parent].Cost <= cost) break;
                items[i] = items[parent]; i = parent;
            }
            items[i] = entry;
        }
        public Entry Pop()
        {
            var first = items[0];
            var last = items[items.Count - 1];
            items.RemoveAt(items.Count - 1);
            if (items.Count == 0) return first;
            int i = 0;
            while (i * 2 + 1 < items.Count)
            {
                int child = i * 2 + 1;
                if (child + 1 < items.Count && items[child + 1].Cost < items[child].Cost) child++;
                if (last.Cost <= items[child].Cost) break;
                items[i] = items[child]; i = child;
            }
            items[i] = last;
            return first;
        }
    }
}
