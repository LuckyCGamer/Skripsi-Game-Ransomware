using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Pembuat elemen antarmuka sederhana dari kode, memakai <see cref="UISkin"/>.</summary>
public static class OverlayUI
{
    /// <summary>Kanvas layar penuh yang bertahan antar-scene, berskala sama dengan UI game (800x450).</summary>
    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform));
        UnityEngine.Object.DontDestroyOnLoad(go);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800, 450);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        return rt;
    }

    public static void Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
    }

    public static Image Dimmer(Transform parent, float alpha = 0.6f)
    {
        var img = Rect("dimmer", parent).gameObject.AddComponent<Image>();
        Stretch(img.rectTransform);
        img.color = new Color(0.02f, 0.03f, 0.08f, alpha);
        return img; // raycastTarget aktif: menahan klik ke UI di belakangnya
    }

    public static Image Window(Transform parent, Vector2 size)
    {
        var skin = UISkin.Get();
        var img = Rect("window", parent).gameObject.AddComponent<Image>();
        img.rectTransform.sizeDelta = size;
        if (skin && skin.window)
        {
            img.sprite = skin.window;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = skin.pixelsPerUnitMultiplier;
        }
        return img;
    }

    public static TextMeshProUGUI Text(Transform parent, string text, float size, Color? color = null,
                                       TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var skin = UISkin.Get();
        var t = Rect("text", parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (skin && skin.font) t.font = skin.font;
        t.text = text;
        t.fontSize = size;
        t.color = color ?? (skin ? skin.textColor : Color.black);
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        return t;
    }

    /// <summary>Jaga teks tombol tetap satu baris; huruf mengecil bila labelnya tidak muat.</summary>
    public static void FitOneLine(TMP_Text t, float minSize = 7f)
    {
        if (!t) return;
        if (!t.enableAutoSizing) t.fontSizeMax = t.fontSize;
        t.fontSizeMin = Mathf.Min(minSize, t.fontSizeMax);
        t.enableAutoSizing = true;
        t.textWrappingMode = TextWrappingModes.NoWrap;
    }

    public static Button Button(Transform parent, string label, Action onClick, float fontSize = 16f)
    {
        var skin = UISkin.Get();
        var rt = Rect("button", parent);
        var img = rt.gameObject.AddComponent<Image>();
        if (skin && skin.button)
        {
            img.sprite = skin.button;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = skin.pixelsPerUnitMultiplier;
        }
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var colors = b.colors;
        if (skin) colors.highlightedColor = colors.selectedColor = skin.highlightColor;
        colors.fadeDuration = 0.05f;
        b.colors = colors;
        b.onClick.AddListener(() => onClick?.Invoke());
        var t = Text(rt, label, fontSize);
        Stretch(t.rectTransform, 2f);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        rt.gameObject.AddComponent<ButtonTween>();
        return b;
    }

    /// <summary>Tumpukan vertikal (anak diatur dari atas ke bawah).</summary>
    public static RectTransform Column(Transform parent, float spacing, RectOffset padding = null)
    {
        var rt = Rect("column", parent);
        var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.padding = padding ?? new RectOffset();
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return rt;
    }

    public static LayoutElement Size(Component c, float height, float width = -1f)
    {
        var le = c.GetComponent<LayoutElement>();
        if (!le) le = c.gameObject.AddComponent<LayoutElement>();
        le.preferredHeight = le.minHeight = height;
        if (width > 0) le.preferredWidth = width;
        return le;
    }
}

/// <summary>
/// Penghenti waktu bersama: selama ada yang menahan (menu jeda, kartu pembuka), Time.timeScale = 0,
/// jadi jam Chapter 3 dan gerakan di Lobby ikut berhenti.
/// </summary>
public static class TimeGate
{
    static int holds;
    public static bool Held => holds > 0;
    public static void Hold() { holds++; Time.timeScale = 0f; }
    public static void Release()
    {
        holds = Mathf.Max(0, holds - 1);
        if (holds == 0) Time.timeScale = 1f;
    }
    public static void Reset() { holds = 0; Time.timeScale = 1f; }

    // Domain Reload mati: tanpa ini, menghentikan Play saat menu/kartu terbuka membuat waktu beku di sesi berikutnya.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => Reset();
}
