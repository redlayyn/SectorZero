using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Помощники для интерфейса, который создаётся кодом во время игры:
// всплывающие окна, кнопки, надписи. Окна и кнопки копируют оформление уже существующих,
// поэтому выглядят так же, как твои спрайты из SectorZeroSprites.
public static class UiKit
{
    static TMP_FontAsset cyrillicFont;
    static bool cyrillicTried;

    // Удалось ли найти системный шрифт с кириллицей
    public static bool HasCyrillic { get { return cyrillicFont != null; } }

    // Шрифт с русскими буквами из системы (Arial на Windows). Если не нашёлся, вернёт fallback.
    public static TMP_FontAsset CyrillicFont(TMP_FontAsset fallback)
    {
        if (!cyrillicTried)
        {
            cyrillicTried = true;

            string[] families = { "Arial", "Segoe UI", "Tahoma", "Calibri" };
            foreach (string family in families)
            {
                try
                {
                    TMP_FontAsset asset = TMP_FontAsset.CreateFontAsset(family, "Regular");
                    if (asset != null)
                    {
                        cyrillicFont = asset;
                        break;
                    }
                }
                catch (System.Exception)
                {
                    // этот шрифт не подошёл, пробуем следующий
                }
            }
        }

        return (cyrillicFont != null) ? cyrillicFont : fallback;
    }

    public static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // Якорь и pivot совпадают, позиция считается от якоря
    public static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static TextMeshProUGUI Text(Transform parent, TMP_FontAsset font, string text, float fontSize,
                                       Color color, TextAlignmentOptions alignment)
    {
        RectTransform rt = NewRect("Text", parent);
        TextMeshProUGUI label = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = alignment;
        label.raycastTarget = false;
        return label;
    }

    // Окно по центру экрана. Картинку и цвет берёт у образца (style), если он есть
    public static RectTransform Panel(Transform parent, Image style, Vector2 size)
    {
        RectTransform rt = NewRect("Panel", parent);
        Place(rt, new Vector2(0.5f, 0.5f), Vector2.zero, size);

        Image image = rt.gameObject.AddComponent<Image>();
        if (style != null)
        {
            image.sprite = style.sprite;
            image.type = style.type;
            image.color = style.color;
        }
        else
        {
            image.color = new Color(0.05f, 0.07f, 0.15f, 0.95f);
        }
        return rt;
    }

    // Кнопка: копия образца (style), чтобы выглядела так же. Если образца нет, рисуется простая кнопка.
    public static Button MakeButton(Transform parent, Button style, TMP_FontAsset font, string label,
                                    Vector2 size, UnityAction onClick, bool keepLayout = false)
    {
        GameObject go;
        Button button;

        if (style != null)
        {
            go = Object.Instantiate(style.gameObject, parent);
            go.name = "Button";
            go.SetActive(true);
            button = go.GetComponent<Button>();

            // Действия, заданные в редакторе у образца, отключаем: иначе клик сделает то же, что и образец
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
            }
            button.onClick.RemoveAllListeners();

            TMP_Text text = go.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = label;
        }
        else
        {
            go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button), typeof(ButtonFx));
            go.transform.SetParent(parent, false);

            Image image = go.GetComponent<Image>();
            image.color = new Color(0.8f, 0.9f, 1f, 1f);

            button = go.GetComponent<Button>();
            button.targetGraphic = image;

            TextMeshProUGUI text = Text(go.transform, font, label, 36f, new Color(0.05f, 0.05f, 0.15f), TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
        }

        RectTransform rt = (RectTransform)go.transform;
        if (!keepLayout)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
        }
        rt.localScale = Vector3.one;

        if (onClick != null) button.onClick.AddListener(onClick);
        return button;
    }
}
