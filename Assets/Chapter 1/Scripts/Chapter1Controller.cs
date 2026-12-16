using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Chapter1;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Logika Chapter 1 "Investigasi metode masuk peretas" (Gambar 3.7):
///   1. Periksa file virus / malware pada lampiran email      (+15)  -> email tanpa tautan: TRASH atau simpan
///   2. Analisis tautan yang mencurigakan di email             (+40)  -> email bertautan: TRASH atau simpan
/// Setiap email membawa lampiran ATAU tautan (tidak keduanya). Tautan diperiksa dengan melihatnya,
/// mengarahkan kursor (alamat asli tampil di pojok kiri bawah), atau klik kanan untuk pratinjau bit.ly+.
///   3. Periksa perangkat lunak yang digunakan (scan + update) (+25)
///   4. Identifikasi vulnerability dan celah keamanan          (+20)
/// FINISH -> pemain menyimpulkan metode masuk peretas.
///   Belum ditemukan -> -10 poin, tampilkan petunjuk, ulangi investigasi.
///   Ditemukan       -> hitung poin (maks. 100) + ringkasan keputusan -> Chapter 2 (konektor B).
/// </summary>
public class Chapter1Controller : MonoBehaviour
{
    public const int EmailPoints = 15;
    public const int LinkPoints = 40;
    public const int SoftwareCheckPoints = 25;
    public const int VulnerabilityPoints = 20;
    public const int WrongConclusionPenalty = 10;

    enum Tab { Email, Software }

    [Header("Tab & tombol gameplay")]
    [SerializeField] Button tabEmail;
    [SerializeField] Button tabSoftware;
    [SerializeField] GameObject panelEmail;
    [SerializeField] GameObject panelSoftware;
    [SerializeField] Button hintButton;
    [SerializeField] Button finishButton;
    [SerializeField] Color tabActiveColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] Color tabInactiveColor = new Color(0.75f, 0.75f, 0.75f, 1f);

    [Header("Email")]
    [Tooltip("Prefab email_inbox_1, dibuat satu per email")]
    [SerializeField] EmailInboxItem inboxItemPrefab;
    [Tooltip("Tempat item inbox dibuat (ui_email_inbox)")]
    [SerializeField] Transform inboxContainer;
    [Tooltip("Instance prefab ui_email_outbox di scene")]
    [SerializeField] EmailDetailView emailDetail;
    [SerializeField] Color inboxNormalColor = Color.white;
    [SerializeField] Color inboxSelectedColor = new Color(0.8f, 0.9f, 1f);
    [SerializeField] Color inboxTrashedColor = new Color(0.6f, 0.6f, 0.6f);

    [Header("Tautan di email")]
    [Tooltip("Bilah status di pojok kiri bawah yang menampilkan alamat asli tautan saat di-hover")]
    [SerializeField] GameObject hoverTooltip;
    [SerializeField] TMP_Text hoverTooltipText;
    [Tooltip("Instance prefab ui_link_preview: pratinjau bit.ly+ saat tautan bit.ly diklik kanan")]
    [SerializeField] LinkPreviewView linkPreview;
    InlineLinkText inlineLink;

    [Header("Software")]
    [Tooltip("Prefab ui_sofware, dibuat satu per perangkat lunak dan disusun ke bawah")]
    [SerializeField] SoftwareEntryView softwareEntryPrefab;
    [Tooltip("Tempat entri perangkat lunak dibuat (software_list). VerticalLayoutGroup di objek ini " +
             "menyusun entri sehingga tidak bertumpuk saat ukuran layar berubah.")]
    [SerializeField] RectTransform softwareContainer;
    [SerializeField] Button scanButton;
    [SerializeField] Color markerUnknown = new Color(0.7f, 0.7f, 0.7f);
    [SerializeField] Color markerGreen = new Color(0.3f, 0.85f, 0.3f);
    [Tooltip("Semua software yang perlu diperbarui memakai warna ini, termasuk yang celahnya kritis; " +
             "pemain menentukan mana yang kritis dari keterangannya")]
    [SerializeField] Color markerYellow = new Color(1f, 0.82f, 0.3f);
    [SerializeField] Color entryNormalColor = Color.white;
    [SerializeField] Color entryFlaggedColor = new Color(1f, 0.85f, 0.85f);

    [Header("Data")]
    [SerializeField] Chapter1Database database;

    [Header("Popup & alur")]
    [SerializeField] UIPopup popup;
    [Tooltip("Layar hasil bergaya skor game (opsional); jika kosong, hasil ditampilkan di popup")]
    [SerializeField] ResultScreen resultScreen;
    [SerializeField] string nextSceneName = "Chapter 2";
    [Tooltip("-1 = acak (berbeda dari permainan sebelumnya)")]
    [SerializeField] int forceVariation = -1;
    [Tooltip("Acak isi inbox dan daftar software dari semua skenario. Matikan untuk memakai satu skenario utuh")]
    [SerializeField] bool randomizeContent = true;

    // ------------------------------------------------------------------ state
    Chapter1Scenario scenario;
    Tab currentTab;

    readonly List<EmailInboxItem> inboxItems = new List<EmailInboxItem>();
    bool[] emailOpened, emailTrashed;
    int selectedEmail = -1;


    readonly List<SoftwareEntryView> softwareEntries = new List<SoftwareEntryView>();
    bool scanned;
    bool[] softwareUpdated, softwareFlagged;

    int penalty;
    int wrongConclusions;
    /// <summary>Kesimpulan salah yang pernah dipilih, untuk penjelasan skor.</summary>
    readonly List<EntryMethod> wrongMethods = new List<EntryMethod>();

    // ------------------------------------------------------------------ setup
    void Start()
    {
        int index = forceVariation >= 0
            ? Mathf.Clamp(forceVariation, 0, database.scenarios.Length - 1)
            : GameSession.PickChapter1Variation(database.scenarios.Length);
        // Kasus (laporan + penyebab) dari bank soal; email dan software lain dirakit acak.
        scenario = randomizeContent ? Chapter1Generator.Generate(database.scenarios, index) : database.scenarios[index];

        ButtonTween.SetSound(tabEmail, Sfx.Tab);
        ButtonTween.SetSound(tabSoftware, Sfx.Tab);
        tabEmail.onClick.AddListener(() => ShowTab(Tab.Email));
        tabSoftware.onClick.AddListener(() => ShowTab(Tab.Software));
        hintButton.onClick.AddListener(ShowHint);
        finishButton.onClick.AddListener(OnFinish);

        emailDetail.trashButton.onClick.AddListener(ToggleTrashSelected);
        scanButton.onClick.AddListener(Scan);

        // Tautan ada di dalam isi email (tag <link>): hover = alamat asli, klik kanan = pratinjau bit.ly+.
        if (!emailDetail.message.TryGetComponent(out inlineLink))
            inlineLink = emailDetail.message.gameObject.AddComponent<InlineLinkText>();
        inlineLink.LinkEnter = _ => OnLinkHoverEnter();
        inlineLink.LinkExit = OnLinkHoverExit;
        inlineLink.LinkClick = (_, button) => OnLinkClick(button);

        BuildInbox();
        BuildSoftwareList();
        ResetInvestigation();

        TutorialGuide.SetReplay(() => { if (!popup.IsOpen) PlayTutorial(true); });
        popup.Show("Chapter 1 - Investigasi", scenario.incidentReport, "Mulai Investigasi", () => PlayTutorial(false));
    }

    // Resepsionis memandu cara memakai layar investigasi (sekali; bisa diulang dari menu jeda).
    void PlayTutorial(bool force)
    {
        RectTransform R(Component c) => c ? (RectTransform)c.transform : null;
        // Langkah "lakukan": pemain sendiri mengklik bagian yang disorot, tutorial lanjut setelah berhasil.
        // Jika sudah dilakukan sebelumnya (tutorial diulang), langkah itu cukup dijelaskan.
        bool emailOpen = selectedEmail >= 0, alreadyScanned = scanned;
        var steps = new[]
        {
            new TutorialStep { text = "Halo lagi! Aku temani sebentar, ya. Dari komputer ini kamu menyelidiki bagaimana peretas masuk." },
            new TutorialStep { text = "Tab Email berisi email yang diterima kantor. Peretas sering masuk lewat email palsu.",
                               target = () => R(tabEmail), enter = () => ShowTab(Tab.Email) },
            new TutorialStep { text = emailOpen ? "Klik email di daftar ini untuk membukanya."
                                                : "Coba klik salah satu email di daftar ini untuk membukanya.",
                               target = () => TutorialGuide.Visible(inboxContainer),
                               until = emailOpen ? null : (Func<bool>)(() => selectedEmail >= 0) },
            new TutorialStep { text = "Isi email tampil di sini. Periksa alamat pengirim dan lampirannya. Arahkan kursor ke tautan " +
                                      "untuk melihat alamat aslinya, atau klik kanan tautan bit.ly untuk melihat tujuannya.",
                               target = () => R(emailDetail) },
            new TutorialStep { text = "Kalau emailnya berbahaya, buang dengan tombol BUANG. Email yang aman biarkan saja.",
                               target = () => R(emailDetail.trashButton) },
            new TutorialStep { text = "Sekarang klik tab Software untuk melihat perangkat lunak yang dipakai kantor.",
                               target = () => R(tabSoftware), until = () => currentTab == Tab.Software },
            new TutorialStep { text = alreadyScanned
                                   ? "Tombol Pindai memeriksa semua software sekaligus."
                                   : "Tekan Pindai untuk memeriksa semua software.",
                               target = () => R(scanButton),
                               until = alreadyScanned ? null : (Func<bool>)(() => scanned) },
            new TutorialStep { text = "Kuning berarti perlu diperbarui. Salah satunya punya celah berbahaya: baca keterangannya, " +
                                      "lalu klik software itu untuk menandainya.",
                               target = () => R(softwareContainer) },
            new TutorialStep { text = "Kalau bingung, tekan PETUNJUK untuk melihat petunjuk sesuai tab yang sedang dibuka.",
                               target = () => R(hintButton) },
            new TutorialStep { text = "Kalau sudah yakin tahu cara peretas masuk, tekan SELESAI. Kesimpulan yang salah mengurangi poin, " +
                                      "jadi periksa dengan teliti.",
                               target = () => R(finishButton) },
            new TutorialStep { text = "Itu saja! Tekan Esc kalau mau menjeda atau mengulang tutorial ini. Selamat menyelidiki!" },
        };
        TutorialGuide.Play("chapter1", steps, null, force);
    }

    void BuildInbox()
    {
        // Sembunyikan item contoh yang ada di scene (tidak di-Destroy supaya Inspector
        // yang sedang menampilkannya tidak error MissingReferenceException).
        foreach (Transform child in inboxContainer)
            if (child.GetComponent<EmailInboxItem>()) child.gameObject.SetActive(false);

        for (int i = 0; i < scenario.emails.Length; i++)
        {
            var item = Instantiate(inboxItemPrefab, inboxContainer);
            item.name = "email_inbox_" + (i + 1);
            int idx = i;
            item.button.onClick.AddListener(() => SelectEmail(idx));
            SetSprite(item.avatar, scenario.emails[i].avatar);
            FitInboxText(item);
            inboxItems.Add(item);
        }

        // Email bisa lebih dari lima: perkecil tinggi item supaya semuanya muat di daftar.
        if (inboxContainer.TryGetComponent(out GridLayoutGroup grid) && scenario.emails.Length > 0)
        {
            float h = ((RectTransform)inboxContainer).rect.height - grid.padding.vertical;
            float fit = (h - grid.spacing.y * (scenario.emails.Length - 1)) / scenario.emails.Length;
            grid.cellSize = new Vector2(grid.cellSize.x, Mathf.Min(grid.cellSize.y, Mathf.Floor(fit)));
        }
    }


    // Nama pengirim satu baris (huruf mengecil bila panjang), subjek maksimal dua baris di bawahnya.
    static void FitInboxText(EmailInboxItem item)
    {
        if (item.title)
        {
            item.title.textWrappingMode = TextWrappingModes.NoWrap;
            item.title.enableAutoSizing = true;
            item.title.fontSizeMin = 8;
            item.title.fontSizeMax = 14;
        }
        if (item.subtitle)
        {
            item.subtitle.textWrappingMode = TextWrappingModes.Normal;
            item.subtitle.enableAutoSizing = true;
            item.subtitle.fontSizeMin = 7;
            item.subtitle.fontSizeMax = 11;
            item.subtitle.overflowMode = TextOverflowModes.Ellipsis;
        }
    }
    void BuildSoftwareList()
    {
        foreach (Transform child in softwareContainer)
            if (child.GetComponent<SoftwareEntryView>()) child.gameObject.SetActive(false);

        // Posisi dan ukuran entri diatur oleh VerticalLayoutGroup pada softwareContainer.
        for (int i = 0; i < scenario.software.Length; i++)
        {
            var e = Instantiate(softwareEntryPrefab, softwareContainer);
            e.name = "software_entry_" + (i + 1);

            int idx = i;
            e.updateButton.onClick.AddListener(() => UpdateSoftware(idx));
            // Klik entri = tandai/batalkan tanda sebagai celah keamanan (aksi 4).
            e.flagButton.onClick.AddListener(() => ToggleFlag(idx));
            SetSprite(e.icon, scenario.software[i].icon);
            softwareEntries.Add(e);
        }
    }

    // Tampilkan gambar jika ada; sembunyikan Image-nya jika data belum punya gambar.
    static void SetSprite(Image img, Sprite sprite)
    {
        if (!img) return;
        img.sprite = sprite;
        img.enabled = sprite;
    }

    /// <summary>Siapkan investigasi dari awal.</summary>
    void ResetInvestigation()
    {
        int n = scenario.emails.Length;
        emailOpened = new bool[n];
        emailTrashed = new bool[n];
        selectedEmail = -1;


        scanned = false;
        softwareUpdated = new bool[scenario.software.Length];
        softwareFlagged = new bool[scenario.software.Length];

        RefreshInbox();
        RefreshEmailDetail();
        RefreshSoftware();
        ShowTab(Tab.Email);
    }

    // ------------------------------------------------------------------ tabs
    void ShowTab(Tab tab)
    {
        if (tab != currentTab) UITween.FadeIn(tab == Tab.Email ? panelEmail : panelSoftware);
        currentTab = tab;
        panelEmail.SetActive(tab == Tab.Email);
        panelSoftware.SetActive(tab == Tab.Software);
        SetTabColor(tabEmail, tab == Tab.Email);
        SetTabColor(tabSoftware, tab == Tab.Software);
        if (linkPreview) linkPreview.Hide();
        OnLinkHoverExit();
    }

    void SetTabColor(Button b, bool active)
    {
        if (b.targetGraphic) b.targetGraphic.color = active ? tabActiveColor : tabInactiveColor;
    }

    // ------------------------------------------------------------------ aksi 1: email
    void SelectEmail(int i)
    {
        if (selectedEmail != i && linkPreview) linkPreview.Hide();
        if (selectedEmail != i && emailDetail) UITween.FadeIn(emailDetail.gameObject);
        selectedEmail = i;
        emailOpened[i] = true;
        RefreshInbox();
        RefreshEmailDetail();
    }

    void ToggleTrashSelected()
    {
        if (selectedEmail < 0) return;
        emailTrashed[selectedEmail] = !emailTrashed[selectedEmail];
        RefreshInbox();
        RefreshEmailDetail();
    }

    void RefreshInbox()
    {
        for (int i = 0; i < inboxItems.Count; i++)
        {
            var mail = scenario.emails[i];
            var item = inboxItems[i];
            item.title.text = (emailOpened[i] ? "" : "<b>") + mail.senderName + (emailOpened[i] ? "" : "</b>");
            item.subtitle.text = (emailTrashed[i] ? "[Dibuang] " : "") + mail.subject;
            if (item.background)
                item.background.color = emailTrashed[i] ? inboxTrashedColor
                                      : i == selectedEmail ? inboxSelectedColor : inboxNormalColor;
        }
    }

    void RefreshEmailDetail()
    {
        var v = emailDetail;
        // Isi email baru tampil setelah pemain mengklik salah satu email.
        bool has = selectedEmail >= 0;
        v.SetContentVisible(has);
        if (!has) return;

        var mail = scenario.emails[selectedEmail];
        v.title.text = mail.subject;
        // Subjek panjang mengecil (boleh dua baris) agar tetap di dalam kotak judul dan tidak menempel ke baris pengirim.
        if (!v.title.enableAutoSizing) v.title.fontSizeMax = v.title.fontSize;
        v.title.fontSizeMin = Mathf.Min(11f, v.title.fontSizeMax);
        v.title.enableAutoSizing = true;
        v.senderName.text = mail.senderName;
        v.senderAddress.text = "<" + mail.senderAddress + ">";
        SetSprite(v.avatar, mail.avatar);
        v.message.text = FormatBody(mail);
        v.SetAttachment(mail.attachmentName, mail.attachmentSize);
        if (v.trashLabel) v.trashLabel.text = emailTrashed[selectedEmail] ? "SIMPAN" : "BUANG";
        OverlayUI.FitOneLine(v.trashLabel);
        RefreshLink();
    }

    // ------------------------------------------------------------------ aksi 2: tautan di email
    LinkData SelectedLink =>
        selectedEmail >= 0 && scenario.emails[selectedEmail].HasLink ? scenario.emails[selectedEmail].link : null;

    /// <summary>Penanda posisi tautan di isi email. Tanpa penanda, tautan ditaruh di akhir email.</summary>
    const string LinkToken = "{link}";

    static string FormatBody(EmailData mail)
    {
        if (!mail.HasLink) return mail.body;
        string a = "<link=\"mail\"><color=#1d4fc4><u>" + mail.link.displayText + "</u></color></link>";
        return mail.body.Contains(LinkToken) ? mail.body.Replace(LinkToken, a) : mail.body + "\n\n" + a;
    }

    void RefreshLink()
    {
        OnLinkHoverExit();
        if (inlineLink) inlineLink.ResetHover();
    }

    // Cara 2: hover menampilkan alamat tujuan asli di bilah status pojok kiri bawah.
    void OnLinkHoverEnter()
    {
        var link = SelectedLink;
        if (link == null || !hoverTooltip) return;
        hoverTooltip.SetActive(true);
        hoverTooltipText.text = link.IsShortLink
            ? link.targetUrl + "<color=#9aa0aa>   (klik kanan: pratinjau bit.ly+)</color>"
            : link.targetUrl;
    }

    void OnLinkHoverExit()
    {
        if (hoverTooltip) hoverTooltip.SetActive(false);
    }

    // Cara 3: klik kanan pada tautan bit.ly membuka pratinjau bit.ly+ (tujuan asli tautan pendek).
    void OnLinkClick(UnityEngine.EventSystems.PointerEventData.InputButton button)
    {
        var link = SelectedLink;
        if (link == null) return;

        if (button == UnityEngine.EventSystems.PointerEventData.InputButton.Right)
        {
            if (link.IsShortLink)
            {
                OnLinkHoverExit();
                string code = link.targetUrl.Replace("https://", "").Replace("http://", "");
                linkPreview.ShowLink(code + "+", link);
            }
            else
            {
                popup.Show("Pratinjau bit.ly+",
                    "Pratinjau bit.ly+ hanya untuk tautan pendek bit.ly.\n\n" +
                    "Untuk tautan ini, arahkan kursor ke tautan dan baca alamat aslinya di pojok kiri bawah.",
                    "Mengerti", null);
            }
            return;
        }

        popup.Show("Tunggu Dulu!",
            "Jangan membuka tautan yang belum kamu yakini keamanannya.\n\n" +
            "Arahkan kursor ke tautan untuk melihat alamat aslinya di pojok kiri bawah. " +
            "Untuk tautan pendek <b>bit.ly</b>, klik kanan untuk melihat pratinjau tujuannya (bit.ly+).\n\n" +
            "Jika tautannya berbahaya, buang emailnya dengan tombol BUANG.",
            "Mengerti", null);
    }

    // ------------------------------------------------------------------ aksi 3 & 4: perangkat lunak
    void Scan()
    {
        scanned = true;
        RefreshSoftware();
    }

    void UpdateSoftware(int i)
    {
        softwareUpdated[i] = true;
        RefreshSoftware();
    }

    void ToggleFlag(int i)
    {
        softwareFlagged[i] = !softwareFlagged[i];
        RefreshSoftware();
    }

    void RefreshSoftware()
    {
        scanButton.interactable = !scanned;
        var scanLabel = scanButton.GetComponentInChildren<TMP_Text>();
        if (scanLabel)
        {
            scanLabel.text = scanned ? "Dipindai" : "Pindai";
            // Satu baris; "Dipindai" lebih panjang dari "Pindai" sehingga hurufnya mengecil, bukan terpotong di tengah kata.
            scanLabel.textWrappingMode = TextWrappingModes.NoWrap;
            if (!scanLabel.enableAutoSizing)
            {
                scanLabel.fontSizeMax = scanLabel.fontSize;
                scanLabel.fontSizeMin = Mathf.Min(8f, scanLabel.fontSize);
                scanLabel.enableAutoSizing = true;
            }
        }

        for (int i = 0; i < softwareEntries.Count; i++)
        {
            var d = scenario.software[i];
            var e = softwareEntries[i];
            e.nameText.text = (softwareFlagged[i] ? "<color=#c00000>[CELAH]</color> " : "") + d.name;

            bool updated = softwareUpdated[i];
            e.versionText.text = scanned
                // Nomor versi terbaru sengaja tidak ditampilkan, karena cepat usang dan akan salah saat game dimainkan nanti.
                ? (d.status == SoftwareStatus.Green ? "tidak ada pembaruan"
                    : updated ? "sudah diperbarui" : $"versi {d.installedVersion}  |  ada pembaruan")
                : "versi belum dipindai";
            if (e.descriptionText) e.descriptionText.text = scanned ? d.description : "Belum dipindai";

            e.marker.color = !scanned ? markerUnknown
                : updated ? markerGreen
                : d.status == SoftwareStatus.Green ? markerGreen : markerYellow;

            // Tombol Perbarui hanya muncul pada entri yang perlu diperbarui (Gambar 3.15b).
            e.updateButton.gameObject.SetActive(scanned && d.status != SoftwareStatus.Green);
            e.updateButton.interactable = !updated;
            if (e.updateLabel) e.updateLabel.text = updated ? "Diperbarui" : "Perbarui";
            OverlayUI.FitOneLine(e.updateLabel);

            if (e.background) e.background.color = softwareFlagged[i] ? entryFlaggedColor : entryNormalColor;
        }
    }

    // ------------------------------------------------------------------ HINT
    void ShowHint()
    {
        string body;
        switch (currentTab)
        {
            case Tab.Email:
                body = "<b>Lampiran:</b> periksa alamat pengirim, apakah domainnya resmi (ptmaju.co.id)? " +
                       "Waspadai lampiran berekstensi ganda (.pdf.exe), program (.exe, .js), arsip yang diminta dijalankan, " +
                       "atau dokumen bermakro (.docm) yang meminta \"Enable Content\".\n\n" +
                       "<b>Tautan di email</b> bisa diperiksa dengan tiga cara:\n" +
                       "1. <b>Lihat langsung</b> jika tautan sudah menampilkan alamat lengkapnya.\n" +
                       "2. <b>Arahkan kursor</b> ke tautan untuk melihat alamat aslinya di pojok kiri bawah.\n" +
                       "3. Jika tautannya <b>bit.ly</b>, <b>klik kanan</b> untuk melihat pratinjau tujuan aslinya (bit.ly+).\n" +
                       "Perhatikan nama domain utama dan domain aneh seperti .ru, .xyz, .top. HTTPS bukan bukti aman, karena situs palsu juga bisa memakainya.\n\n" +
                       "Buang email yang lampiran atau tautannya berbahaya dengan tombol <b>BUANG</b>.";
                break;
            default:
                body = "Tekan Pindai untuk memeriksa versi perangkat lunak.\n" +
                       "Hijau = sudah terbaru, Kuning = perlu diperbarui.\n\n" +
                       "Tidak semua yang kuning sama bahayanya. <b>Baca keterangannya:</b> celah kritis menyebut apa yang bisa " +
                       "dilakukan penyerang, misalnya masuk <b>tanpa login</b>, <b>menjalankan kode</b>, <b>membaca atau mencuri " +
                       "berkas</b>, atau makro yang <b>aktif otomatis</b>.\n\n" +
                       "Klik perangkat lunak yang celahnya kritis untuk menandainya sebagai [CELAH], lalu tekan Perbarui pada " +
                       "semua yang kuning.";
                break;
        }
        body += "\n\n<i>Ingat laporan awal:</i>\n" + scenario.incidentReport;
        popup.Show("Petunjuk", body, "Tutup", null);
    }

    // ------------------------------------------------------------------ FINISH
    void OnFinish()
    {
        var missing = new List<string>();
        for (int i = 0; i < emailOpened.Length; i++)
            if (!emailOpened[i]) { missing.Add("- Buka dan periksa semua email."); break; }
        if (!scanned) missing.Add("- Pindai perangkat lunak di tab Software.");

        if (missing.Count > 0)
        {
            popup.Show("Investigasi Belum Lengkap",
                "Selesaikan dulu langkah berikut sebelum menyimpulkan:\n\n" + string.Join("\n", missing),
                "Kembali", null);
            return;
        }

        var options = new List<KeyValuePair<string, System.Action>>();
        foreach (var o in database.methodOptions)
        {
            var method = o.method;
            if (wrongMethods.Contains(method)) continue; // sudah terbukti salah, tidak bisa dipilih dua kali
            options.Add(new KeyValuePair<string, System.Action>(o.label, () => Conclude(method)));
        }
        popup.Show("Kesimpulan Investigasi",
            "Berdasarkan temuanmu, bagaimana peretas masuk ke sistem perusahaan?" +
            (wrongMethods.Count == 0 ? "" : $"\n\n<b>Sudah terbukti salah:</b> {string.Join("; ", wrongMethods.Select(m => database.MethodLabel(m)))}.\n" +
                                            $"<b>Petunjuk:</b> {scenario.failHint}"),
            "Kembali Menyelidiki", null, options);
    }

    void Conclude(EntryMethod chosen)
    {
        if (chosen != scenario.correctMethod)
        {
            // Metode masuk belum ditemukan: -10 poin dan petunjuk. Pekerjaan pemain tetap tersimpan.
            wrongConclusions++;
            if (!wrongMethods.Contains(chosen)) wrongMethods.Add(chosen);
            penalty += WrongConclusionPenalty;
            popup.Show("Metode Masuk Belum Ditemukan",
                $"Kesimpulanmu belum tepat. Poin dikurangi {WrongConclusionPenalty}.\n\n<b>Petunjuk:</b> {scenario.failHint}\n\n" +
                "Pekerjaanmu tetap tersimpan. Periksa lagi buktinya, lalu tekan SELESAI untuk menyimpulkan ulang.",
                "Kembali Menyelidiki", null);
            return;
        }

        var summary = new StringBuilder();
        int score = 0;
        var items = new List<ResultScreen.Item>();
        void Add(bool ok, string category, string title, string detail) =>
            items.Add(new ResultScreen.Item { correct = ok, category = category, title = title, detail = detail });

        string reason = string.IsNullOrEmpty(scenario.methodReason) ? scenario.failHint : scenario.methodReason;
        Add(true, "Kesimpulan", "Metode masuk: " + database.MethodLabel(scenario.correctMethod), reason);
        if (wrongConclusions > 0)
            Add(false, "Kesimpulan", $"Kesimpulan salah {wrongConclusions}x (-{penalty} poin)",
                $"Pilihanmu: {string.Join("; ", wrongMethods.Select(m => database.MethodLabel(m)))}. " +
                $"Yang benar: {database.MethodLabel(scenario.correctMethod)}. {reason}");

        // Nilai sebanding dengan jawaban yang benar. Email baru dinilai jika pemain benar-benar memilah: membiarkan atau
        // membuang semuanya bukan keputusan, jadi nilainya 0.
        bool sorted = scenario.emails.Where((m, i) => m.malicious && emailTrashed[i]).Any() &&
                      scenario.emails.Where((m, i) => !m.malicious && !emailTrashed[i]).Any();
        int Share(int points, int right, int count) => count <= 0 ? points : Mathf.RoundToInt((float)points * right / count);
        string MailRule(int right, int count) => sorted ? $"{right} dari {count} benar" : "email belum dipilah";

        // Aksi 1: email. Setiap email dijelaskan, baik yang benar maupun yang salah.
        int emailRight = 0, emailCount = 0;
        var emailNotes = new StringBuilder();
        for (int i = 0; i < scenario.emails.Length; i++)
        {
            var mail = scenario.emails[i];
            if (mail.HasLink) continue; // dinilai di aksi 2
            bool ok = emailTrashed[i] == mail.malicious;
            emailCount++;
            if (ok) emailRight++;
            string action = mail.malicious ? "dibuang" : "disimpan";
            emailNotes.Append($"\n   {Mark(ok)} \"{mail.subject}\" {(ok ? action : "seharusnya " + action)}: {EmailDetail(mail, mail.reason, ok)}");
            Add(ok, "Periksa email", $"\"{mail.subject}\" {(ok ? action : "seharusnya " + action)}", EmailDetail(mail, mail.reason, ok));
        }
        int emailScore = sorted ? Share(EmailPoints, emailRight, emailCount) : 0;
        score += emailScore;
        summary.Append($"<b>1. Periksa email dan lampiran: {emailScore}/{EmailPoints}</b>{emailNotes}\n");

        // Aksi 2: tautan
        int linkRight = 0, linkCount = 0;
        var linkNotes = new StringBuilder();
        for (int i = 0; i < scenario.emails.Length; i++)
        {
            var mail = scenario.emails[i];
            if (!mail.HasLink) continue;
            bool ok = emailTrashed[i] == mail.malicious;
            linkCount++;
            if (ok) linkRight++;
            string action = mail.malicious ? "dibuang" : "disimpan";
            linkNotes.Append($"\n   {Mark(ok)} \"{mail.subject}\" (tautan \"{mail.link.displayText}\") " +
                             $"{(ok ? action : "seharusnya " + action)}: {EmailDetail(mail, mail.link.reason, ok)}");
            Add(ok, "Analisis tautan", $"\"{mail.subject}\" {(ok ? action : "seharusnya " + action)}",
                $"Tautan \"{mail.link.displayText}\": {EmailDetail(mail, mail.link.reason, ok)}");
        }
        int linkScore = sorted ? Share(LinkPoints, linkRight, linkCount) : 0;
        score += linkScore;
        summary.Append($"<b>2. Analisis tautan di email: {linkScore}/{LinkPoints}</b>{linkNotes}\n");

        // Aksi 3: periksa perangkat lunak (scan + update semua yang tidak hijau)
        var needUpdate = scenario.software.Select((s, i) => (s, i)).Where(x => x.s.status != SoftwareStatus.Green).ToList();
        var missed = needUpdate.Where(x => !softwareUpdated[x.i]).ToList();
        bool checkOk = scanned && missed.Count == 0;
        var checkNotes = new StringBuilder();
        if (checkOk)
            Add(true, "Periksa perangkat lunak", "Perangkat lunak lama sudah diperbarui",
                string.Join(", ", needUpdate.Select(x => $"{x.s.name} {x.s.installedVersion} ke {NewVersion(x.s)}")) +
                ". Versi lama menyimpan celah yang sudah diketahui peretas.");
        else if (!scanned)
            Add(false, "Periksa perangkat lunak", "Perangkat lunak belum dipindai",
                "Tanpa pemindaian, versi lama yang berbahaya tidak terlihat.");
        foreach (var x in missed)
            Add(false, "Periksa perangkat lunak", $"{x.s.name} {x.s.installedVersion} belum diperbarui",
                MissedUpdateDetail(x.s));
        if (checkOk)
            checkNotes.Append($"\n   {Mark(true)} Perangkat lunak berpenanda kuning sudah diperbarui: " +
                              string.Join(", ", needUpdate.Select(x => $"{x.s.name} {x.s.installedVersion} ke {NewVersion(x.s)}")) +
                              ". Versi lama menyimpan celah yang sudah diketahui peretas, sedangkan yang hijau sudah versi terbaru.");
        else if (!scanned)
            checkNotes.Append($"\n   {Mark(false)} Perangkat lunak belum dipindai, sehingga versi lama tidak terlihat.");
        foreach (var x in missed)
            checkNotes.Append($"\n   {Mark(false)} {x.s.name} {x.s.installedVersion} belum diperbarui. {MissedUpdateDetail(x.s)}");
        int checkRight = needUpdate.Count - missed.Count;
        int checkScore = scanned ? Share(SoftwareCheckPoints, checkRight, needUpdate.Count) : 0;
        score += checkScore;
        summary.Append($"<b>3. Periksa perangkat lunak: {checkScore}/{SoftwareCheckPoints}</b>{checkNotes}\n");

        // Aksi 4: identifikasi vulnerability (tandai yang berstatus Red; salah menandai mengurangi nilainya)
        int criticalCount = 0, found = 0, wrongFlags = 0;
        string criticalNames = ResultScreen.JoinNames(scenario.software.Where(x => x.status == SoftwareStatus.Red).Select(x => x.name));
        var vulnNotes = new StringBuilder();
        for (int i = 0; i < scenario.software.Length; i++)
        {
            var s = scenario.software[i];
            bool isVuln = s.status == SoftwareStatus.Red;
            bool ok = softwareFlagged[i] == isVuln;
            if (isVuln) criticalCount++;
            if (isVuln && ok) found++;
            if (!isVuln && !ok) wrongFlags++;
            if (isVuln)
            {
                string detail = ok ? s.description
                    : $"{s.description} Keterangan itu menyebut apa yang bisa dilakukan penyerang, jadi celahnya kritis. " +
                      "Klik perangkat lunak ini di daftar untuk menandainya sebagai [CELAH].";
                vulnNotes.Append($"\n   {Mark(ok)} {s.name} {(ok ? "ditandai sebagai celah" : "seharusnya ditandai sebagai celah")}: {detail}");
                Add(ok, "Identifikasi celah", $"{s.name} {(ok ? "ditandai sebagai celah" : "seharusnya ditandai sebagai celah")}", detail);
            }
            else if (!ok)
            {
                string detail = (s.status == SoftwareStatus.Yellow
                    ? "Keterangannya hanya menyebut ada pembaruan, tanpa cara penyerang masuk, jadi cukup diperbarui."
                    : "Penandanya hijau: versinya sudah terbaru dan aman.") + $" Yang memiliki celah kritis adalah {criticalNames}.";
                vulnNotes.Append($"\n   {Mark(false)} {s.name} seharusnya tidak ditandai. {detail}");
                Add(false, "Identifikasi celah", $"{s.name} seharusnya tidak ditandai", detail);
            }
        }
        // Menandai semuanya bernilai 0: tiap salah tanda mengurangi sebesar bagiannya di antara software yang bukan celah.
        int harmless = scenario.software.Length - criticalCount;
        float vulnShare = (criticalCount > 0 ? (float)found / criticalCount : 1f) - (harmless > 0 ? (float)wrongFlags / harmless : 0f);
        int vulnScore = Mathf.RoundToInt(VulnerabilityPoints * Mathf.Max(0f, vulnShare));
        string vulnRule = found < criticalCount ? "belum ditandai" : wrongFlags > 0 ? $"{wrongFlags} salah tanda" : "tepat";
        score += vulnScore;
        summary.Append($"<b>4. Identifikasi celah keamanan: {vulnScore}/{VulnerabilityPoints}</b>{vulnNotes}\n");

        if (penalty > 0)
            summary.Append($"\nPengurangan ({wrongConclusions}x kesimpulan salah): -{penalty}\n");

        int total = Mathf.Clamp(score - penalty, 0, 100);
        string body =
            $"<b>Metode masuk peretas:</b> {database.MethodLabel(scenario.correctMethod)}\n" +
            $"   {Mark(true)} Alasannya: {(string.IsNullOrEmpty(scenario.methodReason) ? scenario.failHint : scenario.methodReason)}\n\n" +
            summary +
            $"\n<b>Total Chapter 1: {total} / 100</b>";

        GameSession.Chapter1Score = total;
        GameSession.Chapter1Summary = body;
        // Kelalaian yang dibawa ke Chapter 3. Satu contoh sudah cukup, supaya akibatnya tetap ringan.
        GameSession.Chapter1KeptPhishing = scenario.emails.Where((m, i) => m.malicious && !emailTrashed[i]).Select(m => m.subject).FirstOrDefault() ?? "";
        GameSession.Chapter1OpenFlaw = needUpdate.Where(x => x.s.status == SoftwareStatus.Red && !softwareUpdated[x.i]).Select(x => x.s.name).FirstOrDefault() ?? "";
        string old = missed.Where(x => x.s.status == SoftwareStatus.Yellow).Select(x => x.s.name).FirstOrDefault() ?? "";
        GameSession.Chapter1OldSoftware = GameSession.Chapter1OpenFlaw == "" ? old : "";
        // Sisanya tidak memperparah serangan, tetapi tetap disebut supaya pemain tidak mengira semuanya benar.
        var others = GameSession.Chapter1OtherMistakes;
        others.Clear();
        if (wrongConclusions > 0) others.Add($"kesimpulan salah {wrongConclusions}x");
        for (int i = 0; i < scenario.emails.Length; i++)
            if (!scenario.emails[i].malicious && emailTrashed[i]) others.Add($"email aman \"{scenario.emails[i].subject}\" terbuang");
        if (old != "" && GameSession.Chapter1OpenFlaw != "") others.Add($"{old} belum diperbarui");
        for (int i = 0; i < scenario.software.Length; i++)
        {
            bool critical = scenario.software[i].status == SoftwareStatus.Red;
            if (softwareFlagged[i] && !critical) others.Add($"{scenario.software[i].name} salah ditandai sebagai celah");
            else if (critical && !softwareFlagged[i] && softwareUpdated[i]) others.Add($"celah di {scenario.software[i].name} tidak ditandai");
        }

        var report = new ResultScreen.Report { total = total, penalty = penalty, penaltyLabel = $"Kesimpulan salah {wrongConclusions}x" };
        report.AddCategory("Periksa email dan lampiran", emailScore, EmailPoints, MailRule(emailRight, emailCount));
        report.AddCategory("Analisis tautan di email", linkScore, LinkPoints, MailRule(linkRight, linkCount));
        report.AddCategory("Periksa perangkat lunak", checkScore, SoftwareCheckPoints, scanned ? $"{checkRight} dari {needUpdate.Count} diperbarui" : "belum dipindai");
        report.AddCategory("Identifikasi celah keamanan", vulnScore, VulnerabilityPoints, vulnRule);
        report.items.AddRange(items);
        GameSession.Chapter1Report = report;

        if (resultScreen) resultScreen.Show("Chapter 1 Selesai", report, "Lanjut ke Chapter 2", GoToNextChapter);
        else popup.Show("Chapter 1 Selesai", body, "Lanjut ke Chapter 2", GoToNextChapter);
    }

    /// <summary>Alasan sebuah email aman atau berbahaya; jika salah, ditambah pengirim dan akibat pilihan pemain.</summary>
    static string EmailDetail(EmailData mail, string reason, bool ok)
    {
        if (string.IsNullOrEmpty(reason)) reason = mail.reason;
        if (ok) return reason;
        bool hasFile = !string.IsNullOrEmpty(mail.attachmentName);
        string result = !mail.malicious ? "Kamu membuangnya, padahal email ini aman dan dibutuhkan."
            : mail.HasLink ? "Kamu menyimpannya, sehingga karyawan masih bisa membuka tautan itu dan datanya dicuri."
            : hasFile ? $"Kamu menyimpannya, sehingga karyawan masih bisa membuka {mail.attachmentName}."
            : "Kamu menyimpannya, sehingga karyawan masih bisa tertipu.";
        return $"{reason} Pengirim: {mail.senderAddress}. {result}";
    }

    /// <summary>Kenapa perangkat lunak ini perlu diperbarui dan caranya.</summary>
    static string MissedUpdateDetail(SoftwareData s) =>
        (s.status == SoftwareStatus.Red
            ? $"Celahnya kritis. {s.description}"
            : "Penandanya kuning, ada pembaruan. Versi lama bisa menyimpan celah yang sudah diketahui peretas.") +
        $" Tekan Perbarui di tab Software agar menjadi {NewVersion(s)}.";

    /// <summary>Versi setelah diperbarui. Hanya versi yang menutup celah kritis yang disebut angkanya, karena angka itu tidak berubah lagi.</summary>
    static string NewVersion(SoftwareData s) =>
        s.status == SoftwareStatus.Red ? $"versi {s.latestVersion} atau yang lebih baru" : "versi terbaru";

    /// <summary>Penanda hijau "Benar" atau merah "Salah" pada ringkasan keputusan.</summary>
    static string Mark(bool ok) => ok ? "<color=#1d7a32>Benar</color> -" : "<color=#b42318>Salah</color> -";

    void GoToNextChapter()
    {
        if (!string.IsNullOrEmpty(nextSceneName) && Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            SceneFade.LoadScene(nextSceneName);
            return;
        }
        Debug.LogWarning($"Scene \"{nextSceneName}\" belum ada di Build Profiles. Skor Chapter 1 = {GameSession.Chapter1Score}.");
        popup.Show("Chapter 2", $"Scene Chapter 2 belum tersedia.\nSkor Chapter 1 tersimpan: {GameSession.Chapter1Score}/100.", "Tutup", null);
    }
}
