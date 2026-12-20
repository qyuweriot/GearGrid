using System;
using System.Collections.Generic;
using UnityEngine;

public static class UiIcons
{
    private const int Size = 128;
    private const float HalfStroke = 6f;
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite Dot => Get("Dot", p => (p - new Vector2(64, 64)).magnitude - 40);
    public static Sprite Arrow => Get("Arrow", p => Triangle(p, new Vector2(64, 108), new Vector2(24, 36), new Vector2(104, 36)));
    public static Sprite Menu => Get("Menu", p => Mathf.Min(Line(p, 24, 34, 104, 34),
        Mathf.Min(Line(p, 24, 64, 104, 64), Line(p, 24, 94, 104, 94))));
    public static Sprite Close => Get("Close", p => Mathf.Min(Line(p, 30, 30, 98, 98), Line(p, 30, 98, 98, 30)));
    public static Sprite Undo => Get("Undo", p => Mathf.Min(Triangle(p, new Vector2(16, 82), new Vector2(46, 106), new Vector2(46, 58)),
        Mathf.Min(Line(p, 38, 82, 72, 82), Arc(p, new Vector2(72, 52), 30, -90, 90))));
    public static Sprite Restart => Get("Restart", p => Mathf.Min(Arc(p, new Vector2(64, 64), 38, 60, 360),
        Triangle(p, new Vector2(102, 48), new Vector2(84, 76), new Vector2(116, 76))));
    public static Sprite StageSelect => Get("StageSelect", p => Mathf.Min(
        Mathf.Min(Box(p, new Vector2(38, 38), new Vector2(18, 18), 6), Box(p, new Vector2(90, 38), new Vector2(18, 18), 6)),
        Mathf.Min(Box(p, new Vector2(38, 90), new Vector2(18, 18), 6), Box(p, new Vector2(90, 90), new Vector2(18, 18), 6))));
    public static Sprite Speaker => Get("Speaker", p => Mathf.Min(SpeakerBody(p),
        Mathf.Min(Arc(p, new Vector2(51, 64), 33, -45, 45), Arc(p, new Vector2(51, 64), 56, -45, 45))));
    public static Sprite SpeakerMuted => Get("SpeakerMuted", p => Mathf.Min(SpeakerBody(p),
        Mathf.Min(Line(p, 82, 49, 108, 79), Line(p, 82, 79, 108, 49))));
    // 9 スライスの縁の幅（テクスチャの px）。表示側は Image.pixelsPerUnitMultiplier で縮める
    public const float KeyFrameBorder = 28f;
    public static Sprite KeyFill => Get("KeyFill", p => Box(p, new Vector2(64, 64), new Vector2(55, 55), 16),
        Vector4.one * KeyFrameBorder);
    public static Sprite KeyFrame => Get("KeyFrame", p => Mathf.Abs(Box(p, new Vector2(64, 64), new Vector2(55, 55), 16)) - HalfStroke,
        Vector4.one * KeyFrameBorder);

    private static float SpeakerBody(Vector2 p) => Mathf.Min(Box(p, new Vector2(29, 64), new Vector2(13, 17), 3),
        Mathf.Min(Triangle(p, new Vector2(30, 47), new Vector2(62, 28), new Vector2(62, 100)),
            Triangle(p, new Vector2(30, 47), new Vector2(62, 100), new Vector2(30, 81))));

    private static Sprite Get(string name, Func<Vector2, float> distance, Vector4 border = default)
    {
        if (cache.TryGetValue(name, out Sprite sprite) && sprite != null) return sprite;
        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        texture.name = name;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        var pixels = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                pixels[y * Size + x] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - distance(new Vector2(x + 0.5f, y + 0.5f)) / 1.5f));
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect, border);
        sprite.name = name;
        cache[name] = sprite;
        return sprite;
    }

    private static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 v = b - a;
        return (p - a - v * Mathf.Clamp01(Vector2.Dot(p - a, v) / v.sqrMagnitude)).magnitude;
    }
    private static float Line(Vector2 p, float ax, float ay, float bx, float by) =>
        Segment(p, new Vector2(ax, ay), new Vector2(bx, by)) - HalfStroke;
    private static float Box(Vector2 p, Vector2 center, Vector2 half, float radius)
    {
        Vector2 q = p - center;
        q = new Vector2(Mathf.Abs(q.x), Mathf.Abs(q.y)) - half + Vector2.one * radius;
        return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - radius;
    }
    private static float Arc(Vector2 p, Vector2 center, float radius, float start, float end)
    {
        Vector2 q = p - center;
        float angle = Mathf.Repeat(Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg - start, 360) + start;
        if (angle <= end) return Mathf.Abs(q.magnitude - radius) - HalfStroke;
        Vector2 a = center + new Vector2(Mathf.Cos(start * Mathf.Deg2Rad), Mathf.Sin(start * Mathf.Deg2Rad)) * radius;
        Vector2 b = center + new Vector2(Mathf.Cos(end * Mathf.Deg2Rad), Mathf.Sin(end * Mathf.Deg2Rad)) * radius;
        return Mathf.Min(Vector2.Distance(p, a), Vector2.Distance(p, b)) - HalfStroke;
    }
    private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    private static float Triangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d = Mathf.Min(Segment(p, a, b), Mathf.Min(Segment(p, b, c), Segment(p, c, a)));
        float x = Cross(b - a, p - a), y = Cross(c - b, p - b), z = Cross(a - c, p - c);
        return (x >= 0 && y >= 0 && z >= 0) || (x <= 0 && y <= 0 && z <= 0) ? -d : d;
    }
}
