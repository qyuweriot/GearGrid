using UnityEngine;
using DG.Tweening;
using Cysharp.Threading.Tasks;

public class MoveController : MonoBehaviour
{
    [SerializeField] private KaitenController kaitenController;
    [SerializeField] private PlayerController playerController;
    public MoveAnimator moveAnimator;
    private Transform shakenCamera;
    private Vector3 cameraOrigin;
    private Tween cameraPunch;

    private void Awake() => moveAnimator = new MoveAnimator(gameObject);
    public bool IsAnimating() => moveAnimator.IsAnimating();

    // firstStep: 入力した 1 手の最初の 1 マスか。止めと長めの回転は、押した瞬間だけにする
    // （氷で滑りながら回すときに毎回止めると、長い滑りがもっさりするため）
    public async UniTask Animate(MoveResult result, bool firstStep)
    {
        bool rotating = result.rotations.Count > 0;
        bool heavy = rotating && firstStep;
        float duration = heavy ? GameConfig.RotateDuration : GameConfig.MoveDuration;
        moveAnimator.Begin(heavy ? GameConfig.RotateHitStop : 0);
        foreach ((int index, bool isCW) in result.rotations)
        {
            kaitenController.Punch(index);
            kaitenController.Rotate(index, isCW, moveAnimator, duration);
        }
        playerController.Move(result, moveAnimator, duration);
        await moveAnimator.Play();
    }

    public async UniTask AnimateRebound(MoveResult result)
    {
        moveAnimator.Begin(0);
        foreach ((int index, bool isCW) in result.rotations)
            kaitenController.ReboundRotate(index, isCW, moveAnimator);
        playerController.ReboundMove(result.dx, result.dy, moveAnimator);
        ResetCamera();
        Camera cam = Camera.main;
        if (cam != null)
        {
            shakenCamera = cam.transform;
            cameraOrigin = shakenCamera.position;
            cameraPunch = shakenCamera.DOPunchPosition(
                StageManager.GridToWorld(result.dy, result.dx) * GameConfig.CameraPunchDistance,
                GameConfig.CameraPunchDuration, GameConfig.CameraPunchVibrato, GameConfig.CameraPunchElasticity)
                .SetLink(gameObject).OnComplete(ResetCamera);
        }
        await moveAnimator.Play();
    }

    private void ResetCamera()
    {
        cameraPunch?.Kill();
        cameraPunch = null;
        if (shakenCamera != null) shakenCamera.position = cameraOrigin;
        shakenCamera = null;
    }

    public void Cancel()
    {
        moveAnimator?.Cancel();
        ResetCamera();
    }
    private void OnDisable() => Cancel();
}

public class MoveAnimator
{
    private Sequence sequence;
    private readonly GameObject owner;
    private float startTime;
    public MoveAnimator(GameObject owner) { this.owner = owner; }
    public bool IsAnimating() => sequence != null && sequence.IsActive();

    public void Begin(float delay)
    {
        Cancel();
        startTime = delay;
        sequence = DOTween.Sequence().SetLink(owner).Pause();
    }

    // 全部の移動を同じ時刻に挿入する（Join の直前の挿入位置には依存しない）。
    public void Join(Tween tween) => sequence.Insert(startTime, tween);
    public async UniTask Play()
    {
        Sequence playing = sequence;
        if (playing == null) return;
        playing.Play();
        await playing.AsyncWaitForCompletion();
        if (sequence == playing) sequence = null;
    }
    public void Cancel()
    {
        sequence?.Kill();
        sequence = null;
    }
}
