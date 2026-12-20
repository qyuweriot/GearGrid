using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class KaitenWall : MonoBehaviour
{
    [SerializeField] private GameObject supporterObject;

    private int index;
    private int x;
    private int y;
    private Direction dir = 0;
    private int dis = 0;    // 回転軸からの距離

    public void Init(int _index, int _x, int _y, int _dx, int _dy, int _dir, int _dis)
    {
        index = _index;
        x = _x;
        y = _y;
        dir = (Direction)_dir;
        dis = _dis;

        transform.localPosition = new Vector3(_dx, _dy, 0);
        supporterObject.transform.rotation = Quaternion.Euler(0, 0, 45 * (int)dir);
    }

    public int GetIndex() { return index; }
    public int GetX() { return x; }
    public int GetY() { return y; }

    // 回転する
    public void Rotate(bool isCW, MoveAnimator moveAnimator, float duration)
    {
        int newDir;

        if (isCW)
        {
            // 右回転
            newDir = ((int)dir + 7) % 8;
        }
        else
        {
            // 左回転
            newDir = ((int)dir + 1) % 8;
        }

        int moveX = (def.dx(newDir) - def.dx(dir)) * dis;
        int moveY = (def.dy(newDir) - def.dy(dir)) * dis;

        // 回転壁の移動
        Vector3 targetPosition = new Vector3(def.dx(newDir) * dis, def.dy(newDir) * dis, 0);
        moveAnimator.Join(transform.DOLocalMove(targetPosition, duration).SetEase(Ease.OutBack));
        x += moveX;
        y -= moveY;
        // 支柱の回転
        // supporterObject.transform.rotation = Quaternion.Euler(0, 0, 45 * newDir);
        moveAnimator.Join(supporterObject.transform.DORotate(new Vector3(0, 0, 45 * newDir), duration).SetEase(Ease.OutBack));

        // 状態を更新
        dir = (Direction)newDir;
    }

    public void ReboundRotate(bool isCW, MoveAnimator moveAnimator)
    {
        int newDir;

        if (isCW)
        {
            // 右回転
            newDir = ((int)dir + 7) % 8;
        }
        else
        {
            // 左回転
            newDir = ((int)dir + 1) % 8;
        }

        int moveX = (def.dx(newDir) - def.dx(dir)) * dis;
        int moveY = (def.dy(newDir) - def.dy(dir)) * dis;

        // 回転壁の移動
        Vector3 targetPosition = StageManager.GridToWorld(moveY * GameConfig.WallReboundMoveOffset, moveX * GameConfig.WallReboundMoveOffset);
        // Debug.Log("回転壁" + index + "：" + targetPosition);
        moveAnimator.Join(transform.DOPunchPosition(targetPosition, GameConfig.MoveDuration).SetRelative().SetEase(Ease.InOutQuad));
        // 支柱の回転
        Vector3 targetRotation = isCW ? new Vector3(0, 0, -45 * GameConfig.WallReboundRotationOffset) : new Vector3(0, 0, 45 * GameConfig.WallReboundRotationOffset);
        // Debug.Log("回転壁" + index + "：" + targetRotation);
        moveAnimator.Join(supporterObject.transform.DOPunchRotation(targetRotation, GameConfig.MoveDuration).SetRelative().SetEase(Ease.InOutQuad));
    }
}
