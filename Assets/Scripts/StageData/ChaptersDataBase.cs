using UnityEngine;

[CreateAssetMenu(menuName = "Stage/ChaptersDatabase")]
public class ChaptersDatabase : ScriptableObject
{
    public StagesDatabase[] chapters;

    public StagesDatabase GetChapter(int index)
    {
        if (index < 0 || index >= chapters.Length)
        {
            Debug.LogError("Chapter index out of range");
            return null;
        }

        return chapters[index];
    }

    public int ChapterCount()
    {
        return chapters.Length;
    }
}