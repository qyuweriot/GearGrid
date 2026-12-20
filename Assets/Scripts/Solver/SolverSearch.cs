// 友人の C++ BFS 版 https://github.com/imo1-nu/GearGrid_solver をもとに、ゲームの C# ルールで実装。
using System;
using System.Collections.Generic;

namespace GearGrid.Solver
{
    public enum SearchStatus { Running, Found, Unsolvable, LimitExceeded }

    /// <summary>単一スレッドで中断・再開できる BFS。maxStates は開始状態を含む登録状態数の上限。</summary>
    public sealed class SolverSearch
    {
        private readonly SolverStage stage;
        private readonly long start;
        private readonly int maxStates;
        private readonly Dictionary<long, long> parents = new Dictionary<long, long>();
        private readonly Queue<long> queue = new Queue<long>();
        private long goal;
        public SearchStatus Status { get; private set; }
        public int ExpandedStates { get; private set; }
        public int VisitedStates => parents.Count;

        public SolverSearch(SolverStage stage, long startState, int maxStates)
        {
            this.stage = stage ?? throw new ArgumentNullException(nameof(stage));
            if (maxStates < 1) throw new ArgumentOutOfRangeException(nameof(maxStates));
            this.maxStates = maxStates;
            start = startState;
            parents.Add(start, 0);
            queue.Enqueue(start);
            Status = stage.IsGoal(start) ? SearchStatus.Found : SearchStatus.Running;
            goal = start;
        }

        public SearchStatus Step(int maxExpansions)
        {
            if (maxExpansions < 0) throw new ArgumentOutOfRangeException(nameof(maxExpansions));
            if (Status != SearchStatus.Running) return Status;
            for (int expanded = 0; expanded < maxExpansions && queue.Count > 0; expanded++)
            {
                long current = queue.Dequeue();
                ExpandedStates++;
                for (int input = 0; input < 4; input++)
                {
                    if (!stage.TryStep(current, (Direction)(input * 2), out long next) || parents.ContainsKey(next)) continue;
                    if (parents.Count >= maxStates) return Status = SearchStatus.LimitExceeded;
                    parents.Add(next, (current << 2) | (long)input);
                    if (stage.IsGoal(next)) { goal = next; return Status = SearchStatus.Found; }
                    queue.Enqueue(next);
                }
            }
            if (queue.Count == 0) Status = SearchStatus.Unsolvable;
            return Status;
        }

        public List<Direction> GetPath()
        {
            if (Status != SearchStatus.Found) throw new InvalidOperationException("解が見つかっていません。");
            var path = new List<Direction>();
            for (long current = goal; current != start;)
            {
                long packed = parents[current];
                path.Add((Direction)((packed & 3) * 2));
                current = packed >> 2;
            }
            path.Reverse();
            return path;
        }

        public static SolverSearch Solve(SolverStage stage, long startState, int maxStates = int.MaxValue)
        {
            var search = new SolverSearch(stage, startState, maxStates);
            while (search.Step(4096) == SearchStatus.Running) { }
            return search;
        }
    }
}
