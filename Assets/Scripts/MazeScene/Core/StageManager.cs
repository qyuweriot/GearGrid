using System.Collections.Generic;
using UnityEngine;

public static class StageManager
{
    public static StageData stageData;

    public static void SetStage(StageData data)
    {
        stageData = data;
    }

    public static bool IsInStage(int y, int x)
    {
        if (y < 0 || y >= stageData.height) return false;
        if (x < 0 || x >= stageData.width) return false;
        return true;
    }

    public static int[] GetStageSize()
    {
        return new int[] { stageData.height, stageData.width };
    }

    static char GetTile(int y, int x)
    {
        return stageData.walls[y][x];
    }

    public static bool IsWall(int y, int x)
    {
        return GetTile(y, x) == '#';
    }

    public static bool IsIce(int y, int x)
    {
        return GetTile(y, x) == '_';
    }

    public static bool IsAir(int y, int x)
    {
        return GetTile(y, x) == '.' || GetTile(y, x) == 's' || GetTile(y, x) == 'g';
    }

    public static bool IsPivot(int y, int x)
    {
        char c = GetTile(y, x);
        return char.IsDigit(c);
    }

    public static int[] GetStart()
    {
        for (int y = 0; y < stageData.height; y++)
        {
            for (int x = 0; x < stageData.width; x++)
            {
                if (GetTile(y, x) == 's')
                {
                    return new int[] { y, x };
                }
            }
        }
        return new int[] { -1, -1 };
    }

    public static bool IsGoal(int y, int x)
    {
        return GetTile(y, x) == 'g';
    }

    public static List<int[]> GetKaitenWalls()
    {
        List<int[]> kaitenWalls = new List<int[]>();

        foreach (var kw in stageData.kaitenWalls)
        {
            int[] kaitenWall = new int[8];

            kaitenWall[0] = kw.kaitenwall[0]; // 上
            kaitenWall[2] = kw.kaitenwall[1]; // 左
            kaitenWall[4] = kw.kaitenwall[2]; // 下
            kaitenWall[6] = kw.kaitenwall[3]; // 右

            kaitenWalls.Add(kaitenWall);
        }

        return kaitenWalls;
    }

    public static int GetKaitenWallCount()
    {
        return stageData.kaitenWalls.Count;
    }

    public static int[] GetPivot(int num)
    {
        for (int y = 0; y < stageData.height; y++)
        {
            for (int x = 0; x < stageData.width; x++)
            {
                if (stageData.walls[y][x] == char.Parse(num.ToString()))
                {
                    return new int[] { x, y };
                }
            }
        }

        return new int[] { -1, -1 };
    }

    public static float GetTorque(int y, int x, Direction dir, int num)
    {
        int[] pivot = GetPivot(num);

        // プレイヤーの移動方向、回転壁の中心からプレイヤーまでの距離を元にして、トルクを計算
        float torque = def.dx(dir) * (pivot[1] - y)
                         + def.dy(dir) * (pivot[0] - x);
        return torque;
    }

    public static bool IsDouziKaiten(int index)
    {
        return stageData.kaitenWalls[index].isDouzi;
    }

    public static List<int> GetDouziKaitenWallsIndex()
    {
        List<int> douziKaitenWallsIndex = new List<int>();
        for (int i = 0; i < stageData.kaitenWalls.Count; i++)
        {
            if (stageData.kaitenWalls[i].isDouzi)
            {
                douziKaitenWallsIndex.Add(i);
            }
        }
        return douziKaitenWallsIndex;
    }

    public static bool IsKaitenWall(List<int[]> kaitenWalls, int y, int x)
    {
        for (int num = 0; num < kaitenWalls.Count; num++)
        {
            int[] pivot = GetPivot(num);
            int[] wall = kaitenWalls[num];
            for (int dir = 0; dir < wall.Length; dir++)
            {
                for (int dis = 1; dis <= wall[dir]; dis++)
                {
                    int wx = pivot[0] + def.dx(dir) * dis;
                    int wy = pivot[1] - def.dy(dir) * dis;
                    if (wx == x && wy == y) return true;
                }
            }
        }
        return false;
    }

    public static int GetKaitenWallIndex(List<int[]> kaitenWalls, int y, int x)
    {
        for (int num = 0; num < kaitenWalls.Count; num++)
        {
            int[] pivot = GetPivot(num);
            int[] wall = kaitenWalls[num];
            for (int dir = 0; dir < wall.Length; dir++)
            {
                for (int dis = 1; dis <= wall[dir]; dis++)
                {
                    int wx = pivot[0] + def.dx(dir) * dis;
                    int wy = pivot[1] - def.dy(dir) * dis;
                    if (wx == x && wy == y) return num;
                }
            }
        }
        return -1;
    }

    public static int[] GetKaitenWallPath(int num, Direction dir, int dis, bool isCW)
    {
        int[] pivot = GetPivot(num);
        int startX = pivot[0] + def.dx((int)dir) * dis;
        int startY = pivot[1] - def.dy((int)dir) * dis;

        Direction newDir = def.RotateDirection(dir, isCW);
        
        int endX = pivot[0] + def.dx((int)newDir) * dis;
        int endY = pivot[1] - def.dy((int)newDir) * dis;
        
        // Debug.Log(
        //     "index:" + num + 
        //     " dir:" + dir + 
        //     " dis:" + dis + 
        //     " startX:" + startX + 
        //     " startY:" + startY + 
        //     " endX:" + endX + 
        //     " endY:" + endY
        // );
        return new int[] { startX, startY, endX, endY };
    }

    public static int[] Shift(int[] array, bool isCW)
    {
        int n = array.Length;
        if (n == 0) return array;

        int[] shiftedArray = new int[n]; // 新しい配列を作成

        if (isCW)
        {
            // 右回転→配列を左シフト
            for (int i = 0; i < n; i++)
            {
                shiftedArray[i] = array[(i + 1) % n];
            }
        }
        else
        {
            // 左回転→配列を右シフト
            for (int i = 0; i < n; i++)
            {
                shiftedArray[(i + 1) % n] = array[i];
            }
        }

        return shiftedArray;
    }

    public static Vector3 CellToWorld(int y, int x)
    {
        float cellSize = GetCellSize();

        float posX = x * cellSize - (stageData.width * cellSize) / 2f + cellSize / 2f;
        float posY = -y * cellSize + (stageData.height * cellSize) / 2f - cellSize / 2f;

        return new Vector3(posX, posY, 0);
    }

    public static void ApplyTransform(Transform t, int y, int x, float scale = 1f)
    {
        t.position = CellToWorld(y, x);
        t.localScale = Vector3.one * GetCellSize() * scale;
    }

    public static float GetCellSize()
    {
        Camera cam = Camera.main;

        float width = stageData.width;
        float height = stageData.height;

        float screenHeight = cam.orthographicSize * 2f;
        float screenWidth = screenHeight * cam.aspect;

        float cellWidth = screenWidth / width;
        float cellHeight = screenHeight / height;

        return Mathf.Min(cellWidth, cellHeight) * GameConfig.CellPadding;
    }

    public static Vector3 GridToWorld(float y, float x)
    {
        float cellSize = GetCellSize();

        float posX = x * cellSize;
        float posY = y * cellSize;

        return new Vector3(posX, posY, 0);
    }
}