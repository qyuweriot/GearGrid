// 友人の C++ BFS 版 https://github.com/imo1-nu/GearGrid_solver をもとに、ゲームの C# ルールで実装。
using System;

namespace GearGrid.Solver
{
    /// <summary>検証専用。回転表・状態圧縮を使わず、ゲームの配列操作を直接再現する。</summary>
    public sealed class ReferenceRules
    {
        private readonly SolverStage stage;
        public ReferenceRules(SolverStage stage) { this.stage = stage ?? throw new ArgumentNullException(nameof(stage)); }

        public bool TryStep(ref int px, ref int py, int[][] arms, Direction dir)
        {
            Directions.Validate(dir);
            bool moved = false;
            while (CanMove(px, py, arms, dir))
            {
                Execute(ref px, ref py, arms, dir);
                moved = true;
                if (stage.Walls[py][px] != '_') break;
            }
            return moved;
        }

        public bool IsGoal(int px, int py) => stage.Walls[py][px] == 'g';

        private int WallIndex(int[][] arms, int x, int y)
        {
            for (int n = 0; n < arms.Length; n++)
                for (int d = 0; d < arms[n].Length; d++)
                    for (int k = 1; k <= arms[n][d]; k++)
                        if (stage.PivotX[n] + Directions.Dx[d] * k == x && stage.PivotY[n] - Directions.Dy[d] * k == y)
                            return n;
            return -1;
        }

        private float Torque(int px, int py, Direction dir, int n) =>
            Directions.Dx[(int)dir] * (stage.PivotY[n] - py) + Directions.Dy[(int)dir] * (stage.PivotX[n] - px);

        private bool CanMove(int px, int py, int[][] arms, Direction dir)
        {
            int nx = px + Directions.Dx[(int)dir], ny = py - Directions.Dy[(int)dir];
            if (!stage.InBounds(nx, ny)) return false;
            if (stage.IsBlocked(nx, ny)) return false;
            int index = WallIndex(arms, nx, ny);
            if (index < 0) return true;
            float torque = Torque(px, py, dir, index);
            if (torque == 0) return false;
            for (int n = 0; n < arms.Length; n++)
                if ((stage.Douzi[index] ? stage.Douzi[n] : n == index) && IsOverlap(arms[n], n, torque > 0)) return false;
            return true;
        }

        private bool IsOverlap(int[] wall, int num, bool isCW)
        {
            for (int dir = 0; dir < wall.Length; dir++)
            {
                if (wall[dir] == 0) continue;
                for (int dis = 1; dis <= wall[dir]; dis++)
                {
                    int newDir = (dir + (isCW ? 7 : 1)) % 8;
                    int startX = stage.PivotX[num] + Directions.Dx[dir] * dis;
                    int startY = stage.PivotY[num] - Directions.Dy[dir] * dis;
                    int endX = stage.PivotX[num] + Directions.Dx[newDir] * dis;
                    int endY = stage.PivotY[num] - Directions.Dy[newDir] * dis;
                    for (int k = 1; k <= dis; k++)
                    {
                        int checkX = startX + (endX - startX) * k / dis;
                        int checkY = startY + (endY - startY) * k / dis;
                        if (stage.IsBlocked(checkX, checkY)) return true;
                    }
                }
            }
            return false;
        }

        private void Execute(ref int px, ref int py, int[][] arms, Direction dir)
        {
            int dx = Directions.Dx[(int)dir], dy = Directions.Dy[(int)dir];
            int index = WallIndex(arms, px + dx, py - dy);
            if (index >= 0)
            {
                bool isCW = Torque(px, py, dir, index) > 0;
                for (int n = 0; n < arms.Length; n++)
                {
                    if (!(stage.Douzi[index] ? stage.Douzi[n] : n == index)) continue;
                    var shifted = new int[8];
                    for (int i = 0; i < 8; i++)
                        if (isCW) shifted[i] = arms[n][(i + 1) % 8];
                        else shifted[(i + 1) % 8] = arms[n][i];
                    arms[n] = shifted;
                }
            }
            px += dx; py -= dy;
        }
    }
}
