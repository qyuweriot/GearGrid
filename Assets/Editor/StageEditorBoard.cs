using System;
using System.Collections.Generic;
using System.Linq;
using GearGrid.Solver;

public sealed class BoardShape
{
    public int Width, Height;
    public string[] Walls;
    public List<int[]> Arms;
    public List<bool> Douzi;
    public BoardShape Clone() => new BoardShape { Width=Width, Height=Height, Walls=(string[])Walls.Clone(),
        Arms=Arms.Select(a=>(int[])a.Clone()).ToList(), Douzi=new List<bool>(Douzi) };
}

public static partial class StageEditorBoard
{
    public static readonly int[] Dx={0,-1,-1,-1,0,1,1,1}, Dy={1,1,0,-1,-1,-1,0,1};
    private static bool Valid(BoardShape b) => b!=null && b.Width>0 && b.Height>0 && b.Walls!=null && b.Walls.Length==b.Height &&
        b.Walls.All(r=>r!=null && r.Length==b.Width) && b.Arms!=null && b.Arms.Count<=10 && b.Arms.All(a=>a!=null && a.Length==4) && b.Douzi!=null && b.Arms.Count==b.Douzi.Count;
    public static BoardShape Normalize(BoardShape source)
    {
        if(!Valid(source)) return null;
        var b=source.Clone(); b.Arms.Clear(); b.Douzi.Clear();
        for(int y=0;y<b.Height;y++)
        {
            var row=b.Walls[y].ToCharArray();
            for(int x=0;x<b.Width;x++)
            {
                int n=row[x]-'0'; if(n<0 || n>=source.Arms.Count) continue;
                if(b.Arms.Count>=10) return null;
                row[x]=(char)('0'+b.Arms.Count); b.Arms.Add((int[])source.Arms[n].Clone()); b.Douzi.Add(source.Douzi[n]);
            }
            b.Walls[y]=new string(row);
        }
        return b;
    }
    private static BoardShape Transform(BoardShape source,bool rotate,bool forward)
    {
        if(!Valid(source)) return null;
        var b=source.Clone(); if(rotate) { b.Width=source.Height; b.Height=source.Width; }
        var rows=Enumerable.Range(0,b.Height).Select(_=>new char[b.Width]).ToArray();
        for(int y=0;y<source.Height;y++) for(int x=0;x<source.Width;x++)
        {
            int xx=rotate ? (forward?source.Height-1-y:y) : (forward?source.Width-1-x:x);
            int yy=rotate ? (forward?x:source.Width-1-x) : (forward?y:source.Height-1-y);
            rows[yy][xx]=source.Walls[y][x];
        }
        b.Walls=rows.Select(r=>new string(r)).ToArray();
        foreach(var a in b.Arms)
        {
            var old=(int[])a.Clone();
            if(rotate) for(int d=0;d<4;d++) a[d]=old[(d+(forward?1:3))%4];
            else { int d=forward?1:0; a[d]=old[d+2]; a[d+2]=old[d]; }
        }
        return Normalize(b);
    }
    public static BoardShape Rotate(BoardShape b,bool cw) => Transform(b,true,cw);
    public static BoardShape Flip(BoardShape b,bool horizontal) => Transform(b,false,horizontal);
    public static BoardShape InsertRow(BoardShape b,int index) => Line(b,index,true,true,null);
    public static BoardShape InsertColumn(BoardShape b,int index) => Line(b,index,false,true,null);
    public static BoardShape DeleteRow(BoardShape b,int index,List<string> lost) => Line(b,index,true,false,lost);
    public static BoardShape DeleteColumn(BoardShape b,int index,List<string> lost) => Line(b,index,false,false,lost);
    private static BoardShape Line(BoardShape source,int index,bool row,bool insert,List<string> lost)
    {
        if(!Valid(source)) return null;
        int size=row?source.Height:source.Width;
        if(index<1 || index>(insert?size-1:size-2) || (insert?size>=20:size<=5)) return null;
        var b=source.Clone(); int delta=insert?1:-1;
        if(row) b.Height+=delta; else b.Width+=delta;
        var rows=new string[b.Height];
        for(int y=0;y<b.Height;y++)
        {
            var cells=new char[b.Width];
            for(int x=0;x<b.Width;x++)
            {
                int pos=row?y:x;
                if(insert && pos==index) cells[x]=(x==0 || y==0 || x==b.Width-1 || y==b.Height-1)?'#':'.';
                else { int old=pos-(pos>=index?delta:0); cells[x]=source.Walls[row?old:y][row?x:old]; }
            }
            rows[y]=new string(cells);
        }
        b.Walls=rows; b=Normalize(b); if(b==null) return null;
        if(!insert && lost!=null) for(int k=0;k<(row?source.Width:source.Height);k++)
        {
            int x=row?k:index,y=row?index:k; char c=source.Walls[y][x];
            string label=c=='s'?"スタート":c=='g'?"ゴール":c>='0' && c<='9'?"回転壁":null;
            if(label!=null) lost.Add($"{label}({x},{y})");
        }
        return b;
    }
    public static long[] Replay(BoardShape b,string moves)
    {
        if(!Valid(b) || moves==null) throw new ArgumentException("盤または手順が不正です");
        var stage=new SolverStage(b.Width,b.Height,b.Walls,b.Arms,b.Douzi);
        var states=new long[moves.Length+1]; states[0]=stage.StartState;
        for(int i=0;i<moves.Length;i++)
        {
            int d="ULDR".IndexOf(moves[i]);
            if(d<0 || !stage.TryStep(states[i],(GearGrid.Solver.Direction)(d*2),out states[i+1])) throw new InvalidOperationException($"{i+1} 手目を進めません");
        }
        return states;
    }
    public static IEnumerable<(int x,int y)> ArmCells(int pivotX,int pivotY,int[] arms8)
    {
        for(int d=0;d<8;d++) for(int k=1;k<=arms8[d];k++) yield return (pivotX+Dx[d]*k,pivotY-Dy[d]*k);
    }
}
