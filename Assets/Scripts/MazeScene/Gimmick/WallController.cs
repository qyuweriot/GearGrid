using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class WallController : MonoBehaviour
{
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private GameObject icePrefab;
    [SerializeField] private GameObject airPrefab;

    private readonly List<Tween> goalTweens = new List<Tween>();

    private readonly VisualFeedback intro = new VisualFeedback();

    // プレハブの正方形（256 px・256 px/単位）と同じ大きさで、角だけを丸めた絵
    private const int IceSpriteSize = 256;
    private static Sprite iceSprite;
    private static Sprite IceSprite
    {
        get
        {
            if (iceSprite != null) return iceSprite;
            var texture = new Texture2D(IceSpriteSize, IceSpriteSize, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            float half = IceSpriteSize / 2f, radius = IceSpriteSize * GameConfig.IceCornerRadius;
            var pixels = new Color32[IceSpriteSize * IceSpriteSize];
            for (int y = 0; y < IceSpriteSize; y++)
                for (int x = 0; x < IceSpriteSize; x++)
                {
                    // 角丸の四角までの距離。縁は 1 px ほどぼかす
                    float qx = Mathf.Abs(x + 0.5f - half) - half + radius, qy = Mathf.Abs(y + 0.5f - half) - half + radius;
                    float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                    pixels[y * IceSpriteSize + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(0.5f - d) * 255));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            iceSprite = Sprite.Create(texture, new Rect(0, 0, IceSpriteSize, IceSpriteSize), Vector2.one * 0.5f, IceSpriteSize);
            return iceSprite;
        }
    }

    // private List<List<int>> stageDataList = new List<List<int>>();

    // ステージを生成する
    public void GenerateWall()
    {
        DestroyWall();
        var player = FindFirstObjectByType<PlayerController>();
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
                    // 氷だけ角を少し丸める（色はプレハブのまま）
                    ice.GetComponent<SpriteRenderer>().sprite = IceSprite;
                }
                if (StageManager.IsAir(y, x))
                {
                    GameObject air = Instantiate(airPrefab, transform);
                    StageManager.ApplyTransform(air.transform, y, x, GameConfig.TileScale);
                    if (StageManager.IsGoal(y, x) && player != null)
                    {
                        var renderer = air.GetComponent<SpriteRenderer>();
                        Color floor = renderer.color;
                        renderer.color = Color.Lerp(floor, player.Color, GameConfig.GoalFloorMixMin);
                        goalTweens.Add(renderer.DOColor(Color.Lerp(floor, player.Color, GameConfig.GoalFloorMixMax),
                            GameConfig.GoalFloorPeriod / 2).SetEase(Ease.InOutSine)
                            .SetLoops(-1, LoopType.Yoyo).SetLink(air));
                    }
                }
            }
        }
    }

    public void PlayIntro()
    {
        int[] size = StageManager.GetStageSize();
        float cell = StageManager.GetCellSize();
        foreach (Transform tile in transform)
        {
            if (!tile.gameObject.activeSelf) continue;
            int x = Mathf.RoundToInt(tile.position.x / cell + (size[1] - 1) / 2f);
            int y = Mathf.RoundToInt(-tile.position.y / cell + (size[0] - 1) / 2f);
            intro.Appear(tile, y, x, GameConfig.StageIntroDuration);
        }
    }

    public void CancelIntro() => intro.Clear();

    private void OnDisable()
    {
        CancelIntro();
        foreach (var tween in goalTweens) tween.Kill();
        goalTweens.Clear();
    }

    public void DestroyWall()
    {
        OnDisable();
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            transform.GetChild(i).gameObject.SetActive(false);
            Destroy(transform.GetChild(i).gameObject);
        }
    }
}
