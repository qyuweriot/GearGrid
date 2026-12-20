using System;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class ClearMenuController : MonoBehaviour
{
    [SerializeField] private GameObject clearMenu;
    [SerializeField] private Text clearText;
    [SerializeField] private Button button;
    private CanvasGroup group;
    private Vector3 baseScale;
    private Sequence reveal;

    private void EnsureVisuals()
    {
        if (group != null) return;
        // Unity の「無い部品」は ?? では null と見なされないので、== null で確かめる
        group = clearMenu.GetComponent<CanvasGroup>();
        if (group == null) group = clearMenu.AddComponent<CanvasGroup>();
        baseScale = clearMenu.transform.localScale;
    }

    public void Init(Action onNextStage)
    {
        SetActive(false);
        button.onClick.RemoveAllListeners();
        // 決定音は NextStage にまとめ、キーとクリックで二重再生しない。
        button.onClick.AddListener(() => onNextStage());
    }

    public void SetActiveClearMenu(int chapterIndex, int stageIndex)
    {
        EnsureVisuals();
        ResetVisuals();
        clearMenu.SetActive(true);
        clearText.text = (chapterIndex + 1) + "-" + (stageIndex + 1) + " Clear!";
        // 透明な待機中も、既存のボタンは操作できる。
        group.interactable = group.blocksRaycasts = true;
        group.alpha = 0;
        clearMenu.transform.localScale = baseScale * GameConfig.ClearPanelScale;
        reveal = DOTween.Sequence().SetLink(clearMenu, LinkBehaviour.KillOnDisable)
            .AppendInterval(GameConfig.ClearPanelDelay)
            .Append(clearMenu.transform.DOScale(baseScale, GameConfig.ClearPanelDuration).SetEase(Ease.OutBack))
            .Join(group.DOFade(1, GameConfig.ClearPanelDuration));
    }

    private void ResetVisuals()
    {
        reveal?.Kill();
        reveal = null;
        if (group == null) return;
        group.alpha = 1;
        clearMenu.transform.localScale = baseScale;
    }

    public void SetActive(bool isActive)
    {
        EnsureVisuals();
        ResetVisuals();
        clearMenu.SetActive(isActive);
    }
    private void OnDisable() => ResetVisuals();
}
