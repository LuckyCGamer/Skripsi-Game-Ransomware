using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tanda notifikasi merah berisi angka di sisi kanan sebuah tab, agar pemain tahu ada hal penting
/// di tab lain. Dibuat saat permainan berjalan dari tampilan tab itu sendiri (sprite dan font yang sama),
/// jadi tidak perlu disiapkan di scene.
/// </summary>
public class TabBadge : MonoBehaviour
{
    public static readonly Color BadgeColor = new Color32(214, 58, 48, 255);

    TMP_Text countText;
    IconLabelCenter layout;
    int shown = -1;

    /// <summary>Pasang tanda pada sebuah tab (sekali saja; panggilan berikutnya memakai yang sudah ada).</summary>
    public static TabBadge Attach(Button tab)
    {
        var existing = tab.GetComponentInChildren<TabBadge>(true);
        if (existing) return existing;

        var rt = (RectTransform)new GameObject("tab_badge", typeof(RectTransform)).transform;
        rt.SetParent(tab.transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-6f, 0f);
        rt.sizeDelta = new Vector2(18f, 16f);
        rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        // Latar memakai sprite tombol tab supaya bergaya piksel yang sama, diwarnai merah.
        var bg = rt.gameObject.AddComponent<Image>();
        var tabImage = tab.targetGraphic as Image;
        if (tabImage && tabImage.sprite)
        {
            bg.sprite = tabImage.sprite;
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = tabImage.pixelsPerUnitMultiplier;
        }
        bg.color = BadgeColor;
        bg.raycastTarget = false;

        var label = tab.GetComponentInChildren<TMP_Text>(true);
        var textRt = (RectTransform)new GameObject("count", typeof(RectTransform)).transform;
        textRt.SetParent(rt, false);
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = textRt.offsetMax = Vector2.zero;
        var text = textRt.gameObject.AddComponent<TextMeshProUGUI>();
        if (label)
        {
            text.font = label.font;
            text.fontSharedMaterial = label.fontSharedMaterial;
            text.fontSize = label.fontSize * 0.85f;
        }
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;

        var badge = rt.gameObject.AddComponent<TabBadge>();
        badge.countText = text;
        badge.layout = tab.GetComponentInChildren<IconLabelCenter>(true);
        // Teks tab tetap satu baris; saat ruang dipakai tanda, auto size mengecilkan huruf, bukan memecah baris.
        if (badge.layout && badge.layout.label)
        {
            badge.layout.label.textWrappingMode = TextWrappingModes.NoWrap;
            // Beri ruang mengecil cukup jauh agar label panjang (mis. "Backup Protection") tidak masuk ke bawah tanda.
            badge.layout.label.fontSizeMin = Mathf.Min(badge.layout.label.fontSizeMin, 7f);
        }
        rt.gameObject.SetActive(false);
        return badge;
    }

    /// <summary>Tampilkan angka (0 = sembunyikan). Tanda berdenyut setiap kali angkanya bertambah.</summary>
    public void Set(int count)
    {
        if (count == shown) return;
        bool grew = count > Mathf.Max(0, shown);
        shown = count;
        gameObject.SetActive(count > 0);
        // Geser ikon + teks tab ke kiri selama tanda tampil supaya tanda tidak menutupi teks.
        if (layout) layout.reserveRight = count > 0 ? ((RectTransform)transform).rect.width + 4f : 0f;
        if (count <= 0) return;
        countText.text = count > 9 ? "9+" : count.ToString();
        if (grew) UITween.Punch(this, 0.35f, 0.4f);
    }
}
