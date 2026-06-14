using UnityEngine;
using DG.Tweening;

public class PlayerController : MonoBehaviour
{
    public void Init(StateOriginator state)
    {
        StageManager.ApplyTransform(transform, state.py, state.px, GameConfig.PlayerScale);
    }


    // 移動する
    public void Move(int x, int y, MoveAnimator moveAnimator)
    {
        Vector3 targetPosition = StageManager.GridToWorld(y, x);
        // プレイヤー移動のアニメーションを実装する場合、以下に追加
        // transform.Translate(targetPosition);
        moveAnimator.Join(transform.DOMove(targetPosition, GameConfig.MoveDuration).SetRelative().SetEase(Ease.InOutQuad));
    }

    public void ReboundMove(int x, int y, MoveAnimator moveAnimator)
    {
        Vector3 targetPosition = StageManager.GridToWorld(y * GameConfig.PlayerReboundOffset, x * GameConfig.PlayerReboundOffset);
        // Debug.Log("プレイヤー：" + targetPosition);
        moveAnimator.Join(transform.DOPunchPosition(targetPosition, GameConfig.ReboundDuration).SetRelative().SetEase(Ease.InOutQuad));
    }
}
