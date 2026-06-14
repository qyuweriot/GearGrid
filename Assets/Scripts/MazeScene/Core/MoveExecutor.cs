using System.Collections.Generic;

public class MoveExecutor
{
    // state を更新し、アニメーションに必要な情報を MoveResult として返す
    public MoveResult Execute(StateOriginator state, Direction dir)
    {
        int dx = def.dx(dir);
        int dy = def.dy(dir);
        int nx = state.px + dx;
        int ny = state.py - dy;

        var rotations = new List<(int index, bool isCW)>();

        if (StageManager.IsKaitenWall(state.kaitenWalls, ny, nx))
        {
            int index = StageManager.GetKaitenWallIndex(state.kaitenWalls, ny, nx);
            List<int> kaitenWallsIndex = StageManager.IsDouziKaiten(index)
                ? StageManager.GetDouziKaitenWallsIndex()
                : new List<int> { index };

            float torque = StageManager.GetTorque(state.py, state.px, dir, index);
            bool isCW = torque > 0;

            foreach (int _index in kaitenWallsIndex)
            {
                state.UpdateKaitenWall(_index, StageManager.Shift(state.kaitenWalls[_index], isCW));
                rotations.Add((_index, isCW));
            }
        }

        state.MovePlayer(dx, dy);

        return new MoveResult(dx, dy, rotations);
    }

    // state は変更しない。リバウンドアニメーションに必要な情報だけを返す
    public MoveResult ComputeRebound(StateOriginator state, Direction dir)
    {
        int dx = def.dx(dir);
        int dy = def.dy(dir);
        int nx = state.px + dx;
        int ny = state.py - dy;

        var rotations = new List<(int index, bool isCW)>();

        if (StageManager.IsKaitenWall(state.kaitenWalls, ny, nx))
        {
            int index = StageManager.GetKaitenWallIndex(state.kaitenWalls, ny, nx);
            List<int> kaitenWallsIndex = StageManager.IsDouziKaiten(index)
                ? StageManager.GetDouziKaitenWallsIndex()
                : new List<int> { index };

            float torque = StageManager.GetTorque(state.py, state.px, dir, index);
            bool isCW = torque > 0;

            if (torque != 0)
            {
                foreach (int _index in kaitenWallsIndex)
                {
                    rotations.Add((_index, isCW));
                }
            }
        }

        return new MoveResult(dx, dy, rotations);
    }
}
