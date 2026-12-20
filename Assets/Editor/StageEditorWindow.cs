using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using GearGrid.Solver;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Stopwatch = System.Diagnostics.Stopwatch;

// 軸の数字と腕の並びを一緒にそろえる。
public static partial class StageEditorBoard
{
    public static void Normalize(StageData board)
    {
        var sorted = new List<KaitenWallData>();
        for (int y = 0; y < board.height; y++)
        {
            var row = board.walls[y].ToCharArray();
            for (int x = 0; x < board.width; x++)
            {
                int n = row[x] - '0';
                if (n < 0 || n >= board.kaitenWalls.Count) continue;
                var p = board.kaitenWalls[n]; p.num = sorted.Count;
                row[x] = (char)('0' + sorted.Count); sorted.Add(p);
            }
            board.walls[y] = new string(row);
        }
        board.kaitenWalls = sorted;
    }
}

public class StageEditorWindow : EditorWindow
{
    [Serializable] private sealed class Document { public Record[] stages = null; }
    [Serializable] private sealed class Record
    {
        public string name = null;
        public int width = 0, height = 0;
        public string[] walls = null;
        public Arm[] kaitenWalls = null;
        public int minMoves = 0, pushes = 0, reachableStates = 0;
        public string moves = null, origin = null;
    }
    [Serializable] private sealed class Arm { public bool isDouzi = false; public int[] kaitenwall = null; }
    [SerializeField] private StageData board;
    [SerializeField] private StageData stageData;
    [SerializeField] private int chapterIndex, stageIndex;
    [SerializeField] private Vector2Int selected = new Vector2Int(-1,-1);
    private ChaptersDatabase chapters;
    private IEnumerator<int> work;
    private StageEvaluator.Result result;
    private string notice = "", hover = "";
    private Vector2 scroll;
    private int tool, resizeWidth, resizeHeight;
    private bool saveSucceeded;
    private Vector2Int dragging = new Vector2Int(-1,-1);
    private long[] playback;
    private SolverStage playbackStage;
    private int playbackStep, playbackSpeed=20;
    private bool playbackPlaying;
    private double playbackTime;
    public int PlaybackStep => playbackStep;
    public int PlaybackCount => playback==null?-1:playback.Length-1;
    public bool PlaybackPlaying => playbackPlaying;
    public Vector2Int PlaybackPlayer
    {
        get
        {
            if(playback==null) return new Vector2Int(-1,-1);
            playbackStage.Decode(playback[playbackStep],out int x,out int y,out _); return new Vector2Int(x,y);
        }
    }
    public bool PlaybackAtGoal => playback!=null && playbackStage.IsGoal(playback[playbackStep]);
    private bool ReplayActive => playbackStep>0 || playbackPlaying;
    public bool IsBusy => work != null;
    public StageEvaluator.Result CurrentResult => result;
    public string[] Problems => result == null ? Array.Empty<string>() : result.Problems.Select(p => p.ToString()).ToArray();
    public string[] Walls => board == null ? Array.Empty<string>() : (string[])board.walls.Clone();
    public int[][] Arms => board == null ? Array.Empty<int[]>() : board.kaitenWalls.Select(p => (int[])p.kaitenwall.Clone()).ToArray();
    public bool[] Douzi => board == null ? Array.Empty<bool>() : board.kaitenWalls.Select(p => p.isDouzi).ToArray();
    private bool Playing => EditorApplication.isPlayingOrWillChangePlaymode;
    private bool Dirty => board != null && stageData != null && (board.width != stageData.width || board.height != stageData.height ||
        !board.walls.SequenceEqual(stageData.walls) || board.kaitenWalls.Count != stageData.kaitenWalls.Count ||
        board.kaitenWalls.Where((p,n) => p.num != stageData.kaitenWalls[n].num || p.isDouzi != stageData.kaitenWalls[n].isDouzi || !p.kaitenwall.SequenceEqual(stageData.kaitenWalls[n].kaitenwall)).Any());
    [MenuItem("GearGrid/Stage Editor")]
    public static StageEditorWindow Open()
    {
        var w = GetWindow<StageEditorWindow>(); w.titleContent = new GUIContent("ステージエディタ"); w.Show(); return w;
    }
    private void OnEnable()
    {
        titleContent = new GUIContent("ステージエディタ"); minSize = new Vector2(700,500); wantsMouseMove = true;
        chapters = AssetDatabase.LoadAssetAtPath<ChaptersDatabase>("Assets/Stage/ChapterDB.asset");
        EditorApplication.update += UpdateWork; Undo.undoRedoPerformed += OnUndo;
        if (board != null) { resizeWidth = board.width; resizeHeight = board.height; Restart(); }
        else Select(chapterIndex,stageIndex);
    }
    private void OnDisable() { EditorApplication.update -= UpdateWork; Undo.undoRedoPerformed -= OnUndo; CancelWork(); StopPlayback(); }
    private void OnDestroy() { if (board != null) DestroyImmediate(board); }
    private void CancelWork() { work?.Dispose(); work = null; }
    private void OnUndo() { if (board == null) return; resizeWidth = board.width; resizeHeight = board.height; Restart(); }
    public void UndoEdit() { if (!Playing) { Undo.FlushUndoRecordObjects(); Undo.PerformUndo(); } }
    public void RedoEdit() { if (!Playing) Undo.PerformRedo(); }
    public void Select(int chapterIndex, int stageIndex)
    {
        if (chapters == null || chapterIndex < 0 || chapterIndex >= chapters.chapters.Length) return;
        var chapter = chapters.chapters[chapterIndex];
        if (chapter == null || chapter.stages == null || stageIndex < 0 || stageIndex >= chapter.stages.Length || chapter.stages[stageIndex] == null) return;
        CancelWork();
        if (board != null) { Undo.ClearUndo(board); DestroyImmediate(board); }
        this.chapterIndex = chapterIndex; this.stageIndex = stageIndex; stageData = chapter.stages[stageIndex];
        board = CreateInstance<StageData>(); board.hideFlags = HideFlags.HideAndDontSave;
        board.width = stageData.width; board.height = stageData.height; board.walls = (string[])stageData.walls.Clone();
        board.kaitenWalls = ClonePivots(stageData.kaitenWalls);
        selected = new Vector2Int(-1,-1); dragging = selected; resizeWidth = board.width; resizeHeight = board.height; notice = ""; Restart();
    }
    private static List<KaitenWallData> ClonePivots(List<KaitenWallData> source) => source.Select((p,n) => new KaitenWallData { num = n, isDouzi = p.isDouzi, kaitenwall = (int[])p.kaitenwall.Clone() }).ToList();
    private bool Inside(int x,int y) => board != null && x >= 0 && y >= 0 && x < board.width && y < board.height;
    private bool Border(int x,int y) => x == 0 || y == 0 || x == board.width-1 || y == board.height-1;
    private static bool Empty(char c) => c == '.' || c == '_';
    private int PivotAt(int x,int y) => Inside(x,y) && board.walls[y][x] >= '0' && board.walls[y][x] <= '9' ? board.walls[y][x]-'0' : -1;
    private Vector2Int PositionOf(int index)
    {
        for (int y=0;y<board.height;y++) for(int x=0;x<board.width;x++) if(board.walls[y][x] == '0'+index) return new Vector2Int(x,y);
        return new Vector2Int(-1,-1);
    }
    private void Cell(int x,int y,char c) { var row=board.walls[y].ToCharArray(); row[x]=c; board.walls[y]=new string(row); }
    private void RecordEdit() { Undo.IncrementCurrentGroup(); Undo.RecordObject(board,"ステージを編集"); }
    private void Changed() { StageEditorBoard.Normalize(board); Undo.FlushUndoRecordObjects(); Restart(); }
    public bool Paint(int x,int y,char cell)
    {
        if(Playing || ReplayActive || !Inside(x,y) || "#._sg".IndexOf(cell)<0) return false;
        bool border=Border(x,y);
        if(border && cell!='#' && cell!='g' || !border && cell=='g' || cell=='g' && (x==0 || x==board.width-1) && (y==0 || y==board.height-1)) return false;
        if(board.walls[y][x]==cell) return false;
        RecordEdit();
        if(cell=='s' || cell=='g') for(int yy=0;yy<board.height;yy++) for(int xx=0;xx<board.width;xx++) if(board.walls[yy][xx]==cell) Cell(xx,yy,cell=='s'?'.':'#');
        Cell(x,y,cell); Changed(); return true;
    }
    public int AddPivot(int x,int y)
    {
        if(Playing || ReplayActive || !Inside(x,y) || Border(x,y) || !Empty(board.walls[y][x])) return -1;
        if(board.kaitenWalls.Count>=10) { notice="回転壁は10個まで"; Repaint(); return -1; }
        RecordEdit(); var a=new int[4]; int[] dx={0,-1,0,1},dy={-1,0,1,0}; int direction=3;
        foreach(int d in new[]{3,2,1,0}) if(Empty(board.walls[y+dy[d]][x+dx[d]])) { direction=d; break; }
        a[direction]=1; Cell(x,y,(char)('0'+board.kaitenWalls.Count)); board.kaitenWalls.Add(new KaitenWallData { kaitenwall=a }); selected=new Vector2Int(x,y); Changed(); return PivotAt(x,y);
    }
    public bool SetArms(int index,int up,int left,int down,int right)
    {
        if(Playing || ReplayActive || board==null || index<0 || index>=board.kaitenWalls.Count) return false;
        int max=Math.Max(board.width,board.height); var a=new[]{up,left,down,right}.Select(v=>Math.Max(0,Math.Min(max,v))).ToArray();
        if(a.SequenceEqual(board.kaitenWalls[index].kaitenwall)) return false;
        RecordEdit(); board.kaitenWalls[index].kaitenwall=a; Changed(); return true;
    }
    public bool SetDouzi(int index,bool on)
    {
        if(Playing || ReplayActive || board==null || index<0 || index>=board.kaitenWalls.Count || board.kaitenWalls[index].isDouzi==on) return false;
        RecordEdit(); board.kaitenWalls[index].isDouzi=on; Changed(); return true;
    }
    public bool MovePivot(int index,int dx,int dy)
    {
        if(Playing || ReplayActive || board==null || index<0 || index>=board.kaitenWalls.Count) return false;
        var p=PositionOf(index); int x=p.x+dx,y=p.y+dy;
        if(!Inside(x,y) || Border(x,y) || !Empty(board.walls[y][x])) return false;
        RecordEdit(); Cell(p.x,p.y,'.'); Cell(x,y,(char)('0'+index)); selected=new Vector2Int(x,y); Changed(); return true;
    }
    public bool RemovePivot(int index)
    {
        if(Playing || ReplayActive || board==null || index<0 || index>=board.kaitenWalls.Count) return false;
        var p=PositionOf(index); return Paint(p.x,p.y,'.');
    }
    public bool Resize(int width,int height)
    {
        if(Playing || ReplayActive || board==null || width<5 || height<5 || width>20 || height>20 || width==board.width && height==board.height) return false;
        RecordEdit(); var old=board.walls; int oldW=board.width, oldH=board.height;
        var lost=new List<string>();
        var rows=new string[height];
        for(int y=0;y<height;y++)
        {
            var row=new char[width];
            for(int x=0;x<width;x++)
            {
                bool border=x==0 || y==0 || x==width-1 || y==height-1, corner=(x==0 || x==width-1) && (y==0 || y==height-1);
                char c=y<oldH && x<oldW ? old[y][x] : (border ? '#' : '.');
                // 外周に残るゴールは残す。外周から外れるゴールと、外周にかかるスタート・軸は壁にする。
                if(c=='g' && (!border || corner)) { lost.Add($"ゴール({x},{y})"); c='#'; }
                else if(border && c!='#' && c!='g') { if(c=='s') lost.Add($"スタート({x},{y})"); else if(char.IsDigit(c)) lost.Add($"回転壁({x},{y})"); c='#'; }
                row[x]=c;
            }
            rows[y]=new string(row);
        }
        // 古い盤からはみ出して消えたスタート・ゴール・軸も数える。
        for(int y=0;y<oldH;y++) for(int x=0;x<oldW;x++)
            if((x>=width || y>=height) && "sg0123456789".IndexOf(old[y][x])>=0) lost.Add(old[y][x]=='s' ? $"スタート({x},{y})" : old[y][x]=='g' ? $"ゴール({x},{y})" : $"回転壁({x},{y})");
        board.width=width; board.height=height; board.walls=rows; resizeWidth=width; resizeHeight=height;
        notice=lost.Count==0 ? $"大きさを {width}×{height} に変えた" : $"大きさを {width}×{height} に変えた。消えたもの：{string.Join("、",lost)}（置き直してください）";
        Changed(); return true;
    }
    private BoardShape Shape() => new BoardShape { Width=board.width, Height=board.height, Walls=Walls, Arms=Arms.ToList(), Douzi=Douzi.ToList() };
    private bool TransformBoard(Func<BoardShape,BoardShape> transform,Func<Vector2Int,Vector2Int> move,string message,List<string> lost=null)
    {
        if(Playing || ReplayActive || board==null) return false;
        try
        {
            var next=transform(Shape()); if(next==null) { notice="変更できない：位置または大きさが範囲外です"; Repaint(); return false; }
            var nextSelected=selected.x<0?selected:move(selected);
            var pivots=next.Arms.Select((a,n)=>new KaitenWallData { num=n, kaitenwall=a, isDouzi=next.Douzi[n] }).ToList();
            RecordEdit(); board.width=next.Width; board.height=next.Height; board.walls=next.Walls; board.kaitenWalls=pivots;
            selected=nextSelected; dragging=new Vector2Int(-1,-1); resizeWidth=board.width; resizeHeight=board.height;
            notice=message+(lost!=null && lost.Count>0?"。消えたもの："+string.Join("、",lost)+"（置き直してください）":"");
            Changed(); return true;
        }
        catch(Exception ex) { notice="変更に失敗："+ex.Message; Repaint(); return false; }
    }
    public bool Rotate(bool cw) => TransformBoard(b=>StageEditorBoard.Rotate(b,cw),
        p=>cw?new Vector2Int(board.height-1-p.y,p.x):new Vector2Int(p.y,board.width-1-p.x),cw?"右に 90° 回した":"左に 90° 回した");
    public bool Flip(bool horizontal) => TransformBoard(b=>StageEditorBoard.Flip(b,horizontal),
        p=>horizontal?new Vector2Int(board.width-1-p.x,p.y):new Vector2Int(p.x,board.height-1-p.y),horizontal?"左右反転した":"上下反転した");
    public bool InsertRow(int index) => EditLine(index,true,true);
    public bool DeleteRow(int index) => EditLine(index,true,false);
    public bool InsertColumn(int index) => EditLine(index,false,true);
    public bool DeleteColumn(int index) => EditLine(index,false,false);
    private bool EditLine(int index,bool row,bool insert)
    {
        var lost=new List<string>();
        return TransformBoard(b=>row?(insert?StageEditorBoard.InsertRow(b,index):StageEditorBoard.DeleteRow(b,index,lost)):
            (insert?StageEditorBoard.InsertColumn(b,index):StageEditorBoard.DeleteColumn(b,index,lost)),p=>
            {
                int v=row?p.y:p.x;
                if(!insert && v==index) return new Vector2Int(-1,-1);
                if(v>=index) v+=insert?1:-1;
                return row?new Vector2Int(p.x,v):new Vector2Int(v,p.y);
            },insert?$"{index} {(row?"行目の上に行":"列目の左に列")}を足した":$"{index} {(row?"行":"列")}目を消した",lost);
    }
    public int StartPlayback()
    {
        if(Playing || board==null || IsBusy || result==null || !result.Solved) return -1;
        if(playback!=null) return PlaybackCount;
        try
        {
            var shape=Shape(); var states=StageEditorBoard.Replay(shape,result.Moves);
            var stage=new SolverStage(shape.Width,shape.Height,shape.Walls,shape.Arms,shape.Douzi);
            if(!stage.IsGoal(states[states.Length-1])) throw new InvalidOperationException("最終状態がゴールではありません");
            playback=states; playbackStage=stage; playbackStep=0; dragging=new Vector2Int(-1,-1); Repaint(); return PlaybackCount;
        }
        catch(Exception ex) { notice="再生に失敗："+ex.Message; Repaint(); return -1; }
    }
    public int StepPlayback(int delta)
    {
        StopPlayback(); if(StartPlayback()<0) return playbackStep;
        playbackStep=(int)Math.Max(0,Math.Min(PlaybackCount,(long)playbackStep+delta)); Repaint(); return playbackStep;
    }
    public bool PlayAll()
    {
        if(StartPlayback()<0) return false;
        if(playbackStep==PlaybackCount) playbackStep=0;
        playbackPlaying=PlaybackCount>0; playbackTime=EditorApplication.timeSinceStartup; Repaint(); return true;
    }
    public void StopPlayback() { playbackPlaying=false; Repaint(); }
    private void UpdatePlayback()
    {
        if(!playbackPlaying) return;
        if(Playing) { StopPlayback(); return; }
        double now=EditorApplication.timeSinceStartup;
        int steps=(int)Math.Min(PlaybackCount-playbackStep,Math.Floor((now-playbackTime)*playbackSpeed));
        if(steps<=0) return;
        playbackStep+=steps; playbackTime+=(double)steps/playbackSpeed;
        if(playbackStep==PlaybackCount) playbackPlaying=false;
        Repaint();
    }
    private void DrawPlayback()
    {
        if(IsBusy || result==null || !result.Solved) return;
        GUILayout.Label("最短手順",EditorStyles.boldLabel);
        using(new EditorGUI.DisabledScope(Playing))
        {
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("最初へ")) StepPlayback(-playbackStep);
            if(GUILayout.Button("1 手戻る")) StepPlayback(-1);
            if(GUILayout.Button("1 手進む")) StepPlayback(1);
            EditorGUILayout.EndHorizontal();
            if(GUILayout.Button(playbackPlaying?"止める":"全部再生")) { if(playbackPlaying) StopPlayback(); else PlayAll(); }
            int step=EditorGUILayout.IntSlider(playbackStep,0,result.Moves.Length);
            if(step!=playbackStep) StepPlayback(step-playbackStep);
            string next=playbackStep==result.Moves.Length?"ゴール":"次："+"↑←↓→"["ULDR".IndexOf(result.Moves[playbackStep])];
            GUILayout.Label($"{playbackStep} / {result.Moves.Length} 手　{next}");
            int speed=EditorGUILayout.IntSlider("速さ（手/秒）",playbackSpeed,1,60);
            if(speed!=playbackSpeed) { playbackSpeed=speed; playbackTime=EditorApplication.timeSinceStartup; }
        }
    }
    private void Restart()
    {
        CancelWork(); playback=null; playbackStage=null; playbackStep=0; playbackPlaying=false; result=new StageEvaluator.Result();
        if(board!=null) { work=StageEvaluator.Begin(board.width,board.height,Walls,Arms,Douzi,result); UpdateWork(); }
        Repaint();
    }
    private void UpdateWork()
    {
        UpdatePlayback();
        if(work==null) return; var timer=Stopwatch.StartNew();
        try { while(work!=null && timer.ElapsedMilliseconds<15) if(!work.MoveNext()) CancelWork(); }
        catch(Exception ex) { StageRules.Add(result.Problems,true,"評価に失敗："+ex.Message); CancelWork(); }
        Repaint();
    }
    private bool ConfirmSelection()
    {
        if(!Dirty) return true;
        int choice=EditorUtility.DisplayDialogComplex("未保存の変更","この面の変更を保存しますか？","保存","やめる","捨てる");
        if(choice==2) return true; if(choice!=0) return false;
        Save(false); return saveSucceeded && !Dirty;
    }
    public string Save(bool skipConfirm)
    {
        saveSucceeded = false;
        if(Playing) return notice="Play を止めると編集できる";
        if(stageData==null || result==null || IsBusy) return notice="保存できない：計算中";
        if(result.Problems.Any(p=>p.Blocking)) return notice="保存できない：盤面の問題を直してください";
        if(!skipConfirm && result.Problems.Count>0 && !EditorUtility.DisplayDialog("条件に合わない",string.Join("\n",Problems),"保存する","やめる")) return notice="保存をやめた";
        try
        {
            string chapterName=chapters.chapters[chapterIndex].chapterName;
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Tools","StageGen","selected",chapterName.ToLowerInvariant()+".json"));
            string json=null; int oldMoves=-1;
            // 生成した面の章（今は LAB）は、Tools/StageGen/selected/<章名>.json も書きかえる。
            if(File.Exists(path))
            {
                var doc=JsonUtility.FromJson<Document>(File.ReadAllText(path));
                var record=doc?.stages?.FirstOrDefault(r=>r.name==stageData.name);
                if(record==null) throw new InvalidOperationException("JSON に同じ名前の面がありません");
                oldMoves=record.minMoves; record.width=board.width; record.height=board.height; record.walls=Walls;
                record.kaitenWalls=board.kaitenWalls.Select(p=>new Arm { isDouzi=p.isDouzi,kaitenwall=(int[])p.kaitenwall.Clone() }).ToArray();
                record.minMoves=result.MinMoves; record.pushes=result.Pushes; record.reachableStates=result.ReachableStates; record.moves=result.Moves;
                json=string.Join("\n",JsonUtility.ToJson(doc,true).Replace("\r\n","\n").Split('\n').Select(line=> { int spaces=line.TakeWhile(c=>c==' ').Count(); return new string(' ',spaces/2)+line.Substring(spaces); }))+"\n";
            }
            else oldMoves=StageEvaluator.Evaluate(stageData.width,stageData.height,stageData.walls,stageData.kaitenWalls.Select(p=>p.kaitenwall).ToArray(),stageData.kaitenWalls.Select(p=>p.isDouzi).ToArray()).MinMoves;
            // 保存は Unity の Undo に積まない（積むと、あとの Cmd+Z で保存した面が知らないうちに元に戻る）。
            stageData.width=board.width; stageData.height=board.height; stageData.walls=Walls; stageData.kaitenWalls=ClonePivots(board.kaitenWalls);
            EditorUtility.SetDirty(stageData); AssetDatabase.SaveAssets();
            if(json!=null) File.WriteAllText(path,json,new UTF8Encoding(false));
            string hints=SolverMenu.SolveAll(); notice=$"保存した：{stageData.name} {oldMoves} → {result.MinMoves} 手";
            if(hints.StartsWith("FAIL",StringComparison.Ordinal)) notice+="\nヒントの更新に失敗："+hints;
            else saveSucceeded = true;
        }
        catch(Exception ex) { notice="保存に失敗（一部が保存済みの可能性あり）："+ex.Message; }
        Repaint(); return notice;
    }
    private void OnGUI()
    {
        if(chapters==null) { GUILayout.Label("ChapterDB がありません"); return; }
        int chapter=EditorGUILayout.Popup("章",chapterIndex,chapters.chapters.Select((c,n)=>$"{n+1} {c.chapterName}").ToArray());
        if(chapter!=chapterIndex && ConfirmSelection()) Select(chapter,0);
        int columns=Math.Max(1,(int)(position.width-20)/60), count=chapters.chapters[chapterIndex].stages.Length;
        for(int start=0;start<count;start+=columns)
        {
            EditorGUILayout.BeginHorizontal();
            for(int s=start;s<Math.Min(count,start+columns);s++)
            {
                Color previous=GUI.backgroundColor; if(s==stageIndex) GUI.backgroundColor=Color.cyan;
                bool clicked=GUILayout.Button($"{chapterIndex+1}-{s+1}",GUILayout.Width(55)); GUI.backgroundColor=previous;
                if(clicked && s!=stageIndex && ConfirmSelection()) Select(chapterIndex,s);
            }
            EditorGUILayout.EndHorizontal();
        }
        if(board==null) return;
        var e=Event.current;
        if(e.type==EventType.KeyDown && !EditorGUIUtility.editingTextField && !Playing && !IsBusy && result!=null && result.Solved)
        {
            if(e.keyCode==KeyCode.LeftArrow) { StepPlayback(-1); e.Use(); }
            else if(e.keyCode==KeyCode.RightArrow) { StepPlayback(1); e.Use(); }
            else if(e.keyCode==KeyCode.Space) { if(playbackPlaying) StopPlayback(); else PlayAll(); e.Use(); }
        }
        if(e.type==EventType.KeyDown && !ReplayActive && !Playing && !EditorGUIUtility.editingTextField && e.keyCode>=KeyCode.Alpha1 && e.keyCode<=KeyCode.Alpha6) { tool=e.keyCode-KeyCode.Alpha1; e.Use(); }
        scroll=EditorGUILayout.BeginScrollView(scroll);
        GUILayout.Label(stageData.name+(Dirty?"  （未保存）":""),EditorStyles.boldLabel);
        using(new EditorGUI.DisabledScope(Playing || ReplayActive))
        {
            tool=GUILayout.Toolbar(tool,new[]{"1 壁","2 床","3 氷","4 スタート","5 ゴール","6 回転壁"});
            EditorGUILayout.BeginHorizontal();
            resizeWidth=EditorGUILayout.IntField("幅",resizeWidth,GUILayout.Width(210)); resizeHeight=EditorGUILayout.IntField("高さ",resizeHeight,GUILayout.Width(210));
            if(GUILayout.Button("大きさを変える")) Resize(resizeWidth,resizeHeight);
            if(GUILayout.Button("戻す")) UndoEdit(); if(GUILayout.Button("やり直す")) RedoEdit();
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("右に 90°")) Rotate(true); if(GUILayout.Button("左に 90°")) Rotate(false);
            if(GUILayout.Button("左右反転")) Flip(true); if(GUILayout.Button("上下反転")) Flip(false);
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.BeginHorizontal();
        DrawBoard();
        EditorGUILayout.BeginVertical(GUILayout.Width(260));
        DrawPivot();
        if(IsBusy) GUILayout.Label("計算中…");
        else if(result!=null)
        {
            GUILayout.Label($"最短手数：{result.MinMoves}　行ける状態：{result.ReachableStates}");
            GUILayout.Label($"回転させる手：{result.Pushes}（{(result.MinMoves>0?100f*result.Pushes/result.MinMoves:0):F1}%、生成の目安は 30% 以上）");
            GUILayout.Label($"回転の最少回数：{result.MinRotations}");
        }
        DrawPlayback();
        if(result!=null)
        {
            foreach(var p in result.Problems) EditorGUILayout.HelpBox(p.ToString(),p.Blocking?MessageType.Error:MessageType.Warning);
            if(!IsBusy && result.Problems.Count==0) GUILayout.Label("問題なし");
        }
        EditorGUILayout.EndVertical(); EditorGUILayout.EndHorizontal();
        if(ReplayActive) GUILayout.Label("再生中は編集できない（「最初へ」で戻る）");
        GUILayout.Label(hover);
        using(new EditorGUI.DisabledScope(Playing))
        {
            EditorGUILayout.BeginHorizontal();
            using(new EditorGUI.DisabledScope(IsBusy || result==null || result.Problems.Any(p=>p.Blocking))) if(GUILayout.Button("保存してゲームに反映")) Save(false);
            if(GUILayout.Button("保存前に戻す") && (!Dirty || EditorUtility.DisplayDialog("保存前に戻す","未保存の変更を捨てますか？","捨てる","やめる"))) Select(chapterIndex,stageIndex);
            if(GUILayout.Button("この面で遊ぶ")) PlayStage();
            EditorGUILayout.EndHorizontal();
        }
        if(Playing) EditorGUILayout.HelpBox("Play を止めると編集できる",MessageType.Info);
        if(notice.Length>0) EditorGUILayout.HelpBox(notice,MessageType.Info);
        EditorGUILayout.EndScrollView();
        if(e.type==EventType.MouseMove) Repaint();
    }
    private void DrawPivot()
    {
        int n=PivotAt(selected.x,selected.y); if(n<0 || n>=board.kaitenWalls.Count) return;
        GUILayout.Label($"回転壁 {n}",EditorStyles.boldLabel);
        using(new EditorGUI.DisabledScope(Playing || ReplayActive))
        {
            int[] a=(int[])board.kaitenWalls[n].kaitenwall.Clone(); string[] labels={"上","左","下","右"};
            for(int d=0;d<4;d++)
            {
                EditorGUILayout.BeginHorizontal(); GUILayout.Label(labels[d],GUILayout.Width(20));
                if(GUILayout.Button("−",GUILayout.Width(24))) a[d]--;
                a[d]=EditorGUILayout.IntField(a[d],GUILayout.Width(48));
                if(GUILayout.Button("＋",GUILayout.Width(24))) a[d]++;
                EditorGUILayout.EndHorizontal();
            }
            SetArms(n,a[0],a[1],a[2],a[3]); SetDouzi(n,EditorGUILayout.Toggle("同時回転",board.kaitenWalls[n].isDouzi));
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("↑")) MovePivot(n,0,-1); if(GUILayout.Button("←")) MovePivot(n,-1,0);
            if(GUILayout.Button("↓")) MovePivot(n,0,1); if(GUILayout.Button("→")) MovePivot(n,1,0);
            if(GUILayout.Button("消す")) RemovePivot(n);
            EditorGUILayout.EndHorizontal();
        }
    }
    private void DrawBoard()
    {
        float cell=Mathf.Clamp((position.width-320)/board.width,1,48);
        Rect full=GUILayoutUtility.GetRect(board.width*cell+20,board.height*cell+16,GUILayout.ExpandWidth(false));
        Rect area=new Rect(full.x+20,full.y+16,board.width*cell,board.height*cell);
        Rect RectAt(int x,int y) => new Rect(area.x+x*cell,area.y+y*cell,cell-1,cell-1);
        for(int x=0;x<board.width;x++) DrawHeader(new Rect(area.x+x*cell,full.y,cell,16),x,false);
        for(int y=0;y<board.height;y++) DrawHeader(new Rect(full.x,area.y+y*cell,20,cell),y,true);
        for(int y=0;y<board.height;y++) for(int x=0;x<board.width;x++)
        {
            char value=board.walls[y][x]; var rect=RectAt(x,y);
            Color color=value=='#'?new Color(.55f,.55f,.55f):value=='_'?new Color(0,.8f,.82f):value=='g'?new Color(.93f,.85f,.93f):new Color(.92f,.92f,.92f);
            EditorGUI.DrawRect(rect,color); if(value=='s' && !ReplayActive) EditorGUI.DrawRect(Inset(rect,cell*.24f),new Color(1,.45f,.65f));
        }
        int[][] arms;
        if(ReplayActive) playbackStage.Decode(playback[playbackStep],out _,out _,out arms);
        else arms=board.kaitenWalls.Select(p=>Enumerable.Range(0,8).Select(d=>d%2==0?p.kaitenwall[d/2]:0).ToArray()).ToArray();
        var yellow=new Color(1,.8f,0);
        // すべての棒を先に描く。
        for(int n=0;n<arms.Length;n++)
        {
            var p=PositionOf(n); if(p.x<0) continue;
            for(int d=0;d<8;d++)
            {
                int last=0;
                for(int k=1;k<=arms[n][d];k++) { if(!Inside(p.x+StageEditorBoard.Dx[d]*k,p.y-StageEditorBoard.Dy[d]*k)) break; last=k; }
                if(last>0) DrawRod(RectAt(p.x,p.y).center,RectAt(p.x+StageEditorBoard.Dx[d]*last,p.y-StageEditorBoard.Dy[d]*last).center,cell*.2f,yellow);
            }
        }
        for(int n=0;n<arms.Length;n++)
        {
            var p=PositionOf(n); if(p.x<0) continue;
            foreach(var c in StageEditorBoard.ArmCells(p.x,p.y,arms[n])) if(Inside(c.x,c.y)) EditorGUI.DrawRect(Inset(RectAt(c.x,c.y),cell*.18f),yellow);
        }
        for(int n=0;n<arms.Length;n++)
        {
            var p=PositionOf(n); if(p.x>=0) DrawCircle(Inset(RectAt(p.x,p.y),cell*.12f),yellow);
        }
        for(int n=0;n<arms.Length;n++)
        {
            var p=PositionOf(n); if(p.x>=0 && board.kaitenWalls[n].isDouzi) DrawCircle(Inset(RectAt(p.x,p.y),cell*.33f),new Color(0,.5f,0));
        }
        if(PivotAt(selected.x,selected.y)>=0) Outline(RectAt(selected.x,selected.y),Color.white);
        if(ReplayActive) { var p=PlaybackPlayer; DrawCircle(Inset(RectAt(p.x,p.y),cell*.2f),new Color(1,.45f,.65f)); }
        if(result!=null) foreach(var p in result.Problems) foreach(var c in p.Cells) if(Inside(c.x,c.y)) Outline(RectAt(c.x,c.y),Color.red);
        var e=Event.current;
        if(area.Contains(e.mousePosition))
        {
            int x=(int)((e.mousePosition.x-area.x)/cell),y=(int)((e.mousePosition.y-area.y)/cell);
            hover=$"({x},{y}) {board.walls[y][x]}";
            if(!Playing && !ReplayActive && (e.type==EventType.MouseDown || e.type==EventType.MouseDrag))
            {
                if(e.button==1) Paint(x,y,Border(x,y)?'#':'.');
                else if(e.button==0)
                {
                    if(tool<3 || tool<5 && e.type==EventType.MouseDown) Paint(x,y,"#._sg"[tool]);
                    else if(tool==5 && e.type==EventType.MouseDown)
                    {
                        if(PivotAt(x,y)>=0) { selected=new Vector2Int(x,y); dragging=selected; }
                        else AddPivot(x,y);
                    }
                }
                e.Use();
            }
            if(!Playing && !ReplayActive && e.type==EventType.MouseUp && e.button==0 && dragging.x>=0)
            { MovePivot(PivotAt(dragging.x,dragging.y),x-dragging.x,y-dragging.y); dragging=new Vector2Int(-1,-1); e.Use(); }
        }
        if(e.type==EventType.MouseUp) dragging=new Vector2Int(-1,-1);
    }
    private void DrawHeader(Rect rect,int index,bool row)
    {
        GUI.Label(rect,index.ToString(),EditorStyles.centeredGreyMiniLabel);
        var e=Event.current;
        if(Playing || ReplayActive || e.type!=EventType.MouseDown || e.button!=0 || !rect.Contains(e.mousePosition)) return;
        int size=row?board.height:board.width;
        var menu=new GenericMenu();
        void Item(string label,bool enabled,GenericMenu.MenuFunction action)
        { if(enabled) menu.AddItem(new GUIContent(label),false,action); else menu.AddDisabledItem(new GUIContent(label)); }
        Item(row?"上に行を足す":"左に列を足す",index>=1 && size<20,()=>EditLine(index,row,true));
        Item(row?"下に行を足す":"右に列を足す",index<=size-2 && size<20,()=>EditLine(index+1,row,true));
        Item(row?"この行を消す":"この列を消す",index>=1 && index<=size-2 && size>5,()=>EditLine(index,row,false));
        menu.ShowAsContext(); e.Use();
    }
    private static void DrawRod(Vector2 from,Vector2 to,float width,Color color)
    {
        if(Event.current.type!=EventType.Repaint || from==to) return;
        Vector2 v=(to-from).normalized,side=new Vector2(-v.y,v.x)*width*.5f;
        Color previous=Handles.color; Handles.color=color;
        Handles.DrawAAConvexPolygon((Vector3)(from+side),(Vector3)(to+side),(Vector3)(to-side),(Vector3)(from-side)); Handles.color=previous;
    }
    private static Rect Inset(Rect r,float v) => new Rect(r.x+v,r.y+v,r.width-v*2,r.height-v*2);
    private static void Outline(Rect r,Color c)
    {
        EditorGUI.DrawRect(new Rect(r.x,r.y,r.width,2),c); EditorGUI.DrawRect(new Rect(r.x,r.yMax-2,r.width,2),c);
        EditorGUI.DrawRect(new Rect(r.x,r.y,2,r.height),c); EditorGUI.DrawRect(new Rect(r.xMax-2,r.y,2,r.height),c);
    }
    private static void DrawCircle(Rect r,Color c)
    {
        if(Event.current.type!=EventType.Repaint) return;
        Color previous=Handles.color; Handles.color=c; Handles.DrawSolidDisc(new Vector3(r.center.x,r.center.y,0),Vector3.forward,r.width/2); Handles.color=previous;
    }
    private void PlayStage()
    {
        if (Playing) return;
        if (Dirty)
        {
            int choice = EditorUtility.DisplayDialogComplex("この面で遊ぶ", "変更を保存して遊びますか？", "保存", "やめる", "捨てずにそのまま遊ぶ");
            if (choice == 1) return;
            if (choice == 0) { Save(false); if (!saveSucceeded || Dirty) return; }
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        try
        {
            EditorSceneManager.OpenScene("Assets/Scenes/StageSelectScene.unity");
            SessionState.SetInt(StageEditorPlay.ChapterKey, chapterIndex);
            SessionState.SetInt(StageEditorPlay.StageKey, stageIndex);
            EditorApplication.EnterPlaymode();
        }
        catch (Exception ex) { StageEditorPlay.Clear(); notice = "起動に失敗：" + ex.Message; }
    }

}
[InitializeOnLoad]
internal static class StageEditorPlay
{
    internal const string ChapterKey = "GearGrid.StageEditor.Chapter";
    internal const string StageKey = "GearGrid.StageEditor.Stage";
    static StageEditorPlay() { EditorApplication.playModeStateChanged += OnPlayMode; }
    internal static void Clear() { SessionState.EraseInt(ChapterKey); SessionState.EraseInt(StageKey); }
    private static void OnPlayMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode) { Clear(); return; }
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        int chapter = SessionState.GetInt(ChapterKey, -1), stage = SessionState.GetInt(StageKey, -1);
        Clear();
        if (chapter < 0 || stage < 0) return;
        try
        {
            var session = GameSession.Instance;
            if (session == null) session = new GameObject("GameSession").AddComponent<GameSession>();
            session.chapterIndex = chapter; session.stageIndex = stage;
            SceneManager.LoadScene("MazeScene");
        }
        catch (Exception ex) { Debug.LogException(ex); }
    }
}
