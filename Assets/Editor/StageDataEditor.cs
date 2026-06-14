using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

[CustomEditor(typeof(StageData))]
public class StageDataEditor : Editor
{
    StageData stage;

    char selectedTile = '.';

    const int CELL_SIZE = 25;

    void OnEnable()
    {
        stage = (StageData)target;

        if (stage.walls == null || stage.walls.Length == 0)
        {
            stage.Init();
        }

        if (stage.kaitenWalls == null)
        {
            stage.kaitenWalls = new List<KaitenWallData>();
        }
    }

    public override void OnInspectorGUI()
    {
        stage = (StageData)target;

        DrawStageSettings();

        GUILayout.Space(10);

        DrawTilePalette();

        GUILayout.Space(10);

        DrawGrid();

        GUILayout.Space(10);

        DrawKaitenWallsInspector();

        GUILayout.Space(10);

        if (GUILayout.Button("Init Stage"))
        {
            stage.Init();
            EditorUtility.SetDirty(stage);
        }
    }

    void DrawStageSettings()
    {
        EditorGUI.BeginChangeCheck();

        // int width = EditorGUILayout.IntField("Width", stage.width);
        // int height = EditorGUILayout.IntField("Height", stage.height);
        int width = EditorGUILayout.DelayedIntField("Width", stage.width);
        int height = EditorGUILayout.DelayedIntField("Height", stage.height);

        if (EditorGUI.EndChangeCheck())
        {
            stage.width = Mathf.Max(1, width);
            stage.height = Mathf.Max(1, height);

            stage.Init();

            EditorUtility.SetDirty(stage);
        }
    }

    void DrawTilePalette()
    {
        GUILayout.Label("Tile Palette", EditorStyles.boldLabel);

        GUILayout.BeginHorizontal();

        DrawTileButton('.');
        DrawTileButton('#');
        DrawTileButton('_');
        DrawTileButton('s');
        DrawTileButton('g');

        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();

        DrawTileButton('0');
        DrawTileButton('1');
        DrawTileButton('2');
        DrawTileButton('3');
        DrawTileButton('4');

        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();

        DrawTileButton('5');
        DrawTileButton('6');
        DrawTileButton('7');
        DrawTileButton('8');
        DrawTileButton('9');

        GUILayout.EndHorizontal();
    }

    void DrawTileButton(char c)
    {
        GUI.backgroundColor = selectedTile == c ? Color.green : Color.white;

        if (GUILayout.Button(c.ToString(), GUILayout.Width(30), GUILayout.Height(30)))
        {
            selectedTile = c;
        }

        GUI.backgroundColor = Color.white;
    }

    void DrawGrid()
    {
        GUILayout.Label("Stage Grid", EditorStyles.boldLabel);

        for (int y = 0; y < stage.height; y++)
        {
            GUILayout.BeginHorizontal();

            for (int x = 0; x < stage.width; x++)
            {
                char tile = stage.walls[y][x];

                Color old = GUI.backgroundColor;

                if (IsPivot(x, y))
                {
                    GUI.backgroundColor = Color.red;
                    if (IsDouziPivot(x, y))
                    {
                        GUI.backgroundColor = Color.magenta;
                    }
                }
                else if (IsArm(x, y))
                {
                    GUI.backgroundColor = Color.yellow;
                }
                else
                {
                    GUI.backgroundColor = GetTileColor(tile);
                }

                string arrow = GetArmArrow(x, y);
                string label;

                if (arrow != null)
                {
                    label = arrow;
                }
                else
                {
                    label = tile.ToString();
                }

                if (GUILayout.Button(label, GUILayout.Width(CELL_SIZE), GUILayout.Height(CELL_SIZE)))
                {
                    SetTile(x, y);
                }

                GUI.backgroundColor = old;
            }

            GUILayout.EndHorizontal();
        }
    }

    void SetTile(int x, int y)
    {
        if (x < 0 || x >= stage.width) return;
        if (y < 0 || y >= stage.height) return;

        char[] row = stage.walls[y].ToCharArray();

        row[x] = selectedTile;

        stage.walls[y] = new string(row);

        EditorUtility.SetDirty(stage);
    }

    Color GetTileColor(char c)
    {
        switch (c)
        {
            case '#':
                return Color.gray;

            case '_':
                return Color.cyan;

            case 's':
            case 'g':
                return Color.green;

            case '0':
            case '1':
            case '2':
            case '3':
            case '4':
            case '5':
            case '6':
            case '7':
            case '8':
            case '9':
                return Color.yellow;

            default:
                return Color.white;
        }
    }

    void DrawKaitenWallsInspector()
    {
        GUILayout.Label("Kaiten Walls", EditorStyles.boldLabel);

        int removeIndex = -1;

        for (int i = 0; i < stage.kaitenWalls.Count; i++)
        {
            GUILayout.BeginVertical("box");

            var kw = stage.kaitenWalls[i];

            if (kw.kaitenwall == null || kw.kaitenwall.Length != 4)
            {
                kw.kaitenwall = new int[4];
            }

            GUILayout.BeginHorizontal();

            kw.num = EditorGUILayout.IntField("Pivot Num", kw.num);
            kw.isDouzi = EditorGUILayout.Toggle("Is Douzi", kw.isDouzi);

            GUILayout.EndHorizontal();


            GUILayout.BeginHorizontal();

            GUILayout.Label("Arms (↑, ←, ↓, →)");
            for (int j = 0; j < 4; j++)
            {
                kw.kaitenwall[j] = EditorGUILayout.IntField(kw.kaitenwall[j]);
            }

            GUILayout.EndHorizontal();

            if (GUILayout.Button("Remove"))
            {
                removeIndex = i;
            }

            GUILayout.EndVertical();
        }

        if (removeIndex >= 0)
        {
            stage.kaitenWalls.RemoveAt(removeIndex);
        }

        if (GUILayout.Button("Add KaitenWall"))
        {
            int nextNum = stage.kaitenWalls.Count;

            stage.kaitenWalls.Add(new KaitenWallData
            {
                num = nextNum,
                isDouzi = false,
                kaitenwall = new int[4]
            });

            EditorUtility.SetDirty(stage);
        }
    }


    bool IsPivot(int x, int y)
    {
        foreach (var kw in stage.kaitenWalls)
        {
            Vector2Int pos = GetPivotPosition(kw.num);
            if (pos.x == x && pos.y == y)
                return true;
        }

        return false;
    }

    bool IsDouziPivot(int x, int y)
    {
        foreach (var kw in stage.kaitenWalls)
        {
            if (!kw.isDouzi) continue;

            Vector2Int pos = GetPivotPosition(kw.num);

            if (pos.x == x && pos.y == y)
                return true;
        }

        return false;
    }

    bool IsArm(int x, int y)
    {
        foreach (var kw in stage.kaitenWalls)
        {
            Vector2Int pivot = GetPivotPosition(kw.num);

            int up = kw.kaitenwall[0];
            int left = kw.kaitenwall[1];
            int down = kw.kaitenwall[2];
            int right = kw.kaitenwall[3];

            // 上
            for (int i = 1; i <= up; i++)
                if (pivot.x == x && pivot.y - i == y)
                    return true;

            // 左
            for (int i = 1; i <= left; i++)
                if (pivot.x - i == x && pivot.y == y)
                    return true;

            // 下
            for (int i = 1; i <= down; i++)
                if (pivot.x == x && pivot.y + i == y)
                    return true;

            // 右
            for (int i = 1; i <= right; i++)
                if (pivot.x + i == x && pivot.y == y)
                    return true;
        }

        return false;
    }

    Vector2Int GetPivotPosition(int num)
    {

        for (int y = 0; y < stage.walls.Length; y++)
        {
            for (int x = 0; x < stage.walls[y].Length; x++)
            {
                if (stage.walls[y][x] == char.Parse(num.ToString()))
                {
                    return new Vector2Int(x, y);
                }
            }
        }

        return new Vector2Int(-1, -1);
    }

    string GetArmArrow(int x, int y)
    {
        foreach (var kw in stage.kaitenWalls)
        {
            Vector2Int pivot = GetPivotPosition(kw.num);

            int up = kw.kaitenwall[0];
            int left = kw.kaitenwall[1];
            int down = kw.kaitenwall[2];
            int right = kw.kaitenwall[3];

            for (int i = 1; i <= up; i++)
                if (pivot.x == x && pivot.y - i == y)
                    return "↑";

            for (int i = 1; i <= left; i++)
                if (pivot.x - i == x && pivot.y == y)
                    return "←";

            for (int i = 1; i <= down; i++)
                if (pivot.x == x && pivot.y + i == y)
                    return "↓";

            for (int i = 1; i <= right; i++)
                if (pivot.x + i == x && pivot.y == y)
                    return "→";
        }

        return null;
    }
}