using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InputManager : MonoBehaviour
{
    public static Direction direction = Direction.None;
    private const float twoFingerTapMaxDuration = 0.4f;
    private const float twoFingerTapMaxMovement = 40f;
    private const float swipeSuppressionAfterUndo = 0.2f;
    private const float keyboardUndoRepeatDelay = 0.35f;
    private const float keyboardRepeatInterval = 0.18f;

    private bool isTrackingTwoFingerTap;
    private bool hasSecondTouch;
    private float twoFingerTapStartTime;
    private float swipeSuppressionUntil;
    private float keyboardMoveNextRepeatTime;
    private float keyboardUndoNextRepeatTime;
    private Direction keyboardHeldDirection = Direction.None;
    private Vector2 firstTouchStartPosition;
    private Vector2 secondTouchStartPosition;
    
    public static Direction GetDirection()
    {
        return direction;
    }

    // Update is called once per frame
    async void Update()
    {
# if UNITY_EDITOR || UNITY_STANDALONE || UNITY_WEBGL
        direction = GetKeyboardDirection();
#endif
        if (IsUndo())
        {
            swipeSuppressionUntil = Time.time + swipeSuppressionAfterUndo;
            await MazeController.mazeController.Undo();
            return;
        }

    # if UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL
        if (direction == Direction.None)
        {
            direction = GetSwipeDirection();
        }
    #endif
        if (direction != Direction.None)
        {
            await MazeController.mazeController.TryMove(direction);
            direction = Direction.None;
            return;
        }
        if (IsRestart())
        {
            await MazeController.mazeController.Restart();
            return;
        }
        if (IsExit())
        {
            await MazeController.mazeController.Exit();
            return;
        }
        if (IsNextStage())
        {
            await MazeController.mazeController.NextStage();
            return;
        }
    }

    private bool IsUndo()
    {
        if (Input.GetKeyDown(KeyCode.Z))
        {
            keyboardUndoNextRepeatTime = Time.time + keyboardUndoRepeatDelay;
            return true;
        }

        if (Input.GetKey(KeyCode.Z) && Time.time >= keyboardUndoNextRepeatTime)
        {
            keyboardUndoNextRepeatTime = Time.time + keyboardRepeatInterval;
            return true;
        }

        if (IsTwoFingerTapUndo())
        {
            return true;
        }

        return false;
    }

    private bool IsRestart()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            return true;
        }
        return false;
    }

    private bool IsExit()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            return true;
        }
        return false;
    }

    private bool IsNextStage()
    {
        if (MazeController.mazeController.IsGoal && ( Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) ))
        {
            return true;
        }
        return false;
    }

    // キーボード入力から移動方向を取得
    private Direction GetKeyboardDirection()
    {
        Direction heldDirection = GetHeldKeyboardDirection();

        if (heldDirection != Direction.None)
        {
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)
                || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)
                || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)
                || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                keyboardMoveNextRepeatTime = Time.time;
                return heldDirection;
            }

            if (Time.time >= keyboardMoveNextRepeatTime)
            {
                keyboardMoveNextRepeatTime = Time.time + keyboardRepeatInterval;
                return heldDirection;
            }

            return Direction.None;
        }

        keyboardMoveNextRepeatTime = Time.time + keyboardRepeatInterval;
        return Direction.None;
    }

    private Direction GetHeldKeyboardDirection()
    {
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
        {
            return Direction.U;
        }
        else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
        {
            return Direction.L;
        }
        else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
        {
            return Direction.D;
        }
        else if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
        {
            return Direction.R;
        }
        
        return Direction.None;
    }

    private bool IsTwoFingerTapUndo()
    {
#if UNITY_ANDROID || UNITY_IOS || UNITY_WEBGL
        if (Input.touchCount == 0)
        {
            bool isUndo = isTrackingTwoFingerTap && hasSecondTouch && Time.time - twoFingerTapStartTime <= twoFingerTapMaxDuration;
            isTrackingTwoFingerTap = false;
            hasSecondTouch = false;

            return isUndo;
        }

        if (!isTrackingTwoFingerTap)
        {
            if (Input.touchCount == 1)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    isTrackingTwoFingerTap = true;
                    hasSecondTouch = false;
                    twoFingerTapStartTime = Time.time;
                    firstTouchStartPosition = touch.position;
                    secondTouchStartPosition = touch.position;
                }

                return false;
            }

            if (Input.touchCount == 2)
            {
                Touch firstTouch = Input.GetTouch(0);
                Touch secondTouch = Input.GetTouch(1);

                if (firstTouch.phase == TouchPhase.Began || secondTouch.phase == TouchPhase.Began)
                {
                    isTrackingTwoFingerTap = true;
                    hasSecondTouch = true;
                    twoFingerTapStartTime = Time.time;
                    firstTouchStartPosition = firstTouch.position;
                    secondTouchStartPosition = secondTouch.position;
                }
            }

            return false;
        }

        if (Time.time - twoFingerTapStartTime > twoFingerTapMaxDuration)
        {
            isTrackingTwoFingerTap = false;
            hasSecondTouch = false;
            return false;
        }

        if (Input.touchCount > 2)
        {
            isTrackingTwoFingerTap = false;
            hasSecondTouch = false;
            return false;
        }

        if (Input.touchCount == 1)
        {
            Touch singleTouch = Input.GetTouch(0);
            float singleTouchMovement = Vector2.Distance(firstTouchStartPosition, singleTouch.position);

            if (singleTouchMovement > twoFingerTapMaxMovement)
            {
                isTrackingTwoFingerTap = false;
                hasSecondTouch = false;
            }

            return false;
        }

        Touch currentFirstTouch = Input.GetTouch(0);
        Touch currentSecondTouch = Input.GetTouch(1);

        hasSecondTouch = true;

        float firstTouchMovement = Vector2.Distance(firstTouchStartPosition, currentFirstTouch.position);
        float secondTouchMovement = Vector2.Distance(secondTouchStartPosition, currentSecondTouch.position);

        if (firstTouchMovement > twoFingerTapMaxMovement || secondTouchMovement > twoFingerTapMaxMovement)
        {
            isTrackingTwoFingerTap = false;
            hasSecondTouch = false;
            return false;
        }

        bool isTouchEnded = currentFirstTouch.phase == TouchPhase.Ended || currentFirstTouch.phase == TouchPhase.Canceled
            || currentSecondTouch.phase == TouchPhase.Ended || currentSecondTouch.phase == TouchPhase.Canceled;

        if (isTouchEnded)
        {
            bool isUndo = hasSecondTouch && Time.time - twoFingerTapStartTime <= twoFingerTapMaxDuration;
            isTrackingTwoFingerTap = false;
            hasSecondTouch = false;
            return isUndo;
        }
#endif

        return false;
    }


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

        if (Time.time < swipeSuppressionUntil)
        {
            return swipeDirection;
        }

        if (Input.touchCount != 1)
        {
            return swipeDirection;
        }

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0); // 1本目のタッチを取得

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    // タッチ開始
                    startTouchPosition = touch.position;
                    break;

                case TouchPhase.Moved:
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
