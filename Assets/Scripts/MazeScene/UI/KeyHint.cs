using UnityEngine;
using UnityEngine.EventSystems;

public class KeyHint : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private RectTransform hint;

    public void Setup(string key, HudStyle style)
    {
        Color color = style.TextColor;
        color.a = GameConfig.GuideAlpha;
        float width = key.Length == 1 ? GameConfig.GuideKeySize : GameConfig.GuideEscWidth;
        int fontSize = key.Length == 1 ? GameConfig.GuideFontSize : GameConfig.GuideEscFontSize;
        hint = HudFactory.CreateKey(transform, key, width, fontSize, color, style);
        hint.anchorMin = hint.anchorMax = new Vector2(0, 0.5f);
        hint.pivot = new Vector2(1, 0.5f);
        hint.anchoredPosition = new Vector2(-GameConfig.HudButtonGap, 0);
        hint.gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (eventData.pointerId < 0 && hint != null) hint.gameObject.SetActive(true);
    }

    public void OnPointerExit(PointerEventData eventData) => Hide();
    private void OnDisable() => Hide();

    private void Hide()
    {
        if (hint != null) hint.gameObject.SetActive(false);
    }
}
