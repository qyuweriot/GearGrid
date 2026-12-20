// 押した瞬間と長押しのくり返しを決める。時刻は外から渡す。
public sealed class KeyRepeat
{
    private readonly float firstDelay, interval;
    private float next;

    public KeyRepeat(float firstDelay, float interval)
    {
        this.firstDelay = firstDelay;
        this.interval = interval;
    }

    // pressed: このフレームに押した。held: 押している。canRepeat: くり返してよいか。
    public bool Tick(bool pressed, bool held, float now, bool canRepeat)
    {
        if (pressed) { next = now + firstDelay; return true; }
        if (!held || !canRepeat || now < next) return false;
        next = now + interval;
        return true;
    }
}
