using System.Collections.Generic;

public class MoveResult
{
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
