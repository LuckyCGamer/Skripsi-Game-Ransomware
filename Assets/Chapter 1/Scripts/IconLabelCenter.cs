using TMPro;
using UnityEngine;

/// <summary>
/// Menempatkan ikon tombol tepat di kiri teksnya sehingga ikon + teks berada di tengah tombol sebagai satu kelompok.
/// Teks label digeser ke kanan lewat margin (kiri - kanan = lebar ikon + jarak); komponen ini lalu menaruh ikon
/// di samping tepi kiri teks yang benar-benar tergambar, jadi tetap pas walau teks berubah atau memakai auto size.
/// </summary>
public class IconLabelCenter : MonoBehaviour
{
    public RectTransform icon;
    public TMP_Text label;
    [Tooltip("Jarak antara ikon dan teks")]
    public float gap = 4f;
    [Tooltip("Geser vertikal ikon dari tengah teks yang tergambar")]
    public float iconOffsetY = 0f;
    [Tooltip("Ruang kosong di kanan tombol (mis. untuk tanda notifikasi); ikon + teks ditengahkan di sisa ruang")]
    public float reserveRight = 0f;

    float baseSide = -1f;

    void Reset()
    {
        icon = transform.Find("icon") as RectTransform;
        label = GetComponentInChildren<TMP_Text>(true);
    }

    void OnEnable() => Apply();
    void LateUpdate() => Apply();

    /// <summary>Atur margin label dan posisi ikon. Aman dipanggil dari editor.</summary>
    public void Apply()
    {
        if (!icon || !label || !icon.gameObject.activeSelf) return;
        var self = (RectTransform)transform;
        float iconW = icon.rect.width;

        // Geser teks ke kanan setengah lebar (ikon + jarak) agar kelompoknya simetris.
        var m = label.margin;
        if (baseSide < 0f) baseSide = Mathf.Min(m.x, m.z - reserveRight);
        float side = Application.isPlaying ? baseSide : Mathf.Min(m.x, m.z);
        var wanted = new Vector4(side + iconW + gap, m.y, side + reserveRight, m.w);
        if ((wanted - m).sqrMagnitude > 0.0001f) label.margin = wanted;

        var bounds = label.textBounds;
        if (string.IsNullOrEmpty(label.text) || bounds.size.x <= 0f) return;

        // Tepi kiri dan tengah vertikal teks yang tergambar, dalam koordinat tombol.
        Vector3 world = label.rectTransform.TransformPoint(new Vector3(bounds.min.x, bounds.center.y));
        Vector2 local = self.InverseTransformPoint(world);
        float x = local.x - self.rect.center.x - gap - iconW * 0.5f;

        var half = new Vector2(0.5f, 0.5f);
        if (icon.anchorMin != half || icon.anchorMax != half) { icon.anchorMin = icon.anchorMax = half; }
        float y = local.y - self.rect.center.y + iconOffsetY; // sejajar dengan tengah huruf
        var pos = new Vector2(Mathf.Round(x), Mathf.Round(y));
        if ((icon.anchoredPosition - pos).sqrMagnitude > 0.0001f) icon.anchoredPosition = pos;
    }
}
