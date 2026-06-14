using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class StageSelectUI : MonoBehaviour
{
    public static StageSelectUI stageSelectUI;
    public ChaptersDatabase chaptersDatabase;

    public GameObject stageButtonPrefab;
    public GameObject clearedStageButtonPrefab;
    public Transform gridParent;
    [SerializeField] private GameObject nextChapterButton;
    [SerializeField] private GameObject prevChapterButton;
    [SerializeField] private Text chapterText;

    private int currentChapter;
    private List<GameObject> stageButtons = new List<GameObject>();

    private GameObject lastSelected;
    private int selectionChangedFrame = -1;


    void Awake()
    {
        stageSelectUI = this;
        nextChapterButton.GetComponent<Button>().onClick.AddListener(NextChapter);
        prevChapterButton.GetComponent<Button>().onClick.AddListener(PrevChapter);
    }

    void Start()
    {
        int chapter = GameSession.Instance != null ? GameSession.Instance.chapterIndex : 0;

        OpenChapter(chapter);
    }

    void Update()
    {
        // セレクタのnext上かつ右入力で、次チャプターに移動する
        // セレクタのprev上かつ左入力で、前チャプターに移動する
        DetectSelectionChange();
        MoveChapterWithSelector();
    }

    public void OpenChapter(int chapterIndex)
    {
        currentChapter = chapterIndex;

        foreach (GameObject button in stageButtons)
        {
            Destroy(button);
        }
        stageButtons.Clear();
        
        UIButtonUpdate();

        StagesDatabase chapter = chaptersDatabase.GetChapter(chapterIndex);

        // chapterText.text = "Chapter " + (chapterIndex + 1).ToString() + " : " + chapter.chapterName;
        chapterText.text = (chapterIndex + 1).ToString() + ". " + chapter.chapterName;

        for (int i = 0; i < chapter.StageCount(); i++)
        {
            int stageIndex = i;

            GameObject obj;
            if (SaveData.IsCleared(chapterIndex, stageIndex))
            {
                obj = Instantiate(clearedStageButtonPrefab, gridParent);
            }
            else
            {
                obj = Instantiate(stageButtonPrefab, gridParent);
            }

            var btn = obj.GetComponent<Button>();
            var text = obj.GetComponentInChildren<TMPro.TextMeshProUGUI>();

            text.text = (i + 1).ToString();

            btn.onClick.AddListener(() =>
            {
                GameSession.Instance.stageIndex = stageIndex;
                GameSession.Instance.chapterIndex = currentChapter;

                UnityEngine.SceneManagement.SceneManager.LoadScene("MazeScene");
            });

            stageButtons.Add(obj);
        }

        updateSelector(currentChapter);
        updateNavigationConnections();
    }

    public void NextChapter()
    {
        if (currentChapter >= chaptersDatabase.ChapterCount() - 1)
        {
            return;
        }
        OpenChapter(currentChapter + 1);
    }

    public void PrevChapter()
    {
        if (currentChapter <= 0)
        {
            return;
        }
        OpenChapter(currentChapter - 1);
    }

    public void UIButtonUpdate()
    {
        if (currentChapter == 0)
        {
            prevChapterButton.SetActive(false);
        }
        else
        {
            prevChapterButton.SetActive(true);
        }

        if (currentChapter == chaptersDatabase.ChapterCount() - 1)
        {
            nextChapterButton.SetActive(false);
        }
        else
        {
            nextChapterButton.SetActive(true);
        }
    }


    void updateSelector(int chapterIndex)
    {
        var pchapterIndex = GameSession.Instance != null ? GameSession.Instance.chapterIndex : 0;
        var pstageIndex   = GameSession.Instance != null ? GameSession.Instance.stageIndex  : 0;

        // nextとprevにセレクタが当たっている時は更新させない
        // 例外として、1ページ目のprevの場合はnextに、最終ページのnextの場合はprevに移動
        var currentSelected = EventSystem.current.currentSelectedGameObject;
        if (currentSelected == nextChapterButton)
        {
            if (chapterIndex == chaptersDatabase.ChapterCount() - 1)
            {
                EventSystem.current.SetSelectedGameObject(prevChapterButton);
            }
            return;
        }
        if (currentSelected == prevChapterButton)
        {
            if (chapterIndex == 0)
            {
                EventSystem.current.SetSelectedGameObject(nextChapterButton);
            }
            return;
        }
        // ステージボタンにセレクタを移動させる
        // セレクタの位置は、前回選択したステージにする
        // ただし、前回選択したステージが現在のページにない場合は、最初のステージにする
        for (int i = 0; i < stageButtons.Count; i++)
        {
            var obj = stageButtons[i];
            if (i == 0)
            {
                EventSystem.current.SetSelectedGameObject(obj);
            }
            if (i == pstageIndex && chapterIndex == pchapterIndex)
            {
                EventSystem.current.SetSelectedGameObject(obj);
            }
        }
    }

    private void updateNavigationConnections()
    {
        // prevとnextのナビゲーションを更新する
        // prevの右はnext、下はステージボタンの1つ目
        // nextの左はprev、下はステージボタンの1行目の最後

        var prevNav = new Navigation { mode = Navigation.Mode.Explicit };
        var nextNav = new Navigation { mode = Navigation.Mode.Explicit };

        if (stageButtons.Count > 0)
        {
            prevNav.selectOnRight = nextChapterButton.GetComponent<Button>();
            prevNav.selectOnDown = stageButtons[0].GetComponent<Button>();
            prevChapterButton.GetComponent<Button>().navigation = prevNav;

            nextNav.selectOnLeft = prevChapterButton.GetComponent<Button>();
            nextNav.selectOnDown = stageButtons[Mathf.Min(stageButtons.Count - 1, 4)].GetComponent<Button>();
            nextChapterButton.GetComponent<Button>().navigation = nextNav;
        }
    }

    
    private void DetectSelectionChange()
    {
        var current = EventSystem.current.currentSelectedGameObject;

        if (current != lastSelected)
        {
            lastSelected = current;
            selectionChangedFrame = Time.frameCount;
        }
    }
    
    private void MoveChapterWithSelector()
    {
        // 選択変更された直後のフレームは入力を無視する
        if (Time.frameCount == selectionChangedFrame)
        {
            return;
        }
        
        // セレクタのnext上かつ右入力で、次チャプターに移動する
        // セレクタのprev上かつ左入力で、前チャプターに移動する
        var currentSelected = EventSystem.current.currentSelectedGameObject;
        if (currentSelected == nextChapterButton && currentChapter != chaptersDatabase.ChapterCount() - 1)
        {
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            {
                OpenChapter(currentChapter + 1);
            }
        }
        else if (currentSelected == prevChapterButton && currentChapter != 0)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            {
                OpenChapter(currentChapter - 1);
            }
        }
    } 

    // デバッグ用
    // 全てのステージのクリア状態をリセットする
    [ContextMenu("Clear All")]
    public void ClearAll()
    {
        SaveData.ClearAll();
    }
}