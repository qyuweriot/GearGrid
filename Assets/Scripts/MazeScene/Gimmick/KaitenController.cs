using System.Collections.Generic;
using UnityEngine;

public class KaitenController : MonoBehaviour
{
    [SerializeField] private GameObject kaitenPivotPrefab;
    [SerializeField] private GameObject douziKaitenPivotPrefab;
    [SerializeField] private GameObject kaitenWallPrefab;

    // 扉を8桁の2進数で管理する。
    // 0:空白, 1:壁
    // 0:上, 1:左上, 2:左, 3:左下, 4:下, 5:右下, 6:右, 7:右上
    private List<int[]> kaitenWall = new List<int[]>();

    private List<int[]> pivot = new List<int[]>();

    private List<GameObject> kaitenPivotObjects;
    private List<List<GameObject>> kaitenWallObjects;

    private List<List<int>> kaitenWallsDataList = new List<List<int>>();
    private List<int> douziKaitenWall = new List<int>();
    private readonly List<Transform> pivotVisuals = new List<Transform>();
    private readonly VisualFeedback visuals = new VisualFeedback();
    public Color WallColor => kaitenWallPrefab.GetComponent<SpriteRenderer>().color;

    // 軸だけを膨らませる。腕が子にある親 Transform は動かさない。
    public void Punch(int index)
    {
        ResetWallVisuals(index);
        visuals.Punch(pivotVisuals[index], GameConfig.PivotPunchScale, GameConfig.PivotPunchDuration,
            GameConfig.ScalePunchVibrato, GameConfig.ScalePunchElasticity);
        foreach (var wall in kaitenWallObjects[index])
            foreach (var renderer in wall.GetComponentsInChildren<SpriteRenderer>())
                visuals.Tint(renderer, Color.white, GameConfig.RotateFlashMix, GameConfig.RotateFlashDuration);
    }

    public void PlayIntro(float total, bool includeFloor = false)
    {
        for (int i = 0; i < pivotVisuals.Count; i++)
        {
            int[] point = StageManager.GetPivot(i);
            visuals.Appear(pivotVisuals[i], point[1], point[0], total);
            // 軸の床も描画だけを縮める。腕を持つ親は縮めない。
            foreach (var renderer in kaitenPivotObjects[i].GetComponentsInChildren<SpriteRenderer>())
                if (includeFloor && renderer.sortingOrder == 0 && renderer.transform.parent == kaitenPivotObjects[i].transform)
                    visuals.Appear(renderer.transform, point[1], point[0], total);
            foreach (var wall in kaitenWallObjects[i])
            {
                var arm = wall.GetComponent<KaitenWall>();
                visuals.Appear(wall.transform, arm.GetY(), arm.GetX(), total);
            }
        }
    }

    private void ResetWallVisuals(int index)
    {
        visuals.ResetScale(pivotVisuals[index]);
        foreach (var wall in kaitenWallObjects[index]) visuals.ResetScale(wall.transform);
        foreach (var renderer in pivotVisuals[index].GetComponentsInChildren<SpriteRenderer>()) visuals.ResetColor(renderer);
        foreach (var wall in kaitenWallObjects[index])
            foreach (var renderer in wall.GetComponentsInChildren<SpriteRenderer>()) visuals.ResetColor(renderer);
    }

    public void FlashUndo(StateMemento before, StateOriginator after)
    {
        for (int i = 0; i < after.kaitenWalls.Count; i++)
        {
            bool changed = false;
            for (int dir = 0; dir < after.kaitenWalls[i].Length; dir++)
                if (before.kaitenWalls[i][dir] != after.kaitenWalls[i][dir]) changed = true;
            if (!changed) continue;
            foreach (var renderer in pivotVisuals[i].GetComponentsInChildren<SpriteRenderer>()) visuals.Flash(renderer);
            foreach (var wall in kaitenWallObjects[i])
                foreach (var renderer in wall.GetComponentsInChildren<SpriteRenderer>()) visuals.Flash(renderer);
        }
    }

    public void CancelFeedback()
    {
        visuals.Clear();
    }

    public void Init(StateOriginator state)
    {
        DestroyKaitenWall();

        // 各回転軸、回転壁に対してオブジェクトのリストを作成
        kaitenPivotObjects = new List<GameObject>();
        kaitenWallObjects = new List<List<GameObject>>();

        for (int i = 0; i < StageManager.GetKaitenWallCount(); i++)
        {
            kaitenPivotObjects.Add(null);
            kaitenWallObjects.Add(new List<GameObject>());  // 空のリストを追加

            // 回転軸とそれに伴う回転壁を生成
            GenerateKaitenWall(state, i);
        }
    }

    private void GenerateKaitenWall(StateOriginator state, int num)
    {
        int[] pivot = StageManager.GetPivot(num);
        // 回転軸のオブジェクトを生成する
        
        // 回転軸のオブジェクトを生成し、リストに追加
        kaitenPivotObjects[num] = Instantiate(
            StageManager.IsDouziKaiten(num) ? douziKaitenPivotPrefab : kaitenPivotPrefab,
            transform
        );
        StageManager.ApplyTransform(kaitenPivotObjects[num].transform, pivot[1], pivot[0]);

        // プレハブの軸の描画は専用の子。床や腕を膨らませない。
        var visual = new GameObject("PivotVisual").transform;
        visual.SetParent(kaitenPivotObjects[num].transform, false);
        foreach (var renderer in kaitenPivotObjects[num].GetComponentsInChildren<SpriteRenderer>())
        {
            // 通常軸と同時回転の六角・中央丸だけをまとめ、床（描画順 0）は残す。
            if (renderer.sortingOrder > 0) renderer.transform.SetParent(visual, true);
        }
        pivotVisuals.Add(visual);

        int[] wall = state.kaitenWalls[num];

        // 回転壁のオブジェクトを生成する
        for (int dir = 0; dir < wall.Length; dir++)
        {
            if (wall[dir] == 0)   continue;
            // 壁の長さ分、中心に近い壁から順に回転壁を生成
            for (int dis = 1; dis <= wall[dir]; dis++)
            {
                pivot = StageManager.GetPivot(num);
                // 座標の計算
                int dx = def.dx((Direction)dir) * dis;
                int dy = def.dy((Direction)dir) * dis;
                int x = pivot[0] + dx;
                int y = pivot[1] - dy;

                // 回転壁のオブジェクトを生成
                GameObject obj = Instantiate(kaitenWallPrefab, kaitenPivotObjects[num].transform);
                // 各回転壁に中心位置と方向を与えて初期化
                obj.GetComponent<KaitenWall>().Init(num, x, y, dx, dy, dir, dis);

                // リストに追加(各回転軸に対して、壁の長さ分だけオブジェクトが追加される)
                kaitenWallObjects[num].Add(obj);
            }
        }
    }

    // 回転壁をすべて削除
    public void DestroyKaitenWall()
    {
        CancelFeedback();
        pivotVisuals.Clear();
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            // 自分の子オブジェクトをすべて削除
            transform.GetChild(i).gameObject.SetActive(false);
            Destroy(transform.GetChild(i).gameObject);
        }

        // // 既存の回転壁をすべて削除
        // for (int i = 0; i < kaitenWallObjects.Count; i++)
        // {
        //     foreach (GameObject wall in kaitenWallObjects[i])
        //     {
        //         Destroy(wall);
        //     }
        //     kaitenWallObjects[i].Clear();
        // }

        // // 回転軸オブジェクトを削除
        // for (int i = 0; i < kaitenPivotObjects.Count; i++)
        // {
        //     if (kaitenPivotObjects[i] != null)
        //     {
        //         Destroy(kaitenPivotObjects[i]);
        //         kaitenPivotObjects[i] = null;
        //     }
        // }
    }


    public void Rotate(int num, bool isCW, MoveAnimator moveAnimator, float duration)
    {
        foreach (GameObject wall in kaitenWallObjects[num])
        {
            if (wall != null)
            {
                wall.GetComponent<KaitenWall>().Rotate(isCW, moveAnimator, duration);
            }
        }
    }

    public void ReboundRotate(int num, bool isCW, MoveAnimator moveAnimator)
    {
        ResetWallVisuals(num);
        foreach (GameObject wall in kaitenWallObjects[num])
        {
            if (wall != null)
            {
                wall.GetComponent<KaitenWall>().ReboundRotate(isCW, moveAnimator);
            }
        }
    }

    private void OnDisable() => CancelFeedback();

    public bool IsKaitenWall(int y, int x)
    {
        foreach (List<GameObject> walls in kaitenWallObjects)
        {
            foreach (GameObject wall in walls)
            {
                if (wall != null)
                {
                    if (wall.GetComponent<KaitenWall>().GetX() == x && wall.GetComponent<KaitenWall>().GetY() == y)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    public int GetKaitenWallIndex(int y, int x)
    {
        foreach (List<GameObject> walls in kaitenWallObjects)
        {
            foreach (GameObject wall in walls)
            {
                var obj = wall.GetComponent<KaitenWall>();
                if (obj.GetX() == x && obj.GetY() == y)
                {
                    return obj.GetIndex();
                }
            }
        }
        return -1;
    }
}
