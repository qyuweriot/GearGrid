using UnityEngine;

public static class SaveData
{
    private static string GetKey(int chapterIndex, int stageIndex)
    {
        return $"Chapter{chapterIndex}_Stage{stageIndex}";
    }

    public static void AddClear(int chapterIndex, int stageIndex)
    {
        PlayerPrefs.SetInt(GetKey(chapterIndex, stageIndex), 1);
    }

    public static bool IsCleared(int chapterIndex, int stageIndex)
    {
        return PlayerPrefs.GetInt(GetKey(chapterIndex, stageIndex), 0) == 1;
    }

    public static void ClearAll()
    {
        PlayerPrefs.DeleteAll();
    }
}