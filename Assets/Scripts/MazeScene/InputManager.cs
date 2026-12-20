using UnityEngine;

public class InputManager : MonoBehaviour
{
    private readonly KeyRepeat moveRepeat = new KeyRepeat(GameConfig.MoveRepeatDelay, GameConfig.MoveRepeatInterval);
    private readonly KeyRepeat undoRepeat = new KeyRepeat(GameConfig.UndoRepeatDelay, GameConfig.UndoRepeatInterval);
    private Direction lastPressed = Direction.None;
    private static readonly (Direction direction, KeyCode key, KeyCode arrow)[] moveKeys =
    {
        (Direction.U, KeyCode.W, KeyCode.UpArrow),
        (Direction.L, KeyCode.A, KeyCode.LeftArrow),
        (Direction.D, KeyCode.S, KeyCode.DownArrow),
        (Direction.R, KeyCode.D, KeyCode.RightArrow)
    };

    private void Update()
    {
        MazeController maze = MazeController.mazeController;
        if (maze == null) return;

        if (Input.GetKeyDown(KeyCode.M)) SoundManager.Instance.ToggleMute();
        if (Input.GetKeyDown(KeyCode.Tab)) maze.Menu.Toggle();
        // 盤面を切り替える操作・巻き戻す操作を移動より先に処理する。
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            maze.Exit();
            return;
        }
        if (maze.CanGoNext && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
        {
            maze.NextStage();
            return;
        }
        if (Input.GetKeyDown(KeyCode.R))
        {
            maze.Restart();
            return;
        }
        bool undoPressed = Input.GetKeyDown(KeyCode.Z);
        if (undoRepeat.Tick(undoPressed, Input.GetKey(KeyCode.Z), Time.time, true))
        {
            // 光らせるのは押した瞬間だけ。長押しのくり返しでは光らせない
            maze.Undo(undoPressed);
            return;
        }
        if (Input.GetKeyDown(KeyCode.H))
        {
            maze.Hint.ToggleHint();
            return;
        }

        Direction dir = Direction.None;
#if UNITY_EDITOR || UNITY_STANDALONE || UNITY_WEBGL
        dir = ReadKeyboardMove(maze.Gameplay.IsMoving);
#endif
#if UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL
        if (dir == Direction.None) dir = GetSwipeDirection();
#endif
        if (dir != Direction.None) maze.Move(dir);
    }

    private Direction ReadKeyboardMove(bool moving)
    {
        Direction pressed = Direction.None;
        Direction held = Direction.None;
        foreach (var entry in moveKeys)
        {
            if (Input.GetKeyDown(entry.key) || Input.GetKeyDown(entry.arrow))
            {
                pressed = entry.direction;
                lastPressed = pressed;
                break;
            }
        }
        foreach (var entry in moveKeys)
        {
            if (!Input.GetKey(entry.key) && !Input.GetKey(entry.arrow)) continue;
            if (held == Direction.None) held = entry.direction;
            if (entry.direction == lastPressed)
            {
                held = lastPressed;
                break;
            }
        }
        // 押した瞬間だけ先行入力に渡し、長押しは停止中だけくり返す。
        bool fire = moveRepeat.Tick(pressed != Direction.None, held != Direction.None, Time.time, canRepeat: !moving);
        return fire ? (pressed != Direction.None ? pressed : held) : Direction.None;
    }

    private bool swipeValid;

    private Vector2 startTouchPosition; // スワイプ開始時の位置
    private Vector2 currentTouchPosition;   // スワイプ終了時の位置
    private Vector2 swipeDelta;         // スワイプの差分
    private const float minSwipeDistance = 100f;
    private const float actionInterval = 0.2f;
    private float lastActionTime = 0f;

    // スワイプ入力から移動方向を取得
    private Direction GetSwipeDirection()
    {
        Direction swipeDirection = Direction.None;

        if (Input.touchCount != 1)
        {
            swipeValid = false;
            return swipeDirection;
        }

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0); // 1本目のタッチを取得

            switch (touch.phase)
            {
                case TouchPhase.Canceled:
                    swipeValid = false;
                    break;
                case TouchPhase.Began:
                    swipeValid = true;
                    // タッチ開始
                    startTouchPosition = touch.position;
                    break;

                case TouchPhase.Moved:
                    if (!swipeValid) break;
                    // タッチ移動中にスワイプを認識
                    currentTouchPosition = touch.position;
                    swipeDelta = currentTouchPosition - startTouchPosition;

                    if (CanDetectSwipe(swipeDelta))
                    {
                        swipeDirection = DetectSwipeDirection(swipeDelta);
                        startTouchPosition = currentTouchPosition; // 新たな基準点を設定
                        lastActionTime = Time.time;
                    }
                    break;

                case TouchPhase.Ended:
                    if (!swipeValid) break;
                    swipeValid = false;
                    // タッチ終了時にスワイプを認識
                    currentTouchPosition = touch.position;
                    swipeDelta = currentTouchPosition - startTouchPosition;

                    if (CanDetectSwipe(swipeDelta))
                    {
                        swipeDirection = DetectSwipeDirection(swipeDelta);
                    }

                    // 入力をリセット
                    startTouchPosition = Vector2.zero;
                    currentTouchPosition = Vector2.zero;
                    break;
            }
        }

        return swipeDirection;
    }

    private bool CanDetectSwipe(Vector2 swipeDelta)
    {
        return swipeDelta.magnitude > minSwipeDistance && Time.time - lastActionTime >= actionInterval;
    }

    // スワイプ方向の判定
    private Direction DetectSwipeDirection(Vector2 swipeDelta)
    {
        // スワイプ方向の判定
        if (Mathf.Abs(swipeDelta.x) > Mathf.Abs(swipeDelta.y))
        {
            // 横方向のスワイプ
            if (swipeDelta.x > 0)
            {
                return Direction.R;
            }
            else
            {
                return Direction.L;
            }
        }
        else if (Mathf.Abs(swipeDelta.y) > Mathf.Abs(swipeDelta.x))
        {
            // 縦方向のスワイプ
            if (swipeDelta.y > 0)
            {
                return Direction.U;
            }
            else
            {
                return Direction.D;
            }
        }

        return Direction.None;
    }
}
