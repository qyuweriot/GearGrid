#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using SolverDirection = GearGrid.Solver.Direction;

namespace GearGrid.Solver.Unity
{
    public static class SolverBridge
    {
        public static SolverStage FromStageData(StageData data)
        {
            var arms = new List<int[]>();
            var douzi = new List<bool>();
            foreach (KaitenWallData wall in data.kaitenWalls)
            {
                arms.Add(wall.kaitenwall);
                douzi.Add(wall.isDouzi);
            }
            return new SolverStage(data.width, data.height, data.walls, arms, douzi);
        }

        public static bool TryEncode(SolverStage stage, StateOriginator state, out long key)
        {
            key = 0;
            return state != null && stage.TryEncode(state.px, state.py, state.kaitenWalls, out key);
        }

        public static SolverDirection ToSolver(global::Direction dir) => (SolverDirection)dir;
        public static global::Direction ToGame(SolverDirection dir) => (global::Direction)dir;
    }
}
#endif
