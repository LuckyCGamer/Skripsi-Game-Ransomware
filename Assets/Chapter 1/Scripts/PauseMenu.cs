using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu jeda (Esc) di Lobby dan setiap chapter: lanjutkan, pengaturan (volume dan layar penuh),
/// kembali ke Lobby atau ke menu utama. Waktu berhenti selama menu terbuka.
/// Dibuat otomatis saat permainan berjalan; tidak perlu dipasang di scene.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    const string MainMenuScene = "StartScreen", LobbyScene = "Lobby";
    static readonly string[] PausableScenes = { LobbyScene, "UI_chapter1_scenario", "UI_chapter2_scenario", "UI_chapter3_scenario" };

    static PauseMenu instance;
    public static bool IsOpen => instance && instance.root.activeSelf;

    GameObject root, mainPage, settingsPage, confirmPage;
    Transform window;
    Button resumeButton, lobbyButton, tutorialButton, settingsBack, confirmNo;
    TMP_Text volumeText, fullscreenText, confirmText;
    System.Action confirmAction;
    float volume;
    bool fullscreen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance) return;
        var canvas = OverlayUI.CreateCanvas("pause_menu", 30000);
        instance = canvas.gameObject.AddComponent<PauseMenu>();
        instance.Build(canvas.transform);
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode _) { if (instance) instance.Close(force: true); }

    static bool InPausableScene => PausableScenes.Contains(SceneManager.GetActiveScene().name);

    void Build(Transform canvas)
    {
        root = OverlayUI.Rect("root", canvas).gameObject;
        OverlayUI.Stretch((RectTransform)root.transform);
        OverlayUI.Dimmer(root.transform, 0.65f);
        var win = OverlayUI.Window(root.transform, new Vector2(300, 250));
        window = win.transform;

        mainPage = Page("main", "Permainan Dijeda");
        var col = mainPage.transform.GetChild(1);
        resumeButton = Add(col, "Lanjutkan", Close);
        tutorialButton = Add(col, "Ulangi Tutorial", () => { Close(); TutorialGuide.Replay(); });
        Add(col, "Pengaturan", () => Show(settingsPage));
        lobbyButton = Add(col, "Kembali ke Lobby", () => Confirm("Kembali ke Lobby?", () => Leave(LobbyScene)));
        Add(col, "Menu Utama", () => Confirm("Kembali ke menu utama?", () => { GameSession.Reset(); Leave(MainMenuScene); }));

        settingsPage = Page("settings", "Pengaturan");
        col = settingsPage.transform.GetChild(1);
        var volRow = Row(col);
        Add(volRow, "-", () => SetVolume(volume - 0.1f), 44);
        volumeText = OverlayUI.Text(volRow, "", 14);
        OverlayUI.Size(volumeText, 30).flexibleWidth = 1;
        Add(volRow, "+", () => SetVolume(volume + 0.1f), 44);
        var fs = Add(col, "", ToggleFullscreen);
        fullscreenText = fs.GetComponentInChildren<TMP_Text>();
        settingsBack = Add(col, "Simpan", () => { GameSettings.Save(volume, fullscreen); Show(mainPage); });
        Add(col, "Batal", () => { GameSettings.Apply(); Show(mainPage); });

        confirmPage = Page("confirm", "Keluar dari Sini?");
        col = confirmPage.transform.GetChild(1);
        confirmText = OverlayUI.Text(col, "", 12, UISkin.Get() ? UISkin.Get().bodyColor : (Color?)null);
        OverlayUI.Size(confirmText, 58);
        Add(col, "Ya, keluar", () => confirmAction?.Invoke());
        confirmNo = Add(col, "Batal", () => Show(mainPage));

        root.SetActive(false);
    }

    GameObject Page(string name, string title)
    {
        var page = OverlayUI.Rect(name, window);
        OverlayUI.Stretch(page);
        var t = OverlayUI.Text(page, title, 20);
        var tr = t.rectTransform;
        tr.anchorMin = new Vector2(0, 1); tr.anchorMax = new Vector2(1, 1);
        tr.pivot = new Vector2(0.5f, 1); tr.sizeDelta = new Vector2(-24, 34); tr.anchoredPosition = new Vector2(0, -14);
        var col = OverlayUI.Column(page, 8);
        col.anchorMin = Vector2.zero; col.anchorMax = Vector2.one;
        col.offsetMin = new Vector2(30, 16); col.offsetMax = new Vector2(-30, -56);
        return page.gameObject;
    }

    static RectTransform Row(Transform parent)
    {
        var rt = OverlayUI.Rect("row", parent);
        var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 8; h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        OverlayUI.Size(rt, 30);
        return rt;
    }

    static Button Add(Transform parent, string label, System.Action onClick, float width = -1f)
    {
        var b = OverlayUI.Button(parent, label, onClick, 14);
        OverlayUI.Size(b, 30, width);
        return b;
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
        if (IsOpen)
        {
            if (mainPage.activeSelf) Close();
            else if (settingsPage.activeSelf) { GameSettings.Apply(); Show(mainPage); }
            else Show(mainPage);
            return;
        }
        if (CanOpen()) Open();
    }

    // Esc juga dipakai untuk menutup buku dan dialog; menu jeda baru terbuka jika tidak ada yang lain terbuka.
    static bool CanOpen()
    {
        if (!InPausableScene || SceneFade.Busy || ChapterIntro.Showing) return false;
        if (FindObjectsByType<BookReader>(FindObjectsInactive.Exclude).Any(b => b.IsOpen)) return false;
        if (FindObjectsByType<LobbyDialog>(FindObjectsInactive.Exclude).Any(d => d.IsOpen)) return false;
        return true;
    }

    public void Open()
    {
        if (IsOpen) return;
        root.SetActive(true);
        lobbyButton.gameObject.SetActive(SceneManager.GetActiveScene().name != LobbyScene);
        tutorialButton.gameObject.SetActive(TutorialGuide.CanReplay);
        Show(mainPage);
        TimeGate.Hold();
        Sfx.Play(Sfx.PopupOpen);
        UITween.PopIn(root, 0.22f, window);
    }

    void Close() => Close(false);

    void Close(bool force)
    {
        if (!root || !root.activeSelf) return;
        if (settingsPage.activeSelf) GameSettings.Apply();
        root.SetActive(false);
        if (force) TimeGate.Reset(); else { TimeGate.Release(); Sfx.Play(Sfx.PopupClose); }
    }

    void Show(GameObject page)
    {
        mainPage.SetActive(page == mainPage);
        settingsPage.SetActive(page == settingsPage);
        confirmPage.SetActive(page == confirmPage);
        if (page == settingsPage)
        {
            volume = GameSettings.Volume;
            fullscreen = GameSettings.Fullscreen;
            SetVolume(volume);
            ShowFullscreen();
        }
        FitWindow(page);
        var first = page == mainPage ? resumeButton : page == settingsPage ? settingsBack : confirmNo;
        EventSystem.current?.SetSelectedGameObject(first.gameObject);
    }

    // Tinggi jendela mengikuti isi halaman (judul 56 + baris + spasi + bawah 18).
    void FitWindow(GameObject page)
    {
        var col = page.transform.GetChild(1);
        float h = 56f + 18f;
        int rows = 0;
        foreach (Transform c in col)
        {
            if (!c.gameObject.activeSelf) continue;
            var le = c.GetComponent<LayoutElement>();
            h += le ? le.preferredHeight : 30f;
            rows++;
        }
        h += Mathf.Max(0, rows - 1) * 8f;
        var rt = (RectTransform)window;
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
    }

    void Confirm(string title, System.Action onYes)
    {
        confirmAction = onYes;
        confirmPage.transform.GetChild(0).GetComponent<TMP_Text>().text = title;
        confirmText.text = SceneManager.GetActiveScene().name == LobbyScene
            ? "Kamu akan meninggalkan lobby."
            : "Progres chapter yang sedang dimainkan akan hilang dan harus diulang dari awal.";
        Show(confirmPage);
    }

    void SetVolume(float v)
    {
        volume = Mathf.Round(Mathf.Clamp01(v) * 10f) / 10f;
        volumeText.text = $"Volume  {Mathf.RoundToInt(volume * 100)}%";
        AudioListener.volume = volume; // pratinjau; dikembalikan jika Batal
    }

    void ToggleFullscreen() { fullscreen = !fullscreen; ShowFullscreen(); }
    void ShowFullscreen() => fullscreenText.text = "Layar Penuh: " + (fullscreen ? "Ya" : "Tidak");

    void Leave(string scene)
    {
        Close(force: true);
        SceneFade.LoadScene(scene);
    }
}
