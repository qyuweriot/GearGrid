using UnityEngine;

public static class GameConfig
{
    // 【面の始まりの長さ・各マスの長さ】秒
    public const float StageIntroDuration = 0.3f;
    public const float StageIntroItemDuration = 0.12f;
    // 【やり直しの長さ・戻るの光】秒
    public const float RestartIntroDuration = 0.15f;
    public const float UndoFlashDuration = 0.12f;
    // 【戻るの光の白の混ぜ具合】0〜1。長押しで続けて戻る間は光らせない
    public const float UndoFlashMix = 0.3f;
    // 【選択の大きさ・選択の長さ】倍率・秒
    public const float SelectionScale = 1.08f;
    public const float SelectionDuration = 0.08f;
    // 【決定のへこみ・弾む長さ・シーンを読むまでの長さ】倍率・秒
    public const float DecidePunchScale = 0.12f;
    public const float DecidePunchDuration = 0.1f;
    public const float DecideSceneDelay = 0.08f;
    // 【章の滑りの長さ・距離】秒・UI のローカル座標
    public const float ChapterSlideDuration = 0.15f;
    public const float ChapterSlideDistance = 60f;

    // 【章のクリア数の文字】大きさ・完了の色
    public const int ChapterCountFontSize = 40;
    public static readonly Color ChapterCompleteColor = new Color(1f, 0.784f, 0f);
    // 【章完了のボタン】間隔（秒）・弾む倍率・長さ（秒）
    public const float ChapterCompleteButtonInterval = 0.04f;
    public const float ChapterCompleteButtonPunch = 0.15f;
    public const float ChapterCompleteButtonPunchDuration = 0.2f;
    // 【章完了の演出が 1 コマで進む上限】秒。読み込み直後の長いコマで、0.04 秒おきの音と弾みが 1 度にまとまらないように
    public const float ChapterCompleteMaxStep = 1f / 30;
    // 【章完了の演出の始まりの待ち】秒。読み込み直後の重いコマはこの待ちで過ごし、連打をふつうのコマから等間隔で始める
    public const float ChapterCompleteStartDelay = 0.15f;
    // 【章完了の名前の弾み】倍率
    public const float ChapterCompleteTitlePunch = 0.12f;
    // 【章完了の帯】遅れ（秒）・左右の余白と高さ（UI 単位）・色・文字の大きさ
    public const float ChapterCompleteBandDelay = 0.15f;
    public const float ChapterCompleteBandMargin = 20f;
    public const float ChapterCompleteBandHeight = 150f;
    public static readonly Color ChapterCompleteBandColor = new Color(0.88f, 0.88f, 0.88f, 0.95f);
    public const int ChapterCompleteFontSize = 64;
    // 【章完了の粒】大きさ・最短距離・最長距離（UI 単位）
    public const float ChapterCompleteParticleSize = 14f;
    public const float ChapterCompleteParticleMinDistance = 90f;
    public const float ChapterCompleteParticleMaxDistance = 160f;
    // 【章完了の帯を閉じる長さ】秒
    public const float ChapterCompleteCloseDuration = 0.1f;
    // 【メニューの面番号】文字の大きさ
    public const int HudStageLabelFontSize = 28;
    // 【スワイプの図】丸・矢印の大きさ・矢印の距離（UI 単位）
    public const float GuideSwipeDotSize = 44f;
    public const float GuideSwipeArrowSize = 34f;
    public const float GuideSwipeArrowDistance = 84f;
    // 【スワイプの動き】距離（UI 単位）・長さと待ち（秒）・薄くなる濃さ
    public const float GuideSwipeTravel = 60f;
    public const float GuideSwipeStepDuration = 0.5f;
    public const float GuideSwipePause = 0.15f;
    public const float GuideSwipeDotFadeAlpha = 0.15f;

    // ヒントの探索と表示
    public const double HintFrameBudgetMs = 6;
    public const int HintMaxStates = 1000000;
    public const float HintArrowScale = 0.45f;
    public const float HintArrowDistance = 0.6f;
    public const float HintArrowAlpha = 0.85f;
    public const float HintArrowFadeAlpha = 0.35f;
    public const float HintArrowPulseDistance = 0.08f;
    public const float HintArrowPulseDuration = 0.5f;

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

    // 【移動の長押し】最初の待ち・くり返しの間隔（秒）
    public const float MoveRepeatDelay = 0.3f;
    public const float MoveRepeatInterval = 0.18f;
    // 【戻るの長押し】最初の待ち・くり返しの間隔（秒）
    public const float UndoRepeatDelay = 0.35f;
    public const float UndoRepeatInterval = 0.18f;

    // 【先行入力の数】動いている間に押した向きを、押した順にいくつまで覚えるか
    public const int InputBufferSize = 2;

    // 【回転の手応え】軸の膨らみ・長さ、回転前の止め、回転の長さ、白への混合率
    public const float PivotPunchScale = 0.25f;
    public const float PivotPunchDuration = 0.12f;
    public const float RotateHitStop = 0.03f;
    public const float RotateDuration = 0.09f;
    public const float RotateFlashDuration = 0.12f;
    public const float RotateFlashMix = 0.7f;
    // 【膨らみの振動・弾性】軸とプレイヤー共通
    public const int ScalePunchVibrato = 4;
    public const float ScalePunchElasticity = 0.5f;
    // 【移動の伸び・直交倍率・止まるつぶれ・戻る長さ】
    public const float PlayerStretch = 0.15f;
    public const float PlayerStretchCross = 0.87f;
    public const float PlayerSquash = 0.12f;
    public const float PlayerSquashDuration = 0.08f;
    // 【氷の残像の濃さ・消える長さ】
    public const float TrailAlpha = 0.35f;
    public const float TrailDuration = 0.15f;
    // 【ぶつかる揺れの幅・長さ・振動・弾性】幅はマス比
    public const float CameraPunchDistance = 0.04f;
    public const float CameraPunchDuration = 0.1f;
    public const int CameraPunchVibrato = 8;
    public const float CameraPunchElasticity = 0.5f;
    // 【氷の角の丸み】マスの一辺に対する半径の比。0 で今までの正方形
    public const float IceCornerRadius = 0.1f;
    // 【ゴール床の色の混合率の下限・上限・往復の長さ】下限を 0 にすると、白黒で見たとき明滅の下端で床と同じになる
    public const float GoalFloorMixMin = 0.2f;
    public const float GoalFloorMixMax = 0.4f;
    public const float GoalFloorPeriod = 1.6f;
    // 【クリアの膨らみ・長さ】
    public const float GoalPunchScale = 0.35f;
    public const float GoalPunchDuration = 0.25f;
    // 【クリアの粒の数・大きさ・最短距離・最長距離・長さ・回転角】大きさと距離はマス比
    public const int GoalParticleCount = 10;
    public const float GoalParticleSize = 0.2f;
    public const float GoalParticleMinDistance = 0.8f;
    public const float GoalParticleMaxDistance = 1.4f;
    public const float GoalParticleDuration = 0.35f;
    public const float GoalParticleRotation = 180f;
    // 【クリア帯の遅れ・初期倍率・長さ】
    public const float ClearPanelDelay = 0.25f;
    public const float ClearPanelScale = 0.85f;
    public const float ClearPanelDuration = 0.2f;
    // 【HUD】ボタンの大きさ・画面端の余白・間隔・アイコン比
    public const float HudButtonSize = 64f;
    public const float HudMargin = 16f;
    public const float HudButtonGap = 12f;
    public const float HudIconRatio = 0.6f;
    // 【メニュー】開く長さ・出始めの倍率（右上を基準に縮める）・ヒントの「?」の文字の大きさ
    public const float MenuOpenDuration = 0.12f;
    public const float MenuOpenScale = 0.9f;
    public const int HintLabelFontSize = 36;
    // 【操作説明】キーの大きさ・Esc 幅・間隔・アイコンの大きさ
    public const float GuideKeySize = 48f;
    public const float GuideEscWidth = 72f;
    public const float GuideKeyGap = 6f;
    public const float GuideIconSize = 36f;
    // 【キーの枠の細さ】大きいほど枠線が細く、角の丸みが小さくなる（2 で線の太さ 6・丸み 8）
    public const float GuideKeyFrameScale = 2f;
    // 【操作説明の文字】通常・Esc の大きさ
    public const int GuideFontSize = 26;
    public const int GuideEscFontSize = 20;
    // 【操作説明の表示】濃さ・フェードの長さ・縮小の下限
    public const float GuideAlpha = 0.7f;
    public const float GuideFadeDuration = 0.3f;
    public const float GuideMinScale = 0.5f;
    // 【解なし】灰色・混ぜ具合・縮小率・変化の長さ
    public static readonly Color StuckGray = new Color(0.62f, 0.62f, 0.62f);
    public const float StuckGrayMix = 0.6f;
    public const float StuckScale = 0.8f;
    public const float StuckDuration = 0.25f;
}
