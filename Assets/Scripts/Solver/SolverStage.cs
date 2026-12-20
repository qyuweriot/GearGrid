// 友人の C++ BFS 版 https://github.com/imo1-nu/GearGrid_solver をもとに、ゲームの C# ルールで実装。
using System;
using System.Collections.Generic;

namespace GearGrid.Solver
{
    /// <summary>盤面を一度だけ保持し、CW 回転数を周期で正規化して long に詰める。</summary>
    public sealed class SolverStage
    {
        internal readonly string[] Walls;
        internal readonly int[] PivotX, PivotY;
        internal readonly bool[] Douzi;
        private readonly int[] periods;
        private readonly int[][][] shapes;
        private readonly bool[][][] occupied;
        private readonly (int x, int y)[][][] armCells;
        private readonly sbyte[][][] overlaps;
        private readonly int[][] groups;
        private readonly int positionBits;
        private readonly long positionMask;
        public int Width { get; }
        public int Height { get; }
        public int WallCount => periods.Length;
        public long StartState { get; }

        public SolverStage(int width, int height, string[] walls, IList<int[]> kaitenWall4, IList<bool> isDouzi)
        {
            if (width <= 0 || height <= 0 || (long)width * height > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(width));
            if (walls == null || walls.Length != height) throw new ArgumentException("行数が不一致です。", nameof(walls));
            if (kaitenWall4 == null || isDouzi == null || kaitenWall4.Count != isDouzi.Count || kaitenWall4.Count > 10)
                throw new ArgumentException("回転壁は 0〜9 番、同時回転フラグと同数が必要です。");
            Width = width;
            Height = height;
            Walls = (string[])walls.Clone();
            int cells = width * height;
            positionBits = 1;
            while ((1L << positionBits) < cells) positionBits++;
            // BFS の親情報に方向の 2bit を追加できる範囲。
            if (positionBits + kaitenWall4.Count * 3 > 61) throw new ArgumentException("状態が long に収まりません。");
            positionMask = (1L << positionBits) - 1;
            int start = -1;
            for (int y = 0; y < height; y++)
            {
                if (walls[y] == null || walls[y].Length != width) throw new ArgumentException("列数が不一致です。", nameof(walls));
                for (int x = 0; x < width; x++)
                    if (walls[y][x] == 's' && start < 0) start = y * width + x;
            }
            if (start < 0) throw new ArgumentException("スタートがありません。", nameof(walls));
            StartState = start;
            int count = kaitenWall4.Count;
            PivotX = new int[count]; PivotY = new int[count]; Douzi = new bool[count];
            periods = new int[count]; shapes = new int[count][][];
            armCells = new (int x, int y)[count][][];
            occupied = new bool[count][][]; overlaps = new sbyte[count][][]; groups = new int[count][];
            for (int n = 0; n < count; n++)
            {
                PivotX[n] = PivotY[n] = -1;
                for (int y = 0; y < height && PivotX[n] < 0; y++)
                    for (int x = 0; x < width; x++)
                        if (walls[y][x] == (char)('0' + n)) { PivotX[n] = x; PivotY[n] = y; break; }
                if (PivotX[n] < 0) throw new ArgumentException("回転壁の軸がありません: " + n);
                Douzi[n] = isDouzi[n];
                var arms = new int[8];
                if (kaitenWall4[n] == null || kaitenWall4[n].Length != 4) throw new ArgumentException("腕は上左下右の4本です。");
                for (int d = 0; d < 4; d++)
                {
                    if (kaitenWall4[n][d] < 0) throw new ArgumentException("腕の長さは非負です。");
                    arms[d * 2] = kaitenWall4[n][d];
                }
                int period = 1;
                for (; period < 8; period++)
                {
                    bool same = true;
                    for (int d = 0; d < 8; d++) if (arms[d] != arms[(d + period) % 8]) same = false;
                    if (same) break;
                }
                periods[n] = period;
                armCells[n] = new (int x, int y)[period][];
                shapes[n] = new int[period][]; occupied[n] = new bool[period][]; overlaps[n] = new sbyte[period][];
                for (int r = 0; r < period; r++)
                {
                    var shape = new int[8];
                    var cellsAtRotation = new bool[cells];
                    var orderedCells = new List<(int x, int y)>();
                    for (int d = 0; d < 8; d++)
                    {
                        shape[d] = arms[(d + r) % 8];
                        for (int k = 1; k <= shape[d]; k++)
                        {
                            int x = PivotX[n] + Directions.Dx[d] * k, y = PivotY[n] - Directions.Dy[d] * k;
                            orderedCells.Add((x, y));
                            if (InBounds(x, y)) cellsAtRotation[y * width + x] = true;
                        }
                    }
                    armCells[n][r] = orderedCells.ToArray();
                    shapes[n][r] = shape;
                    occupied[n][r] = cellsAtRotation;
                    overlaps[n][r] = new[] { PrecomputeOverlap(n, shape, false), PrecomputeOverlap(n, shape, true) };
                }
            }
            for (int n = 0; n < count; n++)
            {
                var group = new List<int>();
                for (int j = 0; j < count; j++) if (Douzi[n] ? Douzi[j] : j == n) group.Add(j);
                groups[n] = group.ToArray();
            }
        }

        internal bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        internal bool IsBlocked(int x, int y) => Walls[y][x] == '#' || char.IsDigit(Walls[y][x]);
        public int GetPeriod(int wall) => periods[wall];

        /// <summary>壁 wall を姿勢 rotation から cw 向きに 45 度回すとき、固定壁・軸に当たるか。0=回せる、1=当たる、-1=盤外。</summary>
        public sbyte RotationBlocked(int wall, int rotation, bool cw) => overlaps[wall][rotation % periods[wall]][cw ? 1 : 0];

        /// <summary>d=0..7、距離の昇順の腕マス。返却配列の変更は盤面に影響しない。</summary>
        public (int x, int y)[] GetArmCells(int wall, int rotation)
        {
            if (rotation < 0) throw new ArgumentOutOfRangeException(nameof(rotation));
            return ((int x, int y)[])armCells[wall][rotation % periods[wall]].Clone();
        }
        private int Rotation(long state, int wall) => (int)((state >> (positionBits + wall * 3)) & 7);

        private sbyte PrecomputeOverlap(int n, int[] arms, bool cw)
        {
            for (int d = 0; d < 8; d++)
                for (int k = 1; k <= arms[d]; k++)
                {
                    int end = (d + (cw ? 7 : 1)) % 8;
                    int sx = PivotX[n] + Directions.Dx[d] * k, sy = PivotY[n] - Directions.Dy[d] * k;
                    int ex = PivotX[n] + Directions.Dx[end] * k, ey = PivotY[n] - Directions.Dy[end] * k;
                    for (int i = 1; i <= k; i++)
                    {
                        int x = sx + (ex - sx) * i / k, y = sy + (ey - sy) * i / k;
                        // 元コードは範囲外を壁扱いせず例外になる。未到達の姿勢の事前計算では保留する。
                        if (!InBounds(x, y)) return -1;
                        if (IsBlocked(x, y)) return 1;
                    }
                }
            return 0;
        }

        public bool IsGoal(long state)
        {
            int cell = (int)(state & positionMask);
            return Walls[cell / Width][cell % Width] == 'g';
        }

        /// <summary>state は StartState / TryEncode / TryStep が返した正規状態を渡す。</summary>
        public bool TryStep(long state, Direction dir, out long next)
        {
            Directions.Validate(dir);
            next = state;
            bool moved = false;
            int cell = (int)(state & positionMask), px = cell % Width, py = cell / Width;
            int dx = Directions.Dx[(int)dir], dy = Directions.Dy[(int)dir];
            while (true)
            {
                int nx = px + dx, ny = py - dy;
                if (!InBounds(nx, ny) || IsBlocked(nx, ny)) break;
                int target = ny * Width + nx, pushed = -1;
                for (int n = 0; n < WallCount; n++)
                    if (occupied[n][Rotation(next, n)][target]) { pushed = n; break; }
                if (pushed >= 0)
                {
                    int torque = dx * (PivotY[pushed] - py) + dy * (PivotX[pushed] - px);
                    if (torque == 0) break;
                    bool cw = torque > 0, blocked = false;
                    foreach (int n in groups[pushed])
                    {
                        sbyte overlap = overlaps[n][Rotation(next, n)][cw ? 1 : 0];
                        if (overlap < 0) throw new IndexOutOfRangeException("回転軌道が盤外です（ゲーム側も範囲外参照）。");
                        if (overlap != 0) { blocked = true; break; }
                    }
                    if (blocked) break;
                    foreach (int n in groups[pushed])
                    {
                        int shift = positionBits + n * 3;
                        int r = (Rotation(next, n) + (cw ? 1 : periods[n] - 1)) % periods[n];
                        next = (next & ~(7L << shift)) | ((long)r << shift);
                    }
                }
                next = (next & ~positionMask) | (long)target;
                px = nx; py = ny; moved = true;
                if (Walls[py][px] != '_') break;
            }
            return moved;
        }

        public bool TryEncode(int px, int py, IList<int[]> arms8, out long state)
        {
            state = 0;
            if (!InBounds(px, py) || arms8 == null || arms8.Count != WallCount) return false;
            long encoded = py * Width + px;
            for (int n = 0; n < WallCount; n++)
            {
                if (arms8[n] == null || arms8[n].Length != 8) return false;
                int matched = -1;
                for (int r = 0; r < periods[n]; r++)
                {
                    bool same = true;
                    for (int d = 0; d < 8; d++) if (arms8[n][d] != shapes[n][r][d]) { same = false; break; }
                    if (same) { matched = r; break; }
                }
                if (matched < 0) return false;
                encoded |= (long)matched << (positionBits + n * 3);
            }
            state = encoded;
            return true;
        }

        public void Decode(long state, out int px, out int py, out int[][] arms8)
        {
            int cell = (int)(state & positionMask);
            px = cell % Width; py = cell / Width;
            arms8 = new int[WallCount][];
            for (int n = 0; n < WallCount; n++) arms8[n] = (int[])shapes[n][Rotation(state, n)].Clone();
        }
    }
}
