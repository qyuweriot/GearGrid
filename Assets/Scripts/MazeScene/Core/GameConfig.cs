public static class GameConfig
{
    // アニメーション時間（秒）
    public const float MoveDuration    = 0.05f;
    public const float ReboundDuration = 0.1f;

    // リバウンド時のオフセット係数
    public const float PlayerReboundOffset       = 0.2f;
    public const float WallReboundMoveOffset     = 0.05f;
    public const float WallReboundRotationOffset = 0.2f;

    // 視覚スケール
    public const float PlayerScale = 0.8f;
    public const float TileScale   = 0.9f;
    public const float CellPadding = 0.9f;
}
