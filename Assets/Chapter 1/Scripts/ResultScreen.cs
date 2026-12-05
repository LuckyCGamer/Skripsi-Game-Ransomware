using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Layar hasil akhir chapter bergaya skor game, dibagi tiga halaman:
///   Skor  : total besar dengan bintang dan bilah nilai tiap tugas,
///   Benar : keputusan yang tepat,
///   Salah : kesalahan beserta jawaban yang seharusnya.
/// Setiap keputusan ditulis sebagai kartu pendek agar mudah dibaca.
/// </summary>
public class ResultScreen : MonoBehaviour
{
    public class Category
    {
        public string name;
        public int score, max;
    }

    public class Item
    {
        public bool correct;
        public string category; // mis. "Periksa email"
        public string title;    // kalimat pendek, mis. "\"Selamat! Anda Memenangkan iPhone\" dibuang"
        public string detail;   // alasan singkat
    }

    /// <summary>Seluruh isi layar hasil satu chapter.</summary>
    public class Report
    {
        public int total, max = 100;
        public readonly List<Category> categories = new List<Category>();
        public readonly List<Item> items = new List<Item>();
        public int penalty;
        public string penaltyLabel = "Pengurangan";
        /// <summary>Catatan singkat di halaman skor (opsional), mis. kerugian perusahaan.</summary>
        public string note;

        public void Add(bool correct, string category, string title, string detail) =>
            items.Add(new Item { correct = correct, category = category, title = title, detail = detail });

        public void AddCategory(string name, int score, int max) =>
            categories.Add(new Category { name = name, score = score, max = max });
    }

    [SerializeField] GameObject root;
    [SerializeField] TMP_Text titleText;

    [Header("Tab")]
    [SerializeField] Button scoreTab;
    [SerializeField] Button correctTab;
    [SerializeField] Button wrongTab;
    [SerializeField] TMP_Text correctTabLabel;
    [SerializeField] TMP_Text wrongTabLabel;
    [SerializeField] Color tabActiveColor = new Color(0.62f, 0.93f, 0.88f);
    [SerializeField] Color tabInactiveColor = new Color(0.78f, 0.81f, 0.88f);

    [Header("Halaman Skor")]
    [SerializeField] GameObject scorePage;
    [SerializeField] TMP_Text totalText;
    [SerializeField] TMP_Text rankText;
    [SerializeField] Image[] stars;
    [SerializeField] Color starOnColor = Color.white;
    [SerializeField] Color starOffColor = new Color(0.25f, 0.27f, 0.38f, 0.35f);
    [SerializeField] Transform categoryContainer;
    [SerializeField] GameObject categoryTemplate;
    [SerializeField] TMP_Text penaltyText;
    [SerializeField] TMP_Text tallyText;
    [Tooltip("Catatan singkat di bawah skor (opsional)")]
    [SerializeField] TMP_Text noteText;

    [Header("Halaman Benar / Salah")]
    [SerializeField] GameObject listPage;
    [SerializeField] ScrollRect listScroll;
    [SerializeField] Transform itemContainer;
    [SerializeField] GameObject itemTemplate;
    [SerializeField] TMP_Text emptyText;

    [Header("Warna")]
    [SerializeField] Color goodColor = new Color32(46, 139, 87, 255);
    [SerializeField] Color midColor = new Color32(214, 158, 46, 255);
    [SerializeField] Color badColor = new Color32(192, 57, 43, 255);
    [SerializeField] Color correctCardColor = new Color(0.88f, 0.96f, 0.91f);
    [SerializeField] Color wrongCardColor = new Color(0.99f, 0.88f, 0.87f);

    [Header("Animasi")]
    [SerializeField] float countUpSeconds = 1.2f;

    [SerializeField] Button continueButton;
    [SerializeField] TMP_Text continueLabel;
    [Tooltip("Tombol kedua (opsional), mis. \"Selesai\" di Hasil Akhir")]
    [SerializeField] Button secondaryButton;
    [SerializeField] TMP_Text secondaryLabel;

    readonly List<GameObject> categoryRows = new List<GameObject>();
    readonly List<GameObject> itemCards = new List<GameObject>();
    List<Item> items = new List<Item>();
    List<Category> categories = new List<Category>();
    int total, maxScore;
    Coroutine countUp;

    public bool IsOpen => root.activeSelf;

    void Awake()
    {
        categoryTemplate.SetActive(false);
        itemTemplate.SetActive(false);
        root.SetActive(false);
        scoreTab.onClick.AddListener(() => ShowPage(0));
        correctTab.onClick.AddListener(() => ShowPage(1));
        wrongTab.onClick.AddListener(() => ShowPage(2));
    }

    public void Show(string title, Report report, string continueText, Action onContinue)
    {
        Show(title, report.total, report.max, report.categories, report.penalty, report.penaltyLabel,
             report.items, continueText, onContinue);
        if (noteText)
        {
            noteText.gameObject.SetActive(!string.IsNullOrEmpty(report.note));
            noteText.text = report.note;
        }
    }

    public void Show(string title, int total, int maxScore, IList<Category> categories, int penalty, string penaltyLabel,
                     IList<Item> items, string continueText, Action onContinue)
    {
        this.total = total;
        this.maxScore = maxScore;
        this.categories = new List<Category>(categories);
        this.items = new List<Item>(items);
        titleText.text = title;

        int right = 0, wrong = 0;
        foreach (var i in items) { if (i.correct) right++; else wrong++; }
        correctTabLabel.text = $"Benar ({right})";
        wrongTabLabel.text = $"Salah ({wrong})";
        tallyText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(goodColor)}>✓ {right} benar</color>    " +
                         $"<color=#{ColorUtility.ToHtmlStringRGB(badColor)}>✗ {wrong} salah</color>";

        penaltyText.gameObject.SetActive(penalty > 0);
        penaltyText.text = $"{penaltyLabel}: <color=#{ColorUtility.ToHtmlStringRGB(badColor)}>-{penalty}</color>";

        // Baris kategori dipakai ulang supaya Inspector tidak menunjuk objek yang sudah dihapus.
        while (categoryRows.Count < categories.Count)
            categoryRows.Add(Instantiate(categoryTemplate, categoryContainer));
        for (int i = 0; i < categoryRows.Count; i++)
            categoryRows[i].SetActive(i < categories.Count);

        if (noteText) noteText.gameObject.SetActive(false);
        if (secondaryButton) secondaryButton.gameObject.SetActive(false);
        continueLabel.text = continueText;
        continueButton.onClick.RemoveAllListeners();
        continueButton.onClick.AddListener(() => { root.SetActive(false); onContinue?.Invoke(); });

        root.SetActive(true);
        root.transform.SetAsLastSibling();
        ShowPage(0);
    }

    /// <summary>Tampilkan tombol kedua di samping tombol lanjut. Panggil setelah Show.</summary>
    public void SetSecondary(string text, Action onClick)
    {
        if (!secondaryButton) return;
        secondaryButton.gameObject.SetActive(true);
        secondaryLabel.text = text;
        secondaryButton.onClick.RemoveAllListeners();
        secondaryButton.onClick.AddListener(() => onClick?.Invoke());
    }

    void ShowPage(int page)
    {
        scorePage.SetActive(page == 0);
        listPage.SetActive(page != 0);
        scoreTab.targetGraphic.color = page == 0 ? tabActiveColor : tabInactiveColor;
        correctTab.targetGraphic.color = page == 1 ? tabActiveColor : tabInactiveColor;
        wrongTab.targetGraphic.color = page == 2 ? tabActiveColor : tabInactiveColor;

        if (page == 0)
        {
            if (countUp != null) StopCoroutine(countUp);
            countUp = StartCoroutine(CountUp());
        }
        else FillList(page == 1);
    }

    // Skor naik dari 0 dan bilah terisi bersamaan, seperti layar skor pada game.
    IEnumerator CountUp()
    {
        float t = 0f;
        while (true)
        {
            float k = countUpSeconds <= 0f ? 1f : Mathf.Clamp01(t / countUpSeconds);
            float e = 1f - (1f - k) * (1f - k);
            SetScore(e);
            if (k >= 1f) break;
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        countUp = null;
    }

    void SetScore(float k)
    {
        int shown = Mathf.RoundToInt(total * k);
        float ratio = maxScore > 0 ? (float)total / maxScore : 0f;
        Color c = ratio >= 0.7f ? goodColor : ratio >= 0.4f ? midColor : badColor;
        totalText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{shown}</color><size=50%> / {maxScore}</size>";

        int starCount = ratio >= 0.9f ? 3 : ratio >= 0.7f ? 2 : ratio >= 0.4f ? 1 : 0;
        for (int i = 0; i < stars.Length; i++)
        {
            bool on = i < starCount && k >= (i + 1f) / (stars.Length + 1f);
            stars[i].color = on ? starOnColor : starOffColor;
        }
        rankText.text = k < 1f ? "" : starCount == 3 ? "Luar biasa!" : starCount == 2 ? "Bagus!" : starCount == 1 ? "Cukup, masih bisa lebih baik" : "Perlu belajar lagi";

        for (int i = 0; i < categories.Count; i++)
        {
            var cat = categories[i];
            var row = categoryRows[i].transform;
            float r = cat.max > 0 ? (float)cat.score / cat.max : 0f;
            Color rc = r >= 0.999f ? goodColor : r > 0f ? midColor : badColor;
            row.Find("name").GetComponent<TMP_Text>().text = cat.name;
            row.Find("value").GetComponent<TMP_Text>().text =
                $"<color=#{ColorUtility.ToHtmlStringRGB(rc)}>{Mathf.RoundToInt(cat.score * k)}</color> / {cat.max}";
            var fill = (RectTransform)row.Find("bar/fill");
            fill.anchorMax = new Vector2(r * k, 1f);
            fill.GetComponent<Image>().color = Color.Lerp(Color.white, rc, 0.75f);
        }
    }

    void FillList(bool correct)
    {
        int n = 0;
        foreach (var item in items)
        {
            if (item.correct != correct) continue;
            if (itemCards.Count <= n) itemCards.Add(Instantiate(itemTemplate, itemContainer));
            var card = itemCards[n++];
            card.SetActive(true);
            card.GetComponent<Image>().color = correct ? correctCardColor : wrongCardColor;
            var hex = ColorUtility.ToHtmlStringRGB(correct ? goodColor : badColor);
            card.transform.Find("category").GetComponent<TMP_Text>().text = item.category.ToUpperInvariant();
            card.transform.Find("title").GetComponent<TMP_Text>().text = $"<color=#{hex}>{(correct ? "✓" : "✗")}</color> {item.title}";
            var detail = card.transform.Find("detail").GetComponent<TMP_Text>();
            // Beberapa alasan ditulis sebagai lanjutan kalimat; awali dengan huruf besar di kartu.
            detail.text = string.IsNullOrEmpty(item.detail) ? "" : char.ToUpper(item.detail[0]) + item.detail.Substring(1);
            detail.gameObject.SetActive(!string.IsNullOrEmpty(item.detail));
        }
        for (int i = n; i < itemCards.Count; i++) itemCards[i].SetActive(false);
        emptyText.gameObject.SetActive(n == 0);
        emptyText.text = correct ? "Belum ada keputusan yang benar." : "Tidak ada kesalahan. Sempurna!";
        listScroll.verticalNormalizedPosition = 1f;
    }
}
