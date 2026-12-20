// 友人の C++ BFS 版 https://github.com/imo1-nu/GearGrid_solver をもとに、ゲームの C# ルールで実装。
using System;

namespace GearGrid.Solver
{
    public enum Direction { U = 0, UL = 1, L = 2, DL = 3, D = 4, DR = 5, R = 6, UR = 7 }

    internal static class Directions
    {
        internal static readonly int[] Dx = { 0, -1, -1, -1, 0, 1, 1, 1 };
        internal static readonly int[] Dy = { 1, 1, 0, -1, -1, -1, 0, 1 };

        internal static void Validate(Direction dir)
        {
            if (dir != Direction.U && dir != Direction.L && dir != Direction.D && dir != Direction.R)
                throw new ArgumentOutOfRangeException(nameof(dir), "入力は U/L/D/R のみです。");
        }
    }
}
