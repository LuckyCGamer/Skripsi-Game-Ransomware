using Chapter1;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Halaman pratinjau tautan pendek yang muncul saat pemain membuka bit.ly/kode+ di kolom alamat
/// (prefab ui_link_preview).
/// </summary>
public class LinkPreviewView : MonoBehaviour
{
    public GameObject root;
    public TMP_Text shortLinkText;
    public TMP_Text destinationText;
    public TMP_Text detailText;
    public Button closeButton;

    void Awake()
    {
        closeButton.onClick.AddListener(Hide);
        ApplyWireframeLayout();
    }

    // Tata letak mengikuti Gambar 3.14 (Wireframe Layar Analisis Tautan):
    // jendela menutupi daftar dan isi email; (1) judul + garis pemisah, (2) kolom kode tautan pendek,
    // (3) alamat tujuan asli, (4) detail halaman tepat di bawahnya, (5) tombol Tutup di kanan bawah.
    void ApplyWireframeLayout()
    {
        var rt = (RectTransform)transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(8, 8);
        rt.offsetMax = new Vector2(-8, -8);

        var page = root.transform;
        var layout = page.GetComponent<VerticalLayoutGroup>();
        if (layout)
        {
            layout.padding = new RectOffset(22, 22, 14, 48);
            layout.spacing = 10;
        }

        // (1) garis pemisah di bawah judul
        var header = page.Find("header");
        var divider = new GameObject("divider", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        divider.transform.SetParent(page, false);
        divider.transform.SetSiblingIndex(header ? header.GetSiblingIndex() + 1 : 0);
        divider.GetComponent<Image>().color = new Color(0.72f, 0.73f, 0.78f);
        divider.GetComponent<Image>().raycastTarget = false;
        divider.GetComponent<LayoutElement>().preferredHeight = 2;

        // (2) kolom berbingkai berisi kode tautan pendek
        var box = new GameObject("short_link_box", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(LayoutElement));
        box.transform.SetParent(page, false);
        box.transform.SetSiblingIndex(divider.transform.GetSiblingIndex() + 1);
        var boxImg = box.GetComponent<Image>();
        boxImg.color = new Color(0.97f, 0.97f, 0.98f);
        boxImg.raycastTarget = false;
        var outline = box.GetComponent<Outline>();
        outline.effectColor = new Color(0.42f, 0.43f, 0.5f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
        box.GetComponent<LayoutElement>().preferredHeight = 30;

        var codeRt = shortLinkText.rectTransform;
        codeRt.SetParent(box.transform, false);
        codeRt.anchorMin = Vector2.zero;
        codeRt.anchorMax = Vector2.one;
        codeRt.offsetMin = new Vector2(10, 2);
        codeRt.offsetMax = new Vector2(-10, -2);
        var codeLe = shortLinkText.GetComponent<LayoutElement>();
        if (codeLe) codeLe.ignoreLayout = true;
        shortLinkText.alignment = TextAlignmentOptions.MidlineLeft;
        shortLinkText.fontSize = 13;
        shortLinkText.color = new Color(0.22f, 0.22f, 0.26f);

        // (3) alamat tujuan setinggi isinya, (4) detail langsung di bawahnya dan mengisi sisa ruang
        var destLe = destinationText.GetComponent<LayoutElement>();
        if (destLe) { destLe.preferredHeight = -1; destLe.flexibleHeight = -1; }
        var detailLe = detailText.GetComponent<LayoutElement>();
        if (detailLe) { detailLe.preferredHeight = -1; detailLe.flexibleHeight = 1; }
        detailText.fontSize = 12;
    }

    public void ShowLink(string shortUrl, LinkData link)
    {
        shortLinkText.text = shortUrl;
        destinationText.text =
            "Tautan pendek ini mengarah ke:\n<color=#1a5fd6><b>" + link.shortLinkDestination + "</b></color>";
        string title = string.IsNullOrEmpty(link.shortLinkPageTitle) ? "(tanpa judul)" : link.shortLinkPageTitle;
        detailText.text =
            $"Judul halaman: {title}\n" +
            $"Dibuat: {(string.IsNullOrEmpty(link.shortLinkCreated) ? "-" : link.shortLinkCreated)}    " +
            "Total klik: " + link.shortLinkClicks.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("id-ID"));
        root.SetActive(true);
    }

    public void ShowNotFound(string shortUrl)
    {
        shortLinkText.text = shortUrl;
        destinationText.text = "<b>Tautan tidak ditemukan.</b>";
        detailText.text = "Periksa kembali kode tautan pendek yang kamu ketik.";
        root.SetActive(true);
    }

    public void Hide() => root.SetActive(false);
}
