// MenuUI.cs
//
// Small helper library that builds menu UI (canvas, panels, text, buttons,
// sliders and the shared Settings panel) from code. Used by MainMenu and
// PauseMenu so both look the same and nothing has to be wired up by hand.

using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class MenuUI
{
    public static readonly Color Accent = new Color(0.3f, 0.9f, 1f);
    public static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.09f, 0.92f);

    private static readonly Color ButtonNormal = new Color(0.16f, 0.18f, 0.24f);
    private static readonly Color ButtonHover = new Color(0.22f, 0.52f, 0.62f);
    private static readonly Color ButtonPressed = new Color(0.16f, 0.40f, 0.50f);

    private static Font font;

    public static Font Font
    {
        get
        {
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return font;
        }
    }

    /// <summary>Buttons and sliders need an EventSystem in the scene to receive clicks.</summary>
    public static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
    }

    public static RectTransform CreateCanvas(Transform parent, string name, int sortingOrder)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return go.GetComponent<RectTransform>();
    }

    /// <summary>A centered panel of the given size, or full-screen when size is zero.</summary>
    public static RectTransform CreatePanel(RectTransform parent, string name, Color color, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);

        if (size == Vector2.zero)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
        }
        else
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
        }

        Image image = go.GetComponent<Image>();
        image.color = color;
        return rect;
    }

    /// <summary>An invisible full-size container, handy for showing/hiding a group.</summary>
    public static RectTransform CreateGroup(RectTransform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        return rect;
    }

    public static Text CreateText(RectTransform parent, string name, string content, int size, Vector2 position,
        Vector2 boxSize, TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = boxSize;

        Text text = go.GetComponent<Text>();
        text.font = Font;
        text.text = content;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    public static Button CreateButton(RectTransform parent, string label, Vector2 position, Action onClick, float width = 380f)
    {
        GameObject go = new GameObject("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(width, 64f);

        Image image = go.GetComponent<Image>();
        image.color = Color.white; // tinted by the button's ColorBlock below

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.normalColor = ButtonNormal;
        colors.highlightedColor = ButtonHover;
        colors.pressedColor = ButtonPressed;
        colors.selectedColor = ButtonNormal; // don't stay highlighted after a click
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(() =>
        {
            Sfx.PlayUI(SfxLibrary.UiClick);
            onClick();
        });

        CreateText(rect, "Label", label, 30, Vector2.zero, new Vector2(width, 64f), TextAnchor.MiddleCenter, FontStyle.Bold);
        return button;
    }

    /// <summary>A labelled horizontal slider with a live value readout.</summary>
    public static Slider CreateSlider(RectTransform parent, string label, Vector2 position, float min, float max,
        float value, Func<float, string> format, Action<float> onChanged)
    {
        CreateText(parent, label + "_Label", label, 26, position + new Vector2(-150f, 22f), new Vector2(400f, 36f), TextAnchor.MiddleLeft);
        Text valueText = CreateText(parent, label + "_Value", format(value), 26, position + new Vector2(150f, 22f),
            new Vector2(300f, 36f), TextAnchor.MiddleRight, FontStyle.Bold);
        valueText.color = Accent;

        GameObject root = new GameObject(label + "_Slider", typeof(RectTransform), typeof(Slider));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position + new Vector2(0f, -14f);
        rect.sizeDelta = new Vector2(600f, 22f);

        Image background = CreateStretchImage(rect, "Background", new Color(1f, 1f, 1f, 0.12f), Vector2.zero);

        RectTransform fillArea = CreateStretchRect(rect, "Fill Area", new Vector2(-20f, 0f));
        Image fill = CreateStretchImage(fillArea, "Fill", Accent, Vector2.zero);

        RectTransform handleArea = CreateStretchRect(rect, "Handle Slide Area", new Vector2(-20f, 0f));
        Image handle = CreateStretchImage(handleArea, "Handle", Color.white, new Vector2(20f, 14f));
        handle.raycastTarget = true;
        background.raycastTarget = true;

        Slider slider = root.GetComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        slider.onValueChanged.AddListener(v =>
        {
            valueText.text = format(v);
            onChanged(v);
        });
        return slider;
    }

    /// <summary>The Settings panel shared by the main menu and the pause menu.</summary>
    public static RectTransform CreateSettingsPanel(RectTransform parent, Action onBack)
    {
        RectTransform panel = CreatePanel(parent, "SettingsPanel", PanelColor, new Vector2(800f, 620f));
        CreateText(panel, "Title", "SETTINGS", 56, new Vector2(0f, 240f), new Vector2(700f, 80f), TextAnchor.MiddleCenter, FontStyle.Bold).color = Accent;

        CreateSlider(panel, "Mouse sensitivity", new Vector2(0f, 120f),
            GameSettings.MinSensitivity, GameSettings.MaxSensitivity, GameSettings.MouseSensitivity,
            v => $"x{v:0.00}", v => GameSettings.MouseSensitivity = v);

        CreateSlider(panel, "Field of view", new Vector2(0f, 20f),
            GameSettings.MinFov, GameSettings.MaxFov, GameSettings.FieldOfView,
            v => $"{v:0}°", v => GameSettings.FieldOfView = v);

        CreateSlider(panel, "Volume", new Vector2(0f, -80f),
            0f, 1f, GameSettings.MasterVolume,
            v => $"{v * 100f:0}%", v => GameSettings.MasterVolume = v);

        CreateButton(panel, "BACK", new Vector2(0f, -220f), () =>
        {
            GameSettings.Save();
            onBack();
        });
        return panel;
    }

    private static RectTransform CreateStretchRect(RectTransform parent, string name, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = sizeDelta;
        return rect;
    }

    private static Image CreateStretchImage(RectTransform parent, string name, Color color, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = sizeDelta;

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
