using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class HudStyle
{
    public Font Font;
    public Color TextColor = new Color(0.196f, 0.196f, 0.196f);
    public Sprite ButtonSprite;
    public Image.Type ButtonType;
    public ColorBlock ButtonColors = ColorBlock.defaultColorBlock;
    public Color ButtonColor = Color.gray;

    public HudStyle(Canvas canvas)
    {
        foreach (Text existing in canvas.GetComponentsInChildren<Text>(true))
        {
            if (existing.font == null) continue;
            Font = existing.font;
            TextColor = existing.color;
            break;
        }
        Button button = canvas.GetComponentInChildren<Button>(true);
        if (button == null) return;
        ButtonColors = button.colors;
        if (button.targetGraphic != null) ButtonColor = button.targetGraphic.color;
        if (button.targetGraphic is Image image)
        {
            ButtonSprite = image.sprite;
            ButtonType = image.type;
        }
    }
}

public static class HudFactory
{
    public static RectTransform CreateKey(Transform parent, string label, float width, int fontSize, Color color, HudStyle style)
    {
        Image fill = CreateImage(label, parent, UiIcons.KeyFill, Color.white);
        fill.type = Image.Type.Sliced;
        fill.pixelsPerUnitMultiplier = GameConfig.GuideKeyFrameScale;
        fill.rectTransform.sizeDelta = new Vector2(width, GameConfig.GuideKeySize);
        Image frame = CreateImage("Frame", fill.transform, UiIcons.KeyFrame, color);
        frame.type = Image.Type.Sliced;
        frame.pixelsPerUnitMultiplier = GameConfig.GuideKeyFrameScale;
        frame.rectTransform.anchorMin = Vector2.zero;
        frame.rectTransform.anchorMax = Vector2.one;
        frame.rectTransform.offsetMin = frame.rectTransform.offsetMax = Vector2.zero;
        Text text = CreateText("Label", fill.transform, style.Font, color);
        text.text = label;
        text.fontSize = fontSize;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        return fill.rectTransform;
    }

    public static Button CreateButton(Transform parent, string name, Sprite icon, UnityAction onClick, HudStyle style)
    {
        Image image = CreateImage(name, parent, style.ButtonSprite, style.ButtonColor);
        image.type = style.ButtonType;
        image.raycastTarget = true;
        image.rectTransform.sizeDelta = Vector2.one * GameConfig.HudButtonSize;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.colors = style.ButtonColors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() =>
        {
            onClick();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        });
        if (icon != null)
        {
            Image child = CreateImage("Icon", image.transform, icon, style.TextColor);
            child.rectTransform.sizeDelta = Vector2.one * GameConfig.HudButtonSize * GameConfig.HudIconRatio;
        }
        return button;
    }

    public static Text CreateText(string name, Transform parent, Font font, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        Text text = obj.GetComponent<Text>();
        text.font = font;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }

    public static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
