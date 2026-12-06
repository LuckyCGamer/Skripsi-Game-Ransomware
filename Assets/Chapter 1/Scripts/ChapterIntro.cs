using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Kartu pembuka singkat saat sebuah chapter dimulai: nomor chapter, judul dan tujuan satu kalimat,
/// lalu memudar (klik atau tombol apa pun mempercepatnya). Waktu permainan berhenti selama kartu tampil.
/// Dibuat otomatis saat permainan berjalan; tidak perlu dipasang di scene.
/// </summary>
public class ChapterIntro : MonoBehaviour
{
    struct Card { public string scene, number, title, goal; }

    static readonly Card[] Cards =
    {
        new Card { scene = "UI_chapter1_scenario", number = "CHAPTER 1", title = "Investigasi",
                   goal = "Telusuri email dan perangkat lunak kantor untuk menemukan bagaimana peretas masuk." },
        new Card { scene = "UI_chapter2_scenario", number = "CHAPTER 2", title = "Persiapan Pertahanan",
                   goal = "Atur cadangan data dan belanjakan anggaran untuk pertahanan sebelum serangan berikutnya." },
        new Card { scene = "UI_chapter3_scenario", number = "CHAPTER 3", title = "Serangan Ransomware",
                   goal = "Serangan sedang berlangsung. Hentikan penyebarannya dan pulihkan data secepat mungkin." },
    };

    const float Hold = 3.2f, FadeIn = 0.35f, FadeOut = 0.45f;

    static ChapterIntro instance;
    public static bool Showing => instance && instance.group && instance.group.gameObject.activeSelf;

    CanvasGroup group;
    TMP_Text numberText, titleText, goalText;
    RectTransform line;
    bool skip;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance) return;
        var canvas = OverlayUI.CreateCanvas("chapter_intro", 31000);
        instance = canvas.gameObject.AddComponent<ChapterIntro>();
        instance.Build(canvas.transform);
        // Domain Reload mati di proyek ini: lepas dulu agar handler tidak menumpuk antar sesi Play.
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        instance.OnScene(SceneManager.GetActiveScene().name);
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode _) { if (instance) instance.OnScene(s.name); }

    void Build(Transform canvas)
    {
        var rt = OverlayUI.Rect("card", canvas);
        OverlayUI.Stretch(rt);
        group = rt.gameObject.AddComponent<CanvasGroup>();
        var bg = rt.gameObject.AddComponent<Image>();
        bg.color = new Color(0.03f, 0.04f, 0.1f, 1f);

        numberText = OverlayUI.Text(rt, "", 14, new Color(0.55f, 0.9f, 0.85f));
        Place(numberText.rectTransform, 46, 24);
        titleText = OverlayUI.Text(rt, "", 34, Color.white);
        Place(titleText.rectTransform, 12, 48);
        line = OverlayUI.Rect("line", rt);
        line.gameObject.AddComponent<Image>().color = new Color(0.55f, 0.9f, 0.85f);
        line.sizeDelta = new Vector2(220, 2);
        line.anchoredPosition = new Vector2(0, -20);
        goalText = OverlayUI.Text(rt, "", 13, new Color(0.82f, 0.85f, 0.95f));
        Place(goalText.rectTransform, -48, 44);
        goalText.rectTransform.sizeDelta = new Vector2(520, 44);
        group.gameObject.SetActive(false);
    }

    static void Place(RectTransform r, float y, float h)
    {
        r.sizeDelta = new Vector2(700, h);
        r.anchoredPosition = new Vector2(0, y);
    }

    void OnScene(string scene)
    {
        StopAllCoroutines();
        if (Showing) { group.gameObject.SetActive(false); }
        foreach (var c in Cards)
            if (c.scene == scene) { StartCoroutine(Play(c)); return; }
    }

    IEnumerator Play(Card c)
    {
        numberText.text = c.number;
        titleText.text = c.title;
        goalText.text = c.goal;
        group.alpha = 1f; // menutupi scene sejak awal, di balik tirai SceneFade
        group.gameObject.SetActive(true);
        TimeGate.Hold();
        skip = false;

        // Judul dan garis muncul bergantian.
        foreach (var t in new Component[] { numberText, titleText, goalText }) ((TMP_Text)t).alpha = 0f;
        line.localScale = new Vector3(0f, 1f, 1f);
        while (SceneFade.Busy) yield return null;
        numberText.DOFade(1f, FadeIn).SetUpdate(true).SetLink(gameObject);
        titleText.DOFade(1f, FadeIn).SetDelay(0.12f).SetUpdate(true).SetLink(gameObject);
        titleText.rectTransform.DOPunchScale(Vector3.one * 0.06f, 0.4f, 6, 0.5f).SetDelay(0.12f).SetUpdate(true).SetLink(gameObject);
        line.DOScaleX(1f, 0.4f).SetDelay(0.2f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
        goalText.DOFade(1f, FadeIn).SetDelay(0.35f).SetUpdate(true).SetLink(gameObject);
        Sfx.Play(Sfx.Whoosh, 0.7f);

        for (float t = 0f; t < Hold && !skip; t += Time.unscaledDeltaTime)
        {
            if (t > 0.4f && AnyPress()) skip = true;
            yield return null;
        }
        yield return group.DOFade(0f, FadeOut).SetUpdate(true).SetLink(gameObject).WaitForCompletion();
        group.gameObject.SetActive(false);
        TimeGate.Release();
    }

    static bool AnyPress()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        return (kb != null && kb.anyKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame);
    }
}
