using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public class ClearMenuController : MonoBehaviour
{
    [SerializeField] private GameObject clearMenu;
    [SerializeField] private Text clearText;
    [SerializeField] private Button button;
    public void Init(Func<Task> onNextStage)
    {
        clearMenu.SetActive(false);
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(async () => await onNextStage());
    }

    public void SetActiveClearMenu(int chapterIndex, int stageIndex)
    {
        clearMenu.SetActive(true);
        clearText.text = (chapterIndex + 1) + "-" + (stageIndex + 1) + " Clear!";
    }

    public void SetActive(bool isActive)
    {
        clearMenu.SetActive(isActive);
    }
}
