using UnityEngine;
using DG.Tweening;
using Cysharp.Threading.Tasks;

public class MoveController : MonoBehaviour
{
    [SerializeField] private KaitenController kaitenController;
    [SerializeField] private PlayerController playerController;

    public MoveAnimator moveAnimator;

    private void Awake()
    {
        moveAnimator = new MoveAnimator();
    }

    public bool IsAnimating()
    {
        return moveAnimator.IsAnimating();
    }

    public async UniTask Animate(MoveResult result)
    {
        foreach ((int index, bool isCW) in result.rotations)
        {
            kaitenController.Rotate(index, isCW, moveAnimator);
        }
        playerController.Move(result.dx, result.dy, moveAnimator);
        await moveAnimator.Play();
    }

    public async UniTask AnimateRebound(MoveResult result)
    {
        foreach ((int index, bool isCW) in result.rotations)
        {
            kaitenController.ReboundRotate(index, isCW, moveAnimator);
        }
        playerController.ReboundMove(result.dx, result.dy, moveAnimator);
        await moveAnimator.Play();
    }
}

public class MoveAnimator
{
    Sequence sequence;
    private bool isAnimating = false;

    public bool IsAnimating()
    {
        return isAnimating;
    }

    public void Join(Tween tween)
    {
        if (sequence == null || !sequence.IsActive())
        {
            sequence = DOTween.Sequence();
        }
        sequence.Join(tween);
    }

    public async UniTask Play()
    {
        if (isAnimating) return;
        isAnimating = true;

        sequence.Play();
        await sequence.AsyncWaitForCompletion();

        isAnimating = false;
    }
}
