using System;
using System.Collections.Generic;
using System.Linq;
using GearGrid.Solver;

public static class StageRules
{
    public sealed class Problem
    {
        public bool Blocking;
        public string Message;
        public (int x, int y)[] Cells;
        public override string ToString() => (Blocking ? "保存できない：" : "条件に合わない：") + Message;
    }
    public static void Add(List<Problem> list, bool blocking, string message, params (int x, int y)[] cells)
    {
        if (!list.Any(p => p.Blocking == blocking && p.Message == message && p.Cells.SequenceEqual(cells)))
            list.Add(new Problem { Blocking = blocking, Message = message, Cells = cells });
    }
    public static List<Problem> Check(int width, int height, string[] walls, IList<int[]> arms, IList<bool> douzi)
    {
        var result = new List<Problem>();
        if (width < 3 || height < 3 || walls == null || walls.Length != height || walls.Any(r => r == null || r.Length != width) || arms == null || arms.Count > 10 || douzi == null || douzi.Count != arms.Count)
        { Add(result, true, "盤面の寸法・回転壁が不正"); return result; }
        int starts = 0, goals = 0;
        var pivots = new (int x, int y)[arms.Count]; var counts = new int[arms.Count];
        for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
        {
            char c = walls[y][x]; bool border = x == 0 || y == 0 || x == width - 1 || y == height - 1;
            if (border && c != '#' && c != 'g') Add(result, true, "外周が壁でない", (x,y));
            if (c == 's')
            {
                starts++;
                if (border) Add(result, true, "外周のスタート", (x,y));
                if (x != 1 && y != 1 && x != width - 2 && y != height - 2) Add(result, false, "スタートが外枠に接していない", (x,y));
            }
            else if (c == 'g')
            {
                goals++;
                if (!border || ((x == 0 || x == width - 1) && (y == 0 || y == height - 1))) Add(result, true, "出口が不正", (x,y));
                char inside = walls[Math.Max(1, Math.Min(height-2,y))][Math.Max(1, Math.Min(width-2,x))];
                if (inside == '#' || char.IsDigit(inside)) Add(result, true, "出口が塞がれている", (x,y));
            }
            else if (c >= '0' && c <= '9')
            {
                int n = c - '0';
                if (border || n >= counts.Length) Add(result, true, "軸番号が不正", (x,y));
                if (n < counts.Length) { counts[n]++; pivots[n] = (x,y); }
            }
            else if (c != '#' && c != '.' && c != '_') Add(result, true, "未知の文字", (x,y));
        }
        if (starts != 1 || goals != 1 || counts.Any(n => n != 1)) Add(result, true, "スタート・ゴール・軸の個数が不正");
        var used = new HashSet<(int,int)>(); int[] dx = {0,-1,0,1}, dy = {-1,0,1,0};
        for (int n = 0; n < arms.Count; n++)
        {
            var a = arms[n];
            if (a == null || a.Length != 4 || a.Any(v => v < 0 || v > Math.Max(width,height)) || !a.Any(v => v > 0)) { Add(result,true,"腕が不正",pivots[n]); continue; }
            if (counts[n] != 1) continue;
            for (int d = 0; d < 4; d++) for (int k = 1; k <= a[d]; k++)
            {
                int x = pivots[n].x + dx[d]*k, y = pivots[n].y + dy[d]*k;
                if (x <= 0 || y <= 0 || x >= width-1 || y >= height-1 || (walls[y][x] != '.' && walls[y][x] != '_') || !used.Add((x,y))) Add(result,true,"初期の腕が床・氷以外、または重複",(x,y));
            }
        }
        if (result.Any(p => p.Blocking)) return result;
        var stage = new SolverStage(width,height,walls,arms,douzi);
        foreach (string message in DiagonalStops(stage))
        {
            int n = int.Parse(message.Substring(1, message.IndexOf(':')-1));
            Add(result,false,message,pivots[n]);
        }
        foreach (string message in DouziStops(stage,douzi)) Add(result,false,message);
        if (douzi.Count(d => d) == 1) Add(result,false,"同時回転が1枚だけ",pivots[Enumerable.Range(0,douzi.Count).First(n => douzi[n])]);
        for (int y = 1; y < height-1; y++) for (int x = 1; x < width-1; x++)
            if (walls[y][x] == '_' && StageEvaluator.UselessIce(walls,x,y)) Add(result,false,$"意味のない氷({x},{y})",(x,y));
        return result;
    }
    public static void CheckState(SolverStage stage, string[] walls, long state, List<Problem> result)
    {
        int bits = 1;
        while ((1L << bits) < (long)stage.Width * stage.Height) bits++;
        int player = (int)(state & ((1L << bits)-1));
        var occupied = new HashSet<int>();
        for (int n = 0; n < stage.WallCount; n++)
            foreach (var cell in stage.GetArmCells(n, (int)((state >> (bits+n*3)) & 7)))
            {
                int x = cell.x, y = cell.y;
                if (x < 0 || y < 0 || x >= stage.Width || y >= stage.Height) { Add(result,true,"腕が盤外",(x,y)); continue; }
                int index = y*stage.Width+x;
                if (!occupied.Add(index) || char.IsDigit(walls[y][x]) || walls[y][x] == 'g') Add(result,true,"到達状態で腕が重なる",(x,y));
                // 手作り 7-5 にある腕とプレイヤーの重なりは警告にする。
                if (index == player) Add(result,false,"到達状態で腕が重なる",(x,y));
            }
    }
    public static List<string> DiagonalStops(SolverStage stage)
    {
        var result = new List<string>();
        for (int n = 0; n < stage.WallCount; n++)
        {
            int period = stage.GetPeriod(n);
            var seen = new bool[period]; seen[0] = true;
            var queue = new Queue<int>(); queue.Enqueue(0);
            while (queue.Count > 0)
            {
                int r = queue.Dequeue();
                for (int d = 0; d < 2; d++)
                {
                    bool cw = d == 1;
                    int next = (r + (cw ? 1 : period - 1)) % period;
                    if (stage.RotationBlocked(n, r, cw) == 0 && !seen[next]) { seen[next] = true; queue.Enqueue(next); }
                }
            }
            for (int r = 1; r < period; r += 2)
                if (seen[r] && (stage.RotationBlocked(n, r, true) != 0 || stage.RotationBlocked(n, r, false) != 0)) result.Add($"軸{n}:姿勢{r}");
        }
        return result;
    }
    public static bool UselessIce(int x, int y, Func<int, int, bool> blocked) =>
        (blocked(x, y - 1) || blocked(x, y + 1)) && (blocked(x - 1, y) || blocked(x + 1, y));

    public static List<string> DouziStops(SolverStage stage, IList<bool> douzi)
    {
        var result = new List<string>();
        var members = Enumerable.Range(0, stage.WallCount).Where(n => douzi[n]).ToArray();
        if (members.Length < 2) return result;
        var seen = new bool[8]; seen[0] = true;
        var queue = new Queue<int>(); queue.Enqueue(0);
        while (queue.Count > 0)
        {
            int k = queue.Dequeue();
            foreach (bool cw in new[] { false, true })
            {
                var stopped = members.Where(n => stage.RotationBlocked(n, k % stage.GetPeriod(n), cw) != 0).ToArray();
                if (stopped.Length > 0 && stopped.Length < members.Length)
                    result.Add($"同時回転:k={k} {(cw ? "cw" : "ccw")} 止まる[{string.Join(",", stopped)}] 回せる[{string.Join(",", members.Except(stopped))}]");
                if (k % 2 == 1 && stopped.Length > 0) result.Add($"同時回転:k={k} 斜めで止まる");
                int next = (k + (cw ? 1 : 7)) % 8;
                if (stopped.Length == 0 && !seen[next]) { seen[next] = true; queue.Enqueue(next); }
            }
        }
        return result;
    }
}
