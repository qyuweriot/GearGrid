using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum Direction
{
    U = 0,
    UL = 1,
    L = 2,
    DL = 3,
    D = 4,
    DR = 5,
    R = 6,
    UR = 7,
    None
}

public static class def
{
    // 8方向の移動ベクトル
    // 0:上, 1:左上, 2:左, 3:左下, 4:下, 5:右下, 6:右, 7:右上
    private static int[] _dx = { 0, -1, -1, -1, 0, 1, 1, 1 };
    private static int[] _dy = { 1, 1, 0, -1, -1, -1, 0, 1 };

    public static int dx(Direction dir)
    {
        return _dx[(int)dir];
    }
    public static int dx(int dir)
    {
        return _dx[dir];
    }

    public static int dy(Direction dir)
    {
        return _dy[(int)dir];
    }
    public static int dy(int dir)
    {
        return _dy[dir];
    }

    public static Direction RotateDirection(Direction dir, bool isCW)
    {
        if (isCW)
        {
            return (Direction)(((int)dir + 7) % 8);
        }
        else
        {
            return (Direction)(((int)dir + 1) % 8);
        }
    }
}