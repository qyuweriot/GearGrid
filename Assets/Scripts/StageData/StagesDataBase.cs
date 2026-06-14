using UnityEngine;

[CreateAssetMenu(menuName = "Stage/StagesDatabase")]
public class StagesDatabase : ScriptableObject
{
    public string chapterName;
    public StageData[] stages;

    public StageData GetStage(int index)
    {
        if (index < 0 || index >= stages.Length)
        {
            Debug.LogError("Stage index out of range");
            return null;
        }

        return stages[index];
    }

    public int StageCount()
    {
        return stages.Length;
    }
}