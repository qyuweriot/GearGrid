using System.Collections.Generic;

public class MoveResult
{
    // 移動前の氷と移動後の座標を、見た目の再生にも渡す。
    public bool fromIce;
    public int toX, toY;
    public int dx;
    public int dy;
    public List<(int index, bool isCW)> rotations;

    public MoveResult(int dx, int dy, List<(int index, bool isCW)> rotations)
    {
        this.dx = dx;
        this.dy = dy;
        this.rotations = rotations;
    }
}

public class MoveSimulation
{
    public List<MoveResult> Steps { get; } = new List<MoveResult>();
    public MoveResult Rebound { get; set; }
    public bool Moved => Steps.Count > 0;
}
