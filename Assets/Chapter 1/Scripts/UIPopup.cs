using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Jendela pop-up serbaguna: penyajian masalah, petunjuk, kesimpulan, dan ringkasan skor.
/// </summary>
public class UIPopup : MonoBehaviour
{
    [SerializeField] GameObject root;
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text bodyText;
    [SerializeField] Transform optionContainer;
    [SerializeField] Button optionTemplate;
    [SerializeField] Button primaryButton;
    [SerializeField] TMP_Text primaryLabel;

    readonly List<Button> spawned = new List<Button>();

    public bool IsOpen => root.activeSelf;

    void Awake()
    {
        optionTemplate.gameObject.SetActive(false);
        root.SetActive(false);
    }

    public void Show(string title, string body, string primary, Action onPrimary,
                     IList<KeyValuePair<string, Action>> options = null)
    {
        titleText.text = title;
        bodyText.text = body;

        // Tombol opsi dipakai ulang (bukan di-Destroy) supaya Inspector tidak menunjuk objek yang sudah hilang.
        int count = options?.Count ?? 0;
        while (spawned.Count < count)
            spawned.Add(Instantiate(optionTemplate, optionContainer));
        for (int i = 0; i < spawned.Count; i++)
        {
            var b = spawned[i];
            bool used = i < count;
            b.gameObject.SetActive(used);
            b.onClick.RemoveAllListeners();
            if (!used) continue;
            var opt = options[i];
            b.GetComponentInChildren<TMP_Text>().text = opt.Key;
            var cb = opt.Value;
            b.onClick.AddListener(() => { Hide(); cb?.Invoke(); });
        }
        optionContainer.gameObject.SetActive(count > 0);

        primaryButton.gameObject.SetActive(!string.IsNullOrEmpty(primary));
        primaryLabel.text = primary;
        primaryButton.onClick.RemoveAllListeners();
        primaryButton.onClick.AddListener(() => { Hide(); onPrimary?.Invoke(); });

        root.SetActive(true);
        root.transform.SetAsLastSibling();
        FitWindow(count, primaryButton.gameObject.activeSelf);
        UITween.PopIn(root);
        Sfx.Play(Sfx.PopupOpen);
    }

    // Ukuran jendela mengikuti isi: pesan pendek memakai jendela kecil, teks panjang memakai ukuran penuh dari prefab.
    const float CompactWidth = 470f;
    const float CompactBodyHeight = 120f;
    RectTransform window;
    Vector2 maxAnchor;
    TextAlignmentOptions bodyAlignment;

    void FitWindow(int options, bool hasPrimary)
    {
        if (!window)
        {
            window = (RectTransform)titleText.transform.parent;
            maxAnchor = window.anchorMax - window.anchorMin;
            bodyAlignment = bodyText.alignment;
            window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
            window.anchoredPosition = Vector2.zero;
        }
        var layout = window.GetComponent<VerticalLayoutGroup>();
        Vector2 max = Vector2.Scale(((RectTransform)window.parent).rect.size, maxAnchor);
        float padding = layout.padding.horizontal;
        float BodyHeight(float w) => bodyText.GetPreferredValues(bodyText.text, w - padding, 10000f).y;

        // Jendela sempit hanya jika judul, isi dan label tombol muat dengan nyaman.
        float widest = titleText.GetPreferredValues(titleText.text).x;
        for (int i = 0; i < options; i++)
            widest = Mathf.Max(widest, spawned[i].GetComponentInChildren<TMP_Text>().GetPreferredValues().x + 24f);
        bool compact = widest <= CompactWidth - padding && BodyHeight(CompactWidth) <= CompactBodyHeight;
        float width = compact ? Mathf.Min(CompactWidth, max.x) : max.x;

        float body = Mathf.Ceil(BodyHeight(width)) + 10f;
        float height = layout.padding.vertical + LayoutHeight(titleText) + layout.spacing + body;
        if (options > 0)
        {
            float gap = optionContainer.GetComponent<VerticalLayoutGroup>().spacing;
            height += layout.spacing + options * LayoutHeight(optionTemplate) + (options - 1) * gap;
        }
        if (hasPrimary) height += layout.spacing + LayoutHeight(primaryButton);

        bodyText.GetComponent<LayoutElement>().minHeight = Mathf.Min(body, 60f);
        // Pertanyaan satu paragraf pendek dibaca lebih enak di tengah.
        bool centered = compact && bodyText.text.IndexOf('\n') < 0;
        bodyText.alignment = centered ? TextAlignmentOptions.Center : bodyAlignment;
        window.sizeDelta = new Vector2(width, Mathf.Min(height, max.y));
    }

    static float LayoutHeight(Component c) => c.GetComponent<LayoutElement>().preferredHeight;

    public void Hide()
    {
        if (root.activeSelf) Sfx.Play(Sfx.PopupClose);
        root.SetActive(false);
    }
}
