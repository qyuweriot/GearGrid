using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using GearGrid.Solver.Unity;
using UnityEditor;
using UnityEngine;
using SolverStage = GearGrid.Solver.SolverStage;
using SolverSearch = GearGrid.Solver.SolverSearch;
using SolverDirection = GearGrid.Solver.Direction;
using SearchStatus = GearGrid.Solver.SearchStatus;
using Debug = UnityEngine.Debug;

public static class SolverMenu
{
    private const string ChapterPath = "Assets/Stage/ChapterDB.asset";
    private const string SolutionPath = "Assets/Resources/StageSolutions.asset";

    [MenuItem("GearGrid/Solve All Stages")]
    private static void SolveAllMenu() => SolveAll();

    [MenuItem("GearGrid/Verify Solver")]
    private static void VerifyAllMenu() => VerifyAll();

    public static string SolveAll()
    {
        var table = new StringBuilder("章-面 名前 最短手数 状態数 ミリ秒\n");
        try
        {
            RequireEditMode();
            var entries = new List<StageSolutionDatabase.Entry>();
            var total = Stopwatch.StartNew();
            long expanded = 0;
            foreach (var item in AllStages())
            {
                var timer = Stopwatch.StartNew();
                SolverStage stage = SolverBridge.FromStageData(item.data);
                SolverSearch search = SolverSearch.Solve(stage, stage.StartState);
                var moves = new StringBuilder();
                if (search.Status == SearchStatus.Found)
                    foreach (SolverDirection dir in search.GetPath()) moves.Append(dir.ToString());
                else if (search.Status != SearchStatus.Unsolvable)
                    throw new InvalidOperationException(item.label + ": " + search.Status);
                timer.Stop();
                int minMoves = search.Status == SearchStatus.Found ? moves.Length : -1;
                entries.Add(new StageSolutionDatabase.Entry
                {
                    stage = item.data, moves = moves.ToString(), minMoves = minMoves,
                    expandedStates = search.ExpandedStates
                });
                expanded += search.ExpandedStates;
                table.AppendLine($"{item.label} {minMoves} {search.ExpandedStates} {timer.Elapsed.TotalMilliseconds:F3}");
            }

            // 全面を解けてから保存し、途中の失敗では既存のデータを残す
            var database = AssetDatabase.LoadAssetAtPath<StageSolutionDatabase>(SolutionPath);
            if (database == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                    AssetDatabase.CreateFolder("Assets", "Resources");
                database = ScriptableObject.CreateInstance<StageSolutionDatabase>();
                database.entries = entries;
                AssetDatabase.CreateAsset(database, SolutionPath);
            }
            else
            {
                database.entries = entries;
                EditorUtility.SetDirty(database);
            }
            AssetDatabase.SaveAssets();
            table.AppendLine($"合計 {entries.Count} 面 / {expanded} 状態 / {total.Elapsed.TotalMilliseconds:F3} ms");
            Debug.Log(table.ToString());
            return table.ToString();
        }
        catch (Exception ex)
        {
            string result = "FAIL\n" + table + ex;
            Debug.LogError(result);
            return result;
        }
    }

    public static string VerifyAll()
    {
        StageData previousStage = StageManager.stageData;
        string context = "検証開始";
        try
        {
            RequireEditMode();
            var database = AssetDatabase.LoadAssetAtPath<StageSolutionDatabase>(SolutionPath);
            if (database == null) throw new InvalidOperationException("先に SolverMenu.SolveAll() を実行してください。");
            var random = new System.Random(12345);
            var executor = new MoveExecutor();
            var verified = new HashSet<StageData>();
            int count = 0;
            foreach (var item in AllStages())
            {
                context = item.label;
                StageManager.SetStage(item.data);
                SolverStage solver = SolverBridge.FromStageData(item.data);
                StateOriginator state = StartState();
                for (int step = 1; step <= 2000; step++)
                {
                    Direction dir = (Direction)(random.Next(4) * 2);
                    context = $"{item.label} ランダム {step} 手目 {dir}";
                    CompareStep(executor, solver, state, dir, context);
                    if (StageManager.IsGoal(state.py, state.px)) state = StartState();
                }
                context = item.label + " 保存手順";
                if (!database.TryGet(item.data, out var entry))
                    throw new InvalidOperationException(context + " がありません。");
                if (entry.minMoves < 0)
                {
                    if (entry.minMoves != -1 || !string.IsNullOrEmpty(entry.moves) ||
                        SolverSearch.Solve(solver, solver.StartState).Status != SearchStatus.Unsolvable)
                        throw new InvalidOperationException(context + " の解なし情報が一致しません。");
                }
                else
                {
                    if (entry.moves == null || entry.moves.Length != entry.minMoves)
                        throw new InvalidOperationException(context + " の文字数と minMoves が一致しません。");
                    state = StartState();
                    for (int step = 0; step < entry.moves.Length; step++)
                    {
                        Direction dir = ParseDirection(entry.moves[step]);
                        context = $"{item.label} 保存手順 {step + 1} 手目 {dir}";
                        if (StageManager.IsGoal(state.py, state.px))
                            throw new InvalidOperationException(context + " より前にゴールしています。");
                        if (!CompareStep(executor, solver, state, dir, context))
                            throw new InvalidOperationException(context + " は移動できません。");
                        state.IncrementTurn();
                    }
                    if (!StageManager.IsGoal(state.py, state.px) || state.turn != entry.minMoves)
                        throw new InvalidOperationException(context + " ゴールまたは手数が不一致: " + Describe(state));
                }
                verified.Add(item.data);
                count++;
            }
            foreach (var entry in database.entries)
                if (entry == null || !verified.Contains(entry.stage))
                    throw new InvalidOperationException("保存データに章一覧にない面があります。");
            if (database.entries.Count != count)
                throw new InvalidOperationException("保存データと章一覧の面数が一致しません。");
            string result = $"PASS\n{count} 面 × 2000 手の比較、全保存手順の再生が一致しました。";
            Debug.Log(result);
            return result;
        }
        catch (Exception ex)
        {
            string result = "FAIL\n" + context + "\n" + ex;
            Debug.LogError(result);
            return result;
        }
        finally
        {
            StageManager.SetStage(previousStage);
        }
    }

    private static bool CompareStep(MoveExecutor executor, SolverStage solver, StateOriginator state,
                                    Direction dir, string context)
    {
        if (!SolverBridge.TryEncode(solver, state, out long before))
            throw new InvalidOperationException(context + " 入力状態を変換できません: " + Describe(state));
        bool expectedMoved = solver.TryStep(before, SolverBridge.ToSolver(dir), out long expected);
        bool moved = executor.Simulate(state, dir).Moved;
        bool encoded = SolverBridge.TryEncode(solver, state, out long actual);
        if (!encoded || moved != expectedMoved || actual != expected)
        {
            solver.Decode(expected, out int px, out int py, out int[][] arms);
            throw new InvalidOperationException($"{context}\n開始キー={before}\n" +
                $"ゲーム moved={moved} key={(encoded ? actual.ToString() : "変換不可")} {Describe(state)}\n" +
                $"ソルバー moved={expectedMoved} key={expected} {Describe(px, py, arms)}");
        }
        return moved;
    }

    private static string Describe(StateOriginator state) => Describe(state.px, state.py, state.kaitenWalls);

    private static string Describe(int px, int py, IEnumerable<int[]> arms)
    {
        var text = new StringBuilder($"位置=({px},{py}) 腕=");
        foreach (int[] arm in arms) text.Append('[').Append(string.Join(",", arm)).Append(']');
        return text.ToString();
    }

    private static StateOriginator StartState()
    {
        int[] start = StageManager.GetStart();
        return new StateOriginator(start[1], start[0], StageManager.GetKaitenWalls());
    }

    private static Direction ParseDirection(char move)
    {
        switch (move)
        {
            case 'U': return Direction.U;
            case 'L': return Direction.L;
            case 'D': return Direction.D;
            case 'R': return Direction.R;
            default: throw new InvalidOperationException("不正な手順: " + move);
        }
    }

    private static IEnumerable<(StageData data, string label)> AllStages()
    {
        var chapters = AssetDatabase.LoadAssetAtPath<ChaptersDatabase>(ChapterPath);
        if (chapters == null) throw new InvalidOperationException(ChapterPath + " がありません。");
        for (int c = 0; c < chapters.ChapterCount(); c++)
        {
            StagesDatabase chapter = chapters.GetChapter(c);
            if (chapter == null) throw new InvalidOperationException($"章 {c + 1} がありません。");
            for (int s = 0; s < chapter.StageCount(); s++)
            {
                StageData stage = chapter.GetStage(s);
                if (stage == null) throw new InvalidOperationException($"面 {c + 1}-{s + 1} がありません。");
                yield return (stage, $"{c + 1}-{s + 1} {stage.name}");
            }
        }
    }

    private static void RequireEditMode()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("プレイモードを終了してから実行してください。");
    }
}
