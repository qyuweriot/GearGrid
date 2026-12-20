using System;
using System.Collections.Generic;
using System.Diagnostics;
using DG.Tweening;
using GearGrid.Solver.Unity;
using UnityEngine;
using SolverDirection = GearGrid.Solver.Direction;
using SolverStage = GearGrid.Solver.SolverStage;
using SolverSearch = GearGrid.Solver.SolverSearch;
using SearchStatus = GearGrid.Solver.SearchStatus;

public class HintController : MonoBehaviour
{
    private MazeController maze;
    private GameplayController gameplay;
    private StageData stageData;
    private StateOriginator initializedState;
    private SolverStage stage;
    private StageSolutionDatabase database;
    private readonly Dictionary<long, SolverDirection> nextMoves = new Dictionary<long, SolverDirection>();
    private readonly HashSet<long> unsolvable = new HashSet<long>();
    private readonly HashSet<long> unknown = new HashSet<long>();
    private bool hintOn;
    private bool pending;
    private SolverSearch search;
    private long searchStart;
    private PlayerController player;
    private Color playerColor;
    private SpriteRenderer arrow;
    private Texture2D arrowTexture;
    private Sprite arrowSprite;
    private Tween arrowMove;
    private Tween arrowFade;
    public bool IsOn => hintOn;
    // メニューの「?」を ON のときに塗る色（プレイヤーの色）
    public Color OnColor { get { Color color = playerColor; color.a = 1; return color; } }
    public event Action Changed;

    private void Awake()
    {
        database = Resources.Load<StageSolutionDatabase>("StageSolutions");
        player = FindFirstObjectByType<PlayerController>();
        // Undo の光りが混ざらないよう、元の色を覚える。
        var playerRenderer = player != null ? player.GetComponentInChildren<SpriteRenderer>() : null;
        playerColor = playerRenderer != null ? playerRenderer.color : Color.white;
        CreateArrow();
    }

    // MazeController の Awake の順序に依存せず、Gameplay の生成後に接続する
    public void Initialize(MazeController controller)
    {
        if (gameplay != null)
        {
            gameplay.StateChanged -= OnStateChanged;
            gameplay.MoveStarted -= OnMoveStarted;
        }
        maze = controller;
        gameplay = maze.Gameplay;
        gameplay.StateChanged += OnStateChanged;
        gameplay.MoveStarted += OnMoveStarted;
        OnStateChanged();
    }

    private void OnStateChanged()
    {
        ClearHint();
        pending = true;
        if (stageData != maze.CurrentStage)
        {
            hintOn = false;
            Changed?.Invoke();
            nextMoves.Clear();
            unsolvable.Clear();
            unknown.Clear();
        }
        if (gameplay.CurrentState == null || maze.CurrentStage == null) return;
        if (stageData == maze.CurrentStage && initializedState == gameplay.CurrentState) return;

        stageData = maze.CurrentStage;
        initializedState = gameplay.CurrentState;
        stage = SolverBridge.FromStageData(stageData);
        nextMoves.Clear();
        if (database != null && database.TryGet(stageData, out var entry) && entry.minMoves >= 0 &&
            entry.moves != null && entry.moves.Length == entry.minMoves)
        {
            var path = new List<SolverDirection>();
            foreach (char move in entry.moves)
            {
                switch (move)
                {
                    case 'U': path.Add(SolverDirection.U); break;
                    case 'L': path.Add(SolverDirection.L); break;
                    case 'D': path.Add(SolverDirection.D); break;
                    case 'R': path.Add(SolverDirection.R); break;
                    default: return;
                }
            }
            CachePath(stage.StartState, path);
        }
    }

    private void OnMoveStarted()
    {
        ClearHint();
        pending = true;
    }

    public void ToggleHint()
    {
        if (!isActiveAndEnabled || gameplay == null) return;
        hintOn = !hintOn;
        if (hintOn)
        {
            pending = true;
            SoundManager.Instance.Play(GameSound.Hint);
        }
        else
            ClearHint();
        Changed?.Invoke();
    }

    private void EvaluateHint()
    {
        if (!isActiveAndEnabled || gameplay == null || stage == null || gameplay.IsGoal || gameplay.IsMoving) return;
        if (search != null) return;
        ClearHint();
        if (!SolverBridge.TryEncode(stage, gameplay.CurrentState, out long key)) return;
        if (nextMoves.TryGetValue(key, out SolverDirection dir))
        {
            ShowArrow(dir);
            return;
        }
        if (unsolvable.Contains(key))
        {
            if (player != null) player.SetStuck(true);
            return;
        }
        if (unknown.Contains(key)) return;
        searchStart = key;
        search = new SolverSearch(stage, key, GameConfig.HintMaxStates);
    }

    private void Update()
    {
        if (hintOn && pending && search == null && gameplay != null && !gameplay.IsMoving && !gameplay.IsGoal)
        {
            pending = false;
            EvaluateHint();
        }
        if (search == null) return;

        var timer = Stopwatch.StartNew();
        // 小さい単位で時間を確認し、残りは次のフレームへ回す
        while (search.Status == SearchStatus.Running && timer.Elapsed.TotalMilliseconds < GameConfig.HintFrameBudgetMs)
            search.Step(1);

        if (search.Status == SearchStatus.Running) return;

        SearchStatus status = search.Status;
        List<SolverDirection> path = status == SearchStatus.Found ? search.GetPath() : null;
        search = null;
        if (status == SearchStatus.Found)
        {
            CachePath(searchStart, path);
            if (path.Count > 0) ShowArrow(path[0]);
        }
        else if (status == SearchStatus.Unsolvable)
        {
            unsolvable.Add(searchStart);
            if (player != null) player.SetStuck(true);
        }
        else if (status == SearchStatus.LimitExceeded)
            unknown.Add(searchStart);
    }

    private void CachePath(long start, IList<SolverDirection> path)
    {
        // 古い保存データがあっても、ゴールまで再生できた経路だけを採用する
        var keys = new List<long>();
        long current = start;
        foreach (SolverDirection dir in path)
        {
            keys.Add(current);
            if (!stage.TryStep(current, dir, out long next)) return;
            current = next;
        }
        if (!stage.IsGoal(current)) return;
        for (int i = 0; i < path.Count; i++) nextMoves[keys[i]] = path[i];
    }

    private void ShowArrow(SolverDirection dir)
    {
        if (player == null || arrow == null) return;
        Direction gameDir = SolverBridge.ToGame(dir);
        Vector3 direction = new Vector3(def.dx(gameDir), def.dy(gameDir), 0);
        float cellSize = StageManager.GetCellSize();
        arrow.transform.position = player.transform.position + direction * (cellSize * GameConfig.HintArrowDistance);
        arrow.transform.localScale = Vector3.one * (cellSize * GameConfig.HintArrowScale);
        arrow.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90);
        var playerRenderer = player.GetComponentInChildren<SpriteRenderer>();
        Color color = playerColor;
        color.a = GameConfig.HintArrowAlpha;
        arrow.color = color;
        if (playerRenderer != null)
        {
            arrow.sortingLayerID = playerRenderer.sortingLayerID;
            arrow.sortingOrder = playerRenderer.sortingOrder + 1;
        }
        arrow.gameObject.SetActive(true);
        arrowMove = arrow.transform.DOMove(arrow.transform.position + direction * (cellSize * GameConfig.HintArrowPulseDistance),
                GameConfig.HintArrowPulseDuration).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
        arrowFade = arrow.DOFade(GameConfig.HintArrowFadeAlpha, GameConfig.HintArrowPulseDuration)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true);
    }

    private void ClearHint()
    {
        search = null;
        if (player != null) player.SetStuck(false);
        arrowMove?.Kill();
        arrowFade?.Kill();
        arrowMove = null;
        arrowFade = null;
        if (arrow != null) arrow.gameObject.SetActive(false);
    }

    private void CreateArrow()
    {
        const int size = 64;
        arrowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                if (Mathf.Abs(x - (size - 1) * 0.5f) <= (size - 1 - y) * 0.5f)
                    pixels[y * size + x] = new Color32(255, 255, 255, 255);
        arrowTexture.SetPixels32(pixels);
        arrowTexture.Apply();
        arrowTexture.wrapMode = TextureWrapMode.Clamp;
        arrowSprite = Sprite.Create(arrowTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        var obj = new GameObject("HintArrow", typeof(SpriteRenderer));
        arrow = obj.GetComponent<SpriteRenderer>();
        arrow.sprite = arrowSprite;
        obj.SetActive(false);
    }

    private void OnDisable()
    {
        ClearHint();
    }

    private void OnDestroy()
    {
        if (gameplay != null)
        {
            gameplay.StateChanged -= OnStateChanged;
            gameplay.MoveStarted -= OnMoveStarted;
        }
        ClearHint();
        if (arrow != null) Destroy(arrow.gameObject);
        if (arrowSprite != null) Destroy(arrowSprite);
        if (arrowTexture != null) Destroy(arrowTexture);
    }
}
