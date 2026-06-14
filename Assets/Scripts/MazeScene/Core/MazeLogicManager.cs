using System.Collections.Generic;
using UnityEngine;
using Unity.VisualScripting;

public class MazeLogicManager
{
    public bool CanMove(StateOriginator state, Direction dir)
    {
        int nx = state.px + def.dx(dir);
        int ny = state.py - def.dy(dir);

        // 範囲外
        if (! StageManager.IsInStage(ny, nx)) return false;
        // 壁
        if (StageManager.IsWall(ny, nx) || StageManager.IsPivot(ny, nx))
        {
            // Debug.Log("壁");
            return false;
        }
        // 回転壁
        if (StageManager.IsKaitenWall(state.kaitenWalls, ny, nx))
        {
            int index = StageManager.GetKaitenWallIndex(state.kaitenWalls, ny, nx);
            return CanRotate(state, dir, index);
        }
        else return true;
    }

    private bool CanRotate(StateOriginator state, Direction dir, int index)
    {
        int nx = state.px + def.dx(dir);
        int ny = state.py - def.dy(dir);

        float torque = StageManager.GetTorque(state.py, state.px, dir, index);
        // トルクが0の場合は回転不可
        if (torque == 0) return false;
        // トルクが正の場合は時計回り
        bool isCW = torque > 0;

        List<int> kaitenWallsIndex;
        if (StageManager.IsDouziKaiten(index))
        {
            // 同時回転の場合、すべての同時回転壁の重複判定
            kaitenWallsIndex = StageManager.GetDouziKaitenWallsIndex();
        }
        else
        {
            // 単独回転の場合、自身のみ重複判定
            kaitenWallsIndex = new List<int> { index };
        }

        foreach (int _index in kaitenWallsIndex)
        {
            // 重複判定
            if (IsOverlap(state, _index, isCW))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsOverlap(StateOriginator state, int num, bool isCW)
    {
        int[] wall = state.kaitenWalls[num];

        for (int dir = 0; dir < wall.Length; dir++)
        {
            // 壁がある場合のみ判定
            if (wall[dir] == 0) continue;

            for (int dis = 1; dis <= wall[dir]; dis++)
            {
                // 開始座標と終了座標を計算
                int[] path = StageManager.GetKaitenWallPath(num, (Direction)dir, dis, isCW);
                int startX = path[0];
                int startY = path[1];
                int endX = path[2];
                int endY = path[3];

                // 線分上の全てのマス目をチェック
                for (int k = 1; k <= dis; k++)
                {
                    int checkX = startX + (endX - startX) * k / dis;
                    int checkY = startY + (endY - startY) * k / dis;

                    // 壁がある場合は回転不可能
                    if (StageManager.IsWall(checkY, checkX) || StageManager.IsPivot(checkY, checkX))
                    {
                        // Debug.Log("回転不可");
                        return true;
                    }
                }

            }
        }
        // 壁がない場合は回転可能
        return false;
    }
}