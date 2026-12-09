using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Satu langkah tutorial yang diucapkan NPC pemandu.</summary>
public class TutorialStep
{
    public string text;
    /// <summary>Bagian UI yang disorot (dibiarkan terang, sisanya digelapkan).</summary>
    public Func<RectTransform> target;
    /// <summary>Titik di dunia (lobby) yang ditunjuk panah.</summary>
    public Func<Vector3?> worldTarget;
    /// <summary>Langkah "lakukan": lanjut otomatis saat kondisi terpenuhi. Kosong = klik untuk lanjut.</summary>
    public Func<bool> until;
    /// <summary>Sembunyikan pemandu sementara (misalnya saat buku sedang dibaca).</summary>
    public Func<bool> hideWhile;
    /// <summary>Dijalankan saat langkah dimulai (misalnya membuka tab yang dijelaskan).</summary>
    public Action enter;
}

/// <summary>
/// Tutorial berpemandu oleh NPC resepsionis: potret dan bilah dialog yang sama dengan dialog lobby,
/// sorotan pada bagian layar yang dijelaskan, panah penunjuk, dan tombol "Lewati Tutorial".
/// Setiap tutorial hanya tampil sekali (disimpan di PlayerPrefs) dan bisa diulang dari menu jeda.
/// Waktu permainan berhenti selama pemandu sedang menjelaskan.
/// </summary>
[DefaultExecutionOrder(-1000)] // sebelum EventSystem, supaya pilihan tombol sudah dilepas saat Spasi/Enter dibaca
public class TutorialGuide : MonoBehaviour
{
    const string PrefPrefix = "tutorial_done_";
    const float CharsPerSecond = 45f, Pad = 8f, Thick = 4f;
    static readonly Vector2 RefResolution = new Vector2(1376, 952); // sama dengan kanvas lobby
    static readonly Color BodyColor = new Color(0.941f, 0.957f, 0.98f);
    static readonly Color FrameColor = new Color(0.5f, 0.9f, 0.85f);
    static readonly Color CardBorder = new Color(0.33f, 0.72f, 0.69f);
    static readonly Color CardFill = new Color(0.07f, 0.08f, 0.19f, 0.96f);
    static readonly Color SkipColor = new Color(0.62f, 0.68f, 0.78f);
    static readonly Vector2 CardSize = new Vector2(560, 132);
    const float Margin = 16f;

    static TutorialGuide instance;
    static Action replay;
    static int endedFrame = -10;

    public static bool Running => instance && instance.steps != null;
    /// <summary>Pemandu sedang bicara (bukan langkah "lakukan"): masukan lobby diabaikan.</summary>
    public static bool BlocksInput =>
        (Running && instance.Current.until == null && !instance.hidden) || Time.frameCount - endedFrame <= 1;
    public static bool CanReplay => replay != null && !Running;

    public static bool Done(string key) => PlayerPrefs.GetInt(PrefPrefix + key, 0) == 1;
    static void MarkDone(string key) { PlayerPrefs.SetInt(PrefPrefix + key, 1); PlayerPrefs.Save(); }

    /// <summary>Untuk daftar yang bisa digulir: sorot area yang terlihat (ScrollRect), bukan seluruh isinya.</summary>
    public static RectTransform Visible(Component c)
    {
        if (!c) return null;
        var scroll = c.GetComponentInParent<UnityEngine.UI.ScrollRect>();
        return scroll ? (RectTransform)scroll.transform : (RectTransform)c.transform;
    }

    /// <summary>Daftarkan cara mengulang tutorial scene ini (tombol "Ulangi Tutorial" di menu jeda).</summary>
    public static void SetReplay(Action a) => replay = a;
    public static void Replay() => replay?.Invoke();

    /// <summary>Mainkan tutorial; jika sudah pernah selesai (dan tidak dipaksa) langsung panggil done.</summary>
    public static void Play(string key, IList<TutorialStep> steps, Action done = null, bool force = false)
    {
        if (!instance || steps == null || steps.Count == 0 || (!force && Done(key))) { done?.Invoke(); return; }
        instance.Begin(key, steps, done);
    }

    // ------------------------------------------------------------------ boot
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { replay = null; endedFrame = -10; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance) return;
        var canvas = OverlayUI.CreateCanvas("tutorial_guide", 29000); // di bawah menu jeda (30000)
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.referenceResolution = RefResolution;
        scaler.matchWidthOrHeight = 0f;
        instance = canvas.gameObject.AddComponent<TutorialGuide>();
        instance.Build((RectTransform)canvas.transform);
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Scene baru: tutorial lama berhenti tanpa dianggap selesai; scene baru mendaftarkan ulangannya sendiri di Start.
    static void OnSceneLoaded(Scene s, LoadSceneMode _)
    {
        replay = null;
        if (instance) instance.Stop();
    }

    // ------------------------------------------------------------------ tampilan
    RectTransform canvasRect, dialog, arrow, skipRect;
    GameObject root;
    CanvasGroup rootGroup, frameGroup;
    Image blocker, portrait, arrowImg, indicator;
    readonly Image[] dims = new Image[4], frame = new Image[4];
    TMP_Text nameText, bodyText, counterText;
    Vector2 indicatorBase;
    UISkin skin;

    IList<TutorialStep> steps;
    string key;
    Action onDone;
    int index, shownFrame;
    float typed, anim;
    bool typing, holding, hidden;

    TutorialStep Current => steps[index];

    void Build(RectTransform canvas)
    {
        canvasRect = canvas;
        skin = UISkin.Get();

        var r = OverlayUI.Rect("root", canvas);
        OverlayUI.Stretch(r);
        root = r.gameObject;
        rootGroup = root.AddComponent<CanvasGroup>();

        blocker = Img("blocker", r, Color.clear);
        OverlayUI.Stretch(blocker.rectTransform);
        blocker.raycastTarget = true; // menahan klik ke UI chapter selama pemandu bicara

        for (int i = 0; i < 4; i++)
        {
            dims[i] = Corner(Img("dim", r, new Color(0.02f, 0.03f, 0.08f, 0.45f)));
            dims[i].raycastTarget = true; // di langkah "lakukan" hanya bagian yang disorot yang bisa diklik
        }

        var f = OverlayUI.Rect("frame", r);
        OverlayUI.Stretch(f);
        frameGroup = f.gameObject.AddComponent<CanvasGroup>();
        for (int i = 0; i < 4; i++) frame[i] = Corner(Img("bar", f, FrameColor));
        frameGroup.DOFade(0.35f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetUpdate(true).SetLink(f.gameObject);

        arrowImg = Img("arrow", r, Color.white);
        arrow = arrowImg.rectTransform;
        arrow.anchorMin = arrow.anchorMax = Vector2.zero;
        arrow.pivot = new Vector2(0.5f, 0f);
        arrow.sizeDelta = new Vector2(66, 50);

        // Kartu bicara kecil di pojok layar (bingkai teal, isi biru gelap seperti panel petunjuk lobby),
        // supaya ruangan dan layar chapter tetap terlihat.
        var border = Img("card", r, CardBorder);
        border.raycastTarget = true;
        dialog = border.rectTransform;
        dialog.sizeDelta = CardSize;
        var inner = Img("inner", dialog, CardFill);
        OverlayUI.Stretch(inner.rectTransform, 3f);

        portrait = Img("portrait", dialog, Color.white);
        portrait.preserveAspect = true;
        TopLeft(portrait.rectTransform, 12, -14, 100, 100);

        nameText = OverlayUI.Text(dialog, skin ? skin.guideName : "Resepsionis", 18, FrameColor, TextAlignmentOptions.MidlineLeft);
        nameText.fontStyle = FontStyles.Bold;
        nameText.textWrappingMode = TextWrappingModes.NoWrap;
        TopLeft(nameText.rectTransform, 124, -10, 260, 26);

        bodyText = OverlayUI.Text(dialog, "", 19, BodyColor, TextAlignmentOptions.TopLeft);
        bodyText.enableAutoSizing = true;
        bodyText.fontSizeMin = 14;
        bodyText.fontSizeMax = 19;
        TopLeft(bodyText.rectTransform, 124, -38, CardSize.x - 124 - 16, CardSize.y - 38 - 26);

        indicator = Img("indicator", dialog, Color.white);
        indicator.rectTransform.anchorMin = indicator.rectTransform.anchorMax = new Vector2(1, 0);
        indicator.rectTransform.pivot = new Vector2(1, 0);
        indicator.rectTransform.anchoredPosition = new Vector2(-12, 10);
        indicator.rectTransform.sizeDelta = new Vector2(20, 15);
        indicatorBase = indicator.rectTransform.anchoredPosition;

        counterText = OverlayUI.Text(dialog, "", 14, new Color(BodyColor.r, BodyColor.g, BodyColor.b, 0.5f), TextAlignmentOptions.MidlineRight);
        counterText.textWrappingMode = TextWrappingModes.NoWrap;
        var cr = counterText.rectTransform;
        cr.anchorMin = cr.anchorMax = new Vector2(1, 0);
        cr.pivot = new Vector2(1, 0);
        cr.anchoredPosition = new Vector2(-38, 6);
        cr.sizeDelta = new Vector2(60, 20);

        // "Lewati" berupa tulisan kecil di pojok kartu, bukan tombol besar.
        var skipText = OverlayUI.Text(dialog, "Lewati  x", 15, SkipColor, TextAlignmentOptions.MidlineRight);
        skipText.textWrappingMode = TextWrappingModes.NoWrap;
        skipText.raycastTarget = true;
        skipRect = skipText.rectTransform;
        skipRect.anchorMin = skipRect.anchorMax = new Vector2(1, 1);
        skipRect.pivot = new Vector2(1, 1);
        skipRect.anchoredPosition = new Vector2(-12, -10);
        skipRect.sizeDelta = new Vector2(110, 24);
        var skip = skipText.gameObject.AddComponent<Button>();
        skip.targetGraphic = skipText;
        var colors = skip.colors;
        colors.highlightedColor = colors.selectedColor = new Color(1.6f, 1.6f, 1.6f);
        skip.colors = colors;
        skip.onClick.AddListener(() => { Sfx.Play(Sfx.Click); Skip(); });

        root.SetActive(false);
    }

    static Image Img(string name, Transform parent, Color color)
    {
        var img = OverlayUI.Rect(name, parent).gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static Image Corner(Image img)
    {
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = Vector2.zero;
        return img;
    }

    static void TopLeft(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    static void Place(Image img, float x, float y, float w, float h)
    {
        bool show = w > 0.5f && h > 0.5f;
        if (img.enabled != show) img.enabled = show;
        if (!show) return;
        img.rectTransform.anchoredPosition = new Vector2(x, y);
        img.rectTransform.sizeDelta = new Vector2(w, h);
    }

    // ------------------------------------------------------------------ alur
    void Begin(string tutorialKey, IList<TutorialStep> list, Action done)
    {
        if (Running) Stop();
        key = tutorialKey;
        steps = list;
        onDone = done;
        hidden = false;
        rootGroup.alpha = 1f;
        rootGroup.blocksRaycasts = true;
        root.SetActive(true);
        Sfx.Play(Sfx.PopupOpen);
        UITween.PopIn(dialog.gameObject, 0.28f, dialog);
        ShowStep(0);
    }

    void ShowStep(int i)
    {
        index = i;
        var s = Current;
        s.enter?.Invoke();
        bodyText.text = s.text;
        bodyText.maxVisibleCharacters = 0;
        bodyText.ForceMeshUpdate();
        typed = 0f;
        typing = true;
        indicator.enabled = false;
        shownFrame = Time.frameCount;
        counterText.text = $"{i + 1}/{steps.Count}";
        if (i == steps.Count - 1) MarkDone(key); // langkah terakhir sudah terlihat: tidak diulang otomatis
        UpdateHold();
        LateUpdate();
    }

    void Next()
    {
        if (index + 1 < steps.Count) ShowStep(index + 1);
        else Finish();
    }

    void Skip()
    {
        if (!Running) return;
        Finish();
    }

    void Finish()
    {
        MarkDone(key);
        var done = onDone;
        Stop();
        done?.Invoke();
    }

    void Stop()
    {
        steps = null;
        onDone = null;
        if (root) root.SetActive(false);
        UpdateHold();
        endedFrame = Time.frameCount;
    }

    // Tahan waktu hanya saat pemandu menjelaskan; langkah "lakukan" membiarkan permainan berjalan.
    void UpdateHold()
    {
        // Waktu juga berhenti saat pemain diminta mengklik bagian UI (langkah "lakukan" bertarget);
        // hanya langkah lobby (berjalan, mendekati benda) yang membiarkan waktu berjalan.
        bool want = Running && !hidden && (Current.until == null || Current.target != null);
        if (want == holding) return;
        holding = want;
        if (want) TimeGate.Hold(); else TimeGate.Release();
    }

    void Update()
    {
        if (!Running) return;
        float dt = Time.unscaledDeltaTime;
        anim += dt;
        var s = Current;

        bool hide = s.hideWhile != null && s.hideWhile();
        if (hide != hidden)
        {
            hidden = hide;
            rootGroup.alpha = hide ? 0f : 1f;
            rootGroup.blocksRaycasts = !hide;
            UpdateHold();
        }

        int total = bodyText.textInfo.characterCount;
        if (typing && !hidden)
        {
            typed += CharsPerSecond * dt;
            int visible = Mathf.Min((int)typed, total);
            if (visible / 2 > bodyText.maxVisibleCharacters / 2 && visible > 0
                && !char.IsWhiteSpace(bodyText.textInfo.characterInfo[visible - 1].character))
                Sfx.Play(Sfx.DialogBlip);
            bodyText.maxVisibleCharacters = visible;
            if (typed >= total) typing = false;
        }

        if (skin)
        {
            var frames = typing && !hidden ? skin.guidePortraitTalk : skin.guidePortraitIdle;
            float ft = typing ? 0.12f : 0.5f;
            if (frames != null && frames.Length > 0) portrait.sprite = frames[(int)(anim / ft) % frames.Length];
        }

        bool explain = s.until == null;
        indicator.enabled = explain && !typing;
        if (indicator.enabled && skin && skin.guideArrow != null && skin.guideArrow.Length > 0)
        {
            indicator.sprite = skin.guideArrow[(int)(anim / 0.12f) % skin.guideArrow.Length];
            indicator.rectTransform.anchoredPosition =
                indicatorBase + Vector2.down * Mathf.Round(Mathf.PingPong(anim * 12f, 4f));
        }

        if (!explain)
        {
            if (s.until()) Next();
            return;
        }
        // Spasi/Enter juga "menekan" tombol UI yang terakhir diklik: lepaskan pilihan itu selama pemandu bicara
        // supaya tombol chapter di belakang (misalnya Isolate System) tidak ikut tertekan.
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (!hidden && !PauseMenu.IsOpen && es && es.currentSelectedGameObject) es.SetSelectedGameObject(null);

        if (hidden || PauseMenu.IsOpen || Time.frameCount == shownFrame || !AdvancePressed()) return;
        if (typing)
        {
            typing = false;
            bodyText.maxVisibleCharacters = total;
        }
        else Next();
    }

    static bool AdvancePressed()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        return (kb != null && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame
                               || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
               || (mouse != null && mouse.leftButton.wasPressedThisFrame);
    }

    // Sorotan, panah dan posisi dialog mengikuti target setiap frame (tata letak chapter bisa bergerak).
    void LateUpdate()
    {
        if (!Running) return;
        var s = Current;
        bool explain = s.until == null;
        Vector2 size = canvasRect.rect.size;

        Rect? hole = null;
        var t = s.target?.Invoke();
        if (t && t.gameObject.activeInHierarchy) hole = CanvasRect(t);

        Vector2? point = null;
        bool pointUp = false;
        if (hole.HasValue && hole.Value.height < size.y * 0.4f) // bagian besar cukup disorot, tanpa panah
        {
            var h = hole.Value;
            pointUp = h.yMax + 70f > size.y;
            point = pointUp ? new Vector2(h.center.x, h.yMin - Pad - Thick) : new Vector2(h.center.x, h.yMax + Pad + Thick);
        }
        else if (s.worldTarget != null)
        {
            var w = s.worldTarget();
            var cam = Camera.main;
            if (w.HasValue && cam)
            {
                Vector2 screen = cam.WorldToScreenPoint(w.Value);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var lp);
                point = lp - canvasRect.rect.min;
            }
        }

        // Latar gelap dengan lubang di bagian yang disorot.
        blocker.raycastTarget = explain;
        if (hole.HasValue)
        {
            var h = Expand(hole.Value, Pad);
            Place(dims[0], 0, 0, size.x, h.yMin);
            Place(dims[1], 0, h.yMax, size.x, size.y - h.yMax);
            Place(dims[2], 0, h.yMin, h.xMin, h.height);
            Place(dims[3], h.xMax, h.yMin, size.x - h.xMax, h.height);
        }
        else for (int i = 0; i < 4; i++) Place(dims[i], 0, 0, 0, 0);

        if (hole.HasValue)
        {
            var h = Expand(hole.Value, Pad);
            Place(frame[0], h.xMin - Thick, h.yMin - Thick, h.width + Thick * 2, Thick);
            Place(frame[1], h.xMin - Thick, h.yMax, h.width + Thick * 2, Thick);
            Place(frame[2], h.xMin - Thick, h.yMin, Thick, h.height);
            Place(frame[3], h.xMax, h.yMin, Thick, h.height);
        }
        else for (int i = 0; i < 4; i++) Place(frame[i], 0, 0, 0, 0);

        arrowImg.enabled = point.HasValue && skin && skin.guideArrow != null && skin.guideArrow.Length > 0;
        if (arrowImg.enabled)
        {
            arrowImg.sprite = skin.guideArrow[(int)(anim / 0.12f) % skin.guideArrow.Length];
            float bob = 6f + Mathf.Round(Mathf.PingPong(anim * 24f, 10f));
            arrow.localEulerAngles = new Vector3(0, 0, pointUp ? 180f : 0f);
            arrow.anchoredPosition = point.Value + (pointUp ? Vector2.down : Vector2.up) * bob;
        }

        // Kartu di pojok yang berlawanan dengan target supaya tidak menutupinya; tanpa target di tengah bawah.
        Vector2? focus = hole.HasValue ? hole.Value.center : point;
        float ax = 0.5f, ay = 0f;
        if (focus.HasValue)
        {
            ay = focus.Value.y < size.y * 0.5f ? 1f : 0f;
            ax = focus.Value.x < size.x * 0.5f ? 1f : 0f;
        }
        var anchor = new Vector2(ax, ay);
        dialog.anchorMin = dialog.anchorMax = dialog.pivot = anchor;
        dialog.anchoredPosition = new Vector2(ax == 0.5f ? 0f : ax > 0.5f ? -Margin : Margin, ay > 0.5f ? -Margin : Margin);
    }

    static Rect Expand(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + by * 2, r.height + by * 2);

    // Kotak target dalam koordinat kanvas pemandu (asal di kiri bawah).
    Rect CanvasRect(RectTransform t)
    {
        var corners = new Vector3[4];
        t.GetWorldCorners(corners);
        var c = t.GetComponentInParent<Canvas>();
        var rootCanvas = c ? c.rootCanvas : null;
        Camera cam = rootCanvas && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? rootCanvas.worldCamera : null;
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
        foreach (var w in corners)
        {
            var screen = RectTransformUtility.WorldToScreenPoint(cam, w);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var lp);
            lp -= canvasRect.rect.min;
            min = Vector2.Min(min, lp);
            max = Vector2.Max(max, lp);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
