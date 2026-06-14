using UnityEngine;
using System.Collections.Generic;
using System;

[CreateAssetMenu(menuName = "Stage/StageData")]
public class StageData : ScriptableObject
{
    public int width = 10;
    public int height = 10;

    public string[] walls;

    public List<KaitenWallData> kaitenWalls;

    public void Init()
    {
        string[] oldWalls = walls;

        int oldHeight = oldWalls != null ? oldWalls.Length : 0;
        int oldWidth = (oldHeight > 0) ? oldWalls[0].Length : 0;

        walls = new string[height];

        for (int y = 0; y < height; y++)
        {
            char[] row = new char[width];

            for (int x = 0; x < width; x++)
            {
                bool isBorder =
                    x == 0 ||
                    y == 0 ||
                    x == width - 1 ||
                    y == height - 1;

                if (isBorder)
                {
                    row[x] = '#';
                }
                else
                {
                    // 旧データが存在する範囲ならコピー
                    if (y < oldHeight && x < oldWidth)
                    {
                        row[x] = oldWalls[y][x];
                    }
                    else
                    {
                        row[x] = '.';
                    }
                }
            }

            walls[y] = new string(row);
        }
    }
}

[Serializable]
public class KaitenWallData
{
    public int num;
    public bool isDouzi;
    public int[] kaitenwall = new int[4];
}