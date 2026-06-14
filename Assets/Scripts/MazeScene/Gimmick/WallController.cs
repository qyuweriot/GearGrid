using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WallController : MonoBehaviour
{
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private GameObject icePrefab;
    [SerializeField] private GameObject airPrefab;

    // private List<List<int>> stageDataList = new List<List<int>>();

    // ステージを生成する
    public void GenerateWall()
    {
        int[] size = StageManager.GetStageSize();
        // 壁のオブジェクトを生成する
        for (int y = 0; y < size[0]; y++)
        {
            for (int x = 0; x < size[1]; x++)
            {
                if (StageManager.IsWall(y, x))
                {
                    GameObject wall = Instantiate(wallPrefab, transform);
                    StageManager.ApplyTransform(wall.transform, y, x, GameConfig.TileScale);
                }
                if (StageManager.IsIce(y, x))
                {
                    GameObject ice = Instantiate(icePrefab, transform);
                    StageManager.ApplyTransform(ice.transform, y, x, GameConfig.TileScale);
                }
                if (StageManager.IsAir(y, x))
                {
                    GameObject air = Instantiate(airPrefab, transform);
                    StageManager.ApplyTransform(air.transform, y, x, GameConfig.TileScale);
                }
            }
        }
    }

    public void DestroyWall()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }
}
