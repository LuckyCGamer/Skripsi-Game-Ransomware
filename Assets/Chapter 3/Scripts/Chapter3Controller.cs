using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Chapter3
{
    /// <summary>
    /// Menghubungkan UI Chapter 3 (Gambar 3.18 dan 3.19) dengan aturan permainan di Chapter3Game (Gambar 3.9).
    /// </summary>
    public class Chapter3Controller : MonoBehaviour
    {
        [SerializeField] Chapter3Database database;

        [Header("Tab: File, Backup Protection, Activity")]
        [SerializeField] Button[] tabs;
        [SerializeField] GameObject[] panels;
        [SerializeField] Color tabActiveColor = new Color(0.57f, 1f, 0.45f);
        [SerializeField] Color tabInactiveColor = new Color(0.85f, 0.85f, 0.85f);

        [Header("Daftar")]
        [SerializeField] SystemCardView systemCardPrefab;
        [SerializeField] Transform systemContainer;
        [SerializeField] BackupServerCardView serverCardPrefab;
        [SerializeField] Transform serverContainer;
        [SerializeField] ActivityRowView activityRowPrefab;
        [SerializeField] Transform activityContainer;
        [SerializeField] GameObject activityEmptyText;

        [Header("Panel kanan")]
        [SerializeField] TMP_Text timeText;
        [SerializeField] Image containmentImage;
        [SerializeField] TMP_Text containmentText;
        [SerializeField] Color uncontainedColor = new Color(1f, 0.38f, 0.36f);
        [SerializeField] Color containedColor = new Color(0.5f, 0.9f, 0.5f);
        [SerializeField] Image staffBoxPrefab;
        [SerializeField] Transform staffContainer;
        [SerializeField] Color staffFreeColor = new Color(0.6f, 1f, 0.66f);
        [SerializeField] Color staffBusyColor = new Color(0.62f, 0.62f, 0.62f);
        [SerializeField] TMP_Text moneyText;
        [SerializeField] Button hireButton;

        [Header("Jendela Investigate Backup")]
        [SerializeField] GameObject backupWindow;
        [Tooltip("Judul jendela: nama sistem yang cadangannya sedang dilihat")]
        [SerializeField] TMP_Text backupWindowTitle;
        [SerializeField] Button investigateButton;
        [SerializeField] Button closeWindowButton;
        [SerializeField] BackupRowView backupRowPrefab;
        [SerializeField] Transform backupRowContainer;
        [Tooltip("Teks yang tampil jika sistem tidak punya cadangan")]
        [SerializeField] GameObject noBackupText;

        [Header("Informasi, popup & alur")]
        [SerializeField] TMP_Text logText;
        [SerializeField] UIPopup popup;
        [Tooltip("Layar hasil bergaya skor game (opsional); jika kosong, hasil ditampilkan di popup")]
        [SerializeField] ResultScreen resultScreen;
        ResultScreen.Report report;
        [SerializeField] string nextSceneName = "UI_final_result";
        [Tooltip("0 = serangan baru setiap permainan. Isi angka lain untuk mengulang serangan yang sama saat menguji (angkanya tampil di Console)")]
        [SerializeField] int forceSeed;

        const int MaxLogLines = 40;
        readonly List<string> log = new List<string>();
        readonly List<SystemCardView> systemCards = new List<SystemCardView>();
        readonly List<BackupServerCardView> serverCards = new List<BackupServerCardView>();
        readonly List<BackupRowView> backupRows = new List<BackupRowView>();
        readonly List<ActivityRowView> activityRows = new List<ActivityRowView>();
        GameObject activityHistoryHeader;
        TMP_Text activityHistoryLabel;
        int historyLabelState = -1;
        readonly List<Image> staffBoxes = new List<Image>();
        Chapter3Game game;
        SystemState selectedSystem;
        bool running;

        void Start()
        {
            // Scene dibuka langsung tanpa Chapter 2: semua sistem penting dicadangkan setiap 4 jam di server terpisah.
            bool standalone = GameSession.Chapter2Score < 0;
            var records = standalone
                ? database.systems.Where(s => s && s.backupSource).Select(s => new GameSession.BackupRecord
                    {
                        fileName = s.backupSource.displayName, isBackedUp = s.backupSource.isImportant, intervalHours = 4,
                        locations = new[] { Chapter2.BackupLocation.Separate }, storageLabel = "Server Terpisah",
                    }).ToList()
                : GameSession.Chapter2Backups;
            var readiness = new Readiness
            {
                hasIncidentResponse = standalone || GameSession.Chapter2HasIncidentResponse,
                hasDisasterRecovery = standalone || GameSession.Chapter2HasDisasterRecovery,
                hasTraining = !standalone && GameSession.Chapter2HasTraining,
                detectMinutes = standalone ? -1 : GameSession.Chapter2DetectMinutes,
                restoreMultiplier = standalone ? 1f : GameSession.Chapter2RestoreMultiplier,
                money = standalone ? database.testMoney : GameSession.Chapter2MoneyLeft,
                hasPrevention = GameSession.Chapter1Score >= 0,
                keptPhishing = GameSession.Chapter1KeptPhishing,
                openFlaw = GameSession.Chapter1OpenFlaw,
                oldSoftware = GameSession.Chapter1OldSoftware,
                otherMistakes = GameSession.Chapter1OtherMistakes,
            };
            // Serangan dan riwayat cadangan sepenuhnya acak dari satu angka (seed).
            int seed = forceSeed != 0 ? forceSeed : UnityEngine.Random.Range(1, int.MaxValue);
            var attack = Chapter3Generator.Generate(database, Chapter3Game.DetectMinuteFor(database, readiness),
                s => s.backupSource && records.Any(r => r.fileName == s.backupSource.displayName && r.isBackedUp && r.intervalHours > 0),
                new System.Random(seed), forceSeed != 0 ? null : GameSession.LastChapter3Opening,
                !string.IsNullOrEmpty(readiness.keptPhishing), Chapter3Game.SpreadFactorFor(database, readiness));
            GameSession.LastChapter3Opening = attack.Opening;
            Debug.Log($"Chapter 3: serangan acak, seed {seed}");
            game = new Chapter3Game(database, attack, records, readiness, seed);
            game.Logged += AddLog;

            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                ButtonTween.SetSound(tabs[i], Sfx.Tab);
                tabs[i].onClick.AddListener(() => ShowTab(index));
            }
            hireButton.onClick.AddListener(Hire);
            // Tombol Investigate Backup opsional (sudah dihapus dari scene; pemain memverifikasi cadangan satu per satu).
            if (investigateButton)
                investigateButton.onClick.AddListener(() => { if (selectedSystem != null) game.Investigate(selectedSystem); Refresh(); });
            closeWindowButton.onClick.AddListener(() => backupWindow.SetActive(false));

            BuildLists();
            backupWindow.SetActive(false);
            ShowTab(0);
            if (standalone) AddLog("Mode uji: data Chapter 2 tidak ada. Sistem penting dicadangkan setiap 4 jam di server terpisah.");
            game.Begin();
            Refresh();
            var encrypted = game.Systems.Where(s => s.isInfected).Select(s => s.data.displayName);
            TutorialGuide.SetReplay(() => { if (running && !popup.IsOpen) PlayTutorial(true); });
            popup.Show("Chapter 3 - Serangan Ransomware",
                $"Pesan tebusan muncul di komputer PT Maju Jaya! Serangan dimulai jam {Chapter3Game.Clock(game.AttackAbs)} dan baru terdeteksi <b>{game.DetectMinute} menit</b> kemudian. " +
                $"Sudah terenkripsi: <b>{string.Join(", ", encrypted)}</b>.\n\n" + database.introduction,
                "Tangani Serangan", () => ShowCarriedEffects(!standalone));
        }

        /// <summary>Sebelum bertindak, tunjukkan apa yang dibawa dari chapter sebelumnya dan efeknya pada serangan ini.</summary>
        void ShowCarriedEffects(bool fromChapter2)
        {
            string List(string heading, IEnumerable<(bool ok, string title, string detail)> items)
            {
                var lines = items.Select(x => $"- <color={(x.ok ? "#1d7a32" : "#b42318")}><b>{x.title}.</b></color> {x.detail}").ToList();
                return lines.Count == 0 ? "" : $"<b>{heading}</b>\n{string.Join("\n", lines)}";
            }
            var parts = new[] { List("Dari Chapter 1", game.Prevention()), fromChapter2 ? List("Dari Chapter 2", game.Preparation()) : "" }
                .Where(x => x.Length > 0).ToList();
            if (parts.Count == 0) AskResponse();
            else popup.Show("Akibat Keputusanmu", string.Join("\n\n", parts), "Lanjut", AskResponse);
        }

        void Update()
        {
            // Waktu berhenti selama popup terbuka.
            if (!running || popup.IsOpen) return;
            game.Tick(Time.deltaTime);
            Refresh();
            if (game.Finished && game.Activities.Count == 0) AskLeak();
        }

        // ------------------------------------------------------------------ tampilan
        void BuildLists()
        {
            HideSamples(systemContainer);
            foreach (var s in game.Systems)
            {
                var card = Instantiate(systemCardPrefab, systemContainer);
                card.Show(s);
                card.backupsButton.onClick.AddListener(() => OpenBackups(s));
                card.isolateButton.onClick.AddListener(() => { if (!CancelRunning(ActivityKind.Isolate, s)) game.Isolate(s); Refresh(); });
                card.reconnectButton.onClick.AddListener(() => { if (!CancelRunning(ActivityKind.Reconnect, s)) game.Reconnect(s); Refresh(); });
                systemCards.Add(card);
            }

            HideSamples(serverContainer);
            foreach (var s in game.Servers)
            {
                var card = Instantiate(serverCardPrefab, serverContainer);
                card.Show(s.data);
                card.isolateButton.onClick.AddListener(() => { if (!CancelRunning(ActivityKind.Isolate, s)) game.Isolate(s); Refresh(); });
                serverCards.Add(card);
            }

            HideSamples(backupRowContainer);

            HideSamples(activityContainer);
            HideSamples(staffContainer);
        }

        void CancelActivity(Activity a)
        {
            game.Cancel(a);
            Sfx.Play(Sfx.ActivityCancel);
            Refresh();
        }

        /// <summary>Tombol yang aktivitasnya sedang berjalan berfungsi sebagai tombol "Batal". True = klik sudah ditangani.</summary>
        bool CancelRunning(ActivityKind kind, object target)
        {
            var a = game.Running(kind, target);
            if (a == null) return false;
            if (a.CancelReady) CancelActivity(a);
            return true;
        }

        void ShowTab(int index)
        {
            if (!panels[index].activeSelf) UITween.FadeIn(panels[index]);
            for (int i = 0; i < tabs.Length; i++)
            {
                panels[i].SetActive(i == index);
                tabs[i].targetGraphic.color = i == index ? tabActiveColor : tabInactiveColor;
            }
            currentTab = index;
            if (game != null) RefreshBadges();
        }

        // ------------------------------------------------------------------ notifikasi tab
        // Tanda angka pada tab lain agar pemain tahu ada yang perlu dilihat di sana:
        //   File              : sistem terinfeksi yang belum ditangani (hanya jika rencana IR aktif, karena
        //                       tanpa rencana infeksi belum teridentifikasi),
        //   Backup Protection : server cadangan yang terenkripsi sejak tab ini terakhir dibuka,
        //   Activity          : aktivitas yang selesai sejak tab ini terakhir dibuka.
        const int FileTab = 0, BackupTab = 1, ActivityTab = 2;
        TabBadge[] badges;
        int currentTab, seenEncrypted, seenFinished, finishedTotal;

        void RefreshBadges()
        {
            if (badges == null)
            {
                badges = new TabBadge[tabs.Length];
                for (int i = 0; i < tabs.Length; i++) badges[i] = TabBadge.Attach(tabs[i]);
            }
            int encrypted = game.Servers.Count(s => s.encrypted);
            int finished = finishedTotal; // riwayat dibatasi 20, jadi dihitung terpisah
            if (currentTab == BackupTab) seenEncrypted = encrypted;
            if (currentTab == ActivityTab) seenFinished = finished;

            int infected = game.ResponseActivated ? game.Systems.Count(s => s.dormant || s.NeedsRestore || (s.outcome == Outcome.Failed && !s.isolated)) : 0;
            int[] counts = new int[tabs.Length];
            if (FileTab < counts.Length) counts[FileTab] = infected;
            if (BackupTab < counts.Length) counts[BackupTab] = encrypted - seenEncrypted + game.Servers.Count(s => game.ThreatLevel(s, out _) == 2 && !s.busy);
            if (ActivityTab < counts.Length) counts[ActivityTab] = finished - seenFinished;
            for (int i = 0; i < badges.Length; i++) badges[i].Set(i == currentTab ? 0 : counts[i]);
        }

        void Refresh()
        {
            for (int i = 0; i < systemCards.Count; i++) systemCards[i].Refresh(game.Systems[i], game, game.ResponseActivated, game.DormantMinutesLeft(game.Systems[i]));
            bool newThreat = false;
            for (int i = 0; i < serverCards.Count; i++) newThreat |= serverCards[i].Refresh(game.Servers[i], game);
            if (newThreat) Sfx.Play(Sfx.Alarm);
            RefreshBackupRows();

            RefreshActivities();

            while (staffBoxes.Count < game.StaffTotal) staffBoxes.Add(Instantiate(staffBoxPrefab, staffContainer));
            for (int i = 0; i < staffBoxes.Count; i++)
                staffBoxes[i].color = i < game.StaffFree ? staffFreeColor : staffBusyColor;
            hireButton.interactable = game.ContractorAvailable;
            if (shownMoney >= 0 && game.Money != shownMoney) UITween.Punch(moneyText);
            if (shownMoney >= 0 && game.Money < shownMoney) Sfx.Play(Sfx.Coin); // menyewa kontraktor
            shownMoney = game.Money;
            moneyText.text = "Sisa uang\n<b>" + Rupiah(game.Money) + "</b>";

            timeText.text = Chapter3Game.Clock(game.AttackAbs + Mathf.FloorToInt(game.AttackMinutes));
            containmentImage.color = game.Contained ? containedColor : uncontainedColor;
            containmentText.text = game.Contained ? "Terkendali" : "Belum Terkendali";
            OverlayUI.FitOneLine(containmentText);
            if (shownContained.HasValue && shownContained != game.Contained)
            {
                // Terkendali: berdenyut. Tidak terkendali lagi: bergetar sebagai peringatan.
                if (game.Contained) { UITween.Punch(containmentImage, 0.18f, 0.4f); Sfx.Play(Sfx.Correct); }
                else { UITween.Shake(containmentImage); Sfx.Play(Sfx.Alarm); }
            }
            shownContained = game.Contained;

            // Ransomware menyebar ke sistem atau server cadangan baru: alarm.
            int hit = game.Systems.Count(s => s.isInfected) + game.Servers.Count(s => s.encrypted);
            if (shownInfected >= 0 && hit > shownInfected) Sfx.Play(Sfx.Alarm);
            shownInfected = hit;
            RefreshBadges();
        }

        int shownInfected = -1;
        readonly HashSet<Activity> heardFinished = new HashSet<Activity>();

        long shownMoney = -1;
        bool? shownContained;
        readonly HashSet<Activity> animatedActivities = new HashSet<Activity>();

        // Tab Activity: aktivitas berjalan di atas, lalu riwayat aktivitas selesai (terbaru di atas).
        void RefreshActivities()
        {
            int running = game.Activities.Count, total = running + game.History.Count;
            if (!activityHistoryHeader)
            {
                activityHistoryHeader = Instantiate(activityEmptyText, activityContainer);
                activityHistoryHeader.name = "activity_history_header";
                activityHistoryLabel = activityHistoryHeader.GetComponentInChildren<TMP_Text>();
            }
            while (activityRows.Count < total)
            {
                var row = Instantiate(activityRowPrefab, activityContainer);
                row.cancelRequested = CancelActivity;
                activityRows.Add(row);
            }
            for (int i = 0; i < activityRows.Count; i++)
            {
                bool used = i < total;
                activityRows[i].gameObject.SetActive(used);
                if (!used) continue;
                var activity = i < running ? game.Activities[i] : game.History[i - running];
                activityRows[i].Refresh(activity);
                // Aktivitas baru muncul dengan animasi.
                if (i < running && animatedActivities.Add(activity))
                {
                    UITween.Appear(activityRows[i]);
                    Sfx.Play(Sfx.ActivityStart);
                }
                // Aktivitas selesai: bel jika berhasil, bunyi salah jika gagal (batal sudah berbunyi saat ditekan).
                if (i >= running && heardFinished.Add(activity) && !activity.cancelled)
                {
                    finishedTotal++;
                    Sfx.Play(activity.success ? Sfx.ActivityDone : Sfx.Wrong);
                }
            }
            // activity_empty adalah teks di atas panel (bukan bagian daftar), jadi saat ada riwayat
            // keterangan "tidak ada aktivitas" ditulis di judul riwayat agar tidak bertumpuk.
            bool hasHistory = game.History.Count > 0;
            activityEmptyText.SetActive(running == 0 && !hasHistory);
            activityHistoryHeader.SetActive(hasHistory);
            int labelState = running == 0 ? 0 : 1;
            if (hasHistory && activityHistoryLabel && labelState != historyLabelState)
            {
                historyLabelState = labelState;
                activityHistoryLabel.text = (running == 0 ? "Tidak ada aktivitas yang sedang berjalan.\n\n" : "")
                                            + "<b>Aktivitas selesai</b> (terbaru di atas)";
            }

            int index = 0;
            void Place(Transform t) { if (t.GetSiblingIndex() != index) t.SetSiblingIndex(index); index++; }
            for (int i = 0; i < running; i++) Place(activityRows[i].transform);
            Place(activityHistoryHeader.transform);
            for (int i = running; i < total; i++) Place(activityRows[i].transform);
        }

        // Jendela Investigate Backup: riwayat cadangan satu sistem, terbaru di atas.
        void OpenBackups(SystemState s)
        {
            selectedSystem = s;
            backupWindow.SetActive(true);
            Refresh();
        }

        void RefreshBackupRows()
        {
            if (selectedSystem == null || !backupWindow.activeSelf) return;
            var s = selectedSystem;
            if (backupWindowTitle)
                backupWindowTitle.text = s.data.displayName + (s.HasBackup ? $"\n<size=75%>{s.record.storageLabel}, setiap {s.record.intervalHours} jam</size>" : "");
            var entries = s.backups.AsEnumerable().Reverse().ToList();
            while (backupRows.Count < entries.Count)
            {
                var row = Instantiate(backupRowPrefab, backupRowContainer);
                row.verifyButton.onClick.AddListener(() => { if (!CancelRunning(ActivityKind.Verify, row.Entry)) game.Verify(selectedSystem, row.Entry); Refresh(); });
                row.restoreButton.onClick.AddListener(() => { if (!CancelRunning(ActivityKind.Restore, row.Entry)) AskRestore(selectedSystem, row.Entry); });
                backupRows.Add(row);
            }
            for (int i = 0; i < backupRows.Count; i++)
            {
                bool used = i < entries.Count;
                backupRows[i].gameObject.SetActive(used);
                if (used) backupRows[i].Refresh(entries[i], s, game);
            }
            noBackupText?.SetActive(entries.Count == 0);
            if (investigateButton) investigateButton.interactable = !s.busy && entries.Count > 0;
        }

        // Pesan dari Chapter3Game sudah diberi jam; pesan lain diberi jam saat ini.
        void AddLog(string message)
        {
            if (!message.StartsWith("["))
                message = $"[{Chapter3Game.Clock(game.AttackAbs + Mathf.FloorToInt(game.AttackMinutes))}] {message}";
            log.Insert(0, message); // terbaru di atas
            if (log.Count > MaxLogLines) log.RemoveAt(MaxLogLines);
            logText.text = string.Join("\n", log);
        }

        // Objek contoh di scene hanya untuk melihat tata letak di Editor.
        static void HideSamples(Transform container)
        {
            foreach (Transform child in container) child.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ aksi 1: Incident Response
        void AskResponse()
        {
            var options = new List<KeyValuePair<string, Action>>();
            foreach (var o in database.responseOptions)
            {
                var option = o;
                options.Add(new KeyValuePair<string, Action>(option.label, () => ChooseResponse(option)));
            }
            popup.Show("Tindakan Pertama", "Apa yang pertama kali kamu lakukan?", "", null, options);
        }

        void ChooseResponse(ResponseOption option)
        {
            string feedback = game.ChooseResponse(option);
            AddLog(game.ResponseActivated ? "Rencana IR diaktifkan. Sistem terinfeksi teridentifikasi."
                                          : "Penanganan berjalan tanpa rencana IR.");
            Refresh();
            // Sebelum jam berjalan, resepsionis memandu cara menangani serangan (sekali).
            popup.Show(game.ResponseActivated ? "Rencana IR Aktif" : "Tanpa Rencana IR", feedback, "Lanjut",
                () => PlayTutorial(false, () => running = true));
        }

        // Resepsionis memandu layar penanganan serangan. Waktu berhenti selama ia menjelaskan.
        void PlayTutorial(bool force, Action done = null)
        {
            RectTransform R(Component c) => c ? (RectTransform)c.transform : null;
            var steps = new[]
            {
                new TutorialStep { text = "Tenang, waktu berhenti selama aku bicara. Aku jelaskan cara menangani serangan ini." },
                new TutorialStep { text = "Tab Sistem berisi sistem-sistem perusahaan beserta statusnya.",
                                   target = () => R(tabs[0]), enter = () => ShowTab(0) },
                new TutorialStep { text = "Tekan Isolasi Sistem pada sistem TERINFEKSI. Yang MENCURIGAKAN juga, sebelum ikut terenkripsi! Setelah " +
                                          "terkendali, tekan Cadangan untuk memeriksa dan memulihkan cadangannya.",
                                   target = () => TutorialGuide.Visible(systemContainer) },
                new TutorialStep { text = "Sistem yang masih sehat jangan diisolasi, karena perusahaan rugi selama sistem itu terputus. Kalau " +
                                          "terlanjur, tekan Sambungkan Lagi.",
                                   target = () => TutorialGuide.Visible(systemContainer) },
                new TutorialStep { text = game.ShowsRto
                                       ? "RTO adalah batas waktu sistem boleh berhenti. Pulihkan dulu yang RTO-nya paling pendek!"
                                       : "Baca keterangan tiap sistem. Pulihkan dulu yang paling dibutuhkan perusahaan!",
                                   target = () => TutorialGuide.Visible(systemContainer) },
                new TutorialStep { text = "Klik tab Server Cadangan untuk melihat server cadangan.",
                                   target = () => R(tabs[1]), until = () => panels[1].activeSelf },
                new TutorialStep { text = "Ini server cadangan. Kalau ada yang TERANCAM, isolasi sebelum cadanganmu ikut terenkripsi.",
                                   target = () => TutorialGuide.Visible(serverContainer) },
                new TutorialStep { text = "Sekarang klik tab Aktivitas.",
                                   target = () => R(tabs[2]), until = () => panels[2].activeSelf },
                new TutorialStep { text = "Tab Aktivitas menunjukkan pekerjaan staf IT yang sedang berjalan beserta langkah-langkahnya.",
                                   target = () => TutorialGuide.Visible(activityContainer) },
                new TutorialStep { text = "Kotak-kotak ini adalah staf IT. Setiap tindakan memakai satu staf yang sedang bebas.",
                                   target = () => R(staffContainer), enter = () => ShowTab(0) },
                new TutorialStep { text = "Kekurangan staf? Sewa kontraktor dengan sisa uang dari Chapter 2.",
                                   target = () => R(hireButton) },
                new TutorialStep { text = "Ini jam sekarang. Semakin lama serangan dibiarkan, semakin besar kerugiannya.",
                                   target = () => R(timeText) },
                new TutorialStep { text = "Status ini berubah hijau saat serangan sudah terkendali.",
                                   target = () => R(containmentImage) },
                new TutorialStep { text = "Waktu berjalan lagi setelah ini. Bergeraklah cepat!" },
            };
            TutorialGuide.Play("chapter3", steps, done, force);
        }

        void Hire()
        {
            if (!game.CanHire)
            {
                popup.Show("Uang Tidak Cukup",
                    $"Biaya kontraktor adalah {Rupiah(database.contractorCost)}, sedangkan sisa uangmu {Rupiah(game.Money)}.",
                    "Kembali", null);
                return;
            }
            popup.Show("Sewa Kontraktor",
                $"Kontraktor menambah satu tenaga IT dengan biaya {Rupiah(database.contractorCost)}. Sisa uangmu {Rupiah(game.Money)}.",
                "Batal", null,
                new[] { new KeyValuePair<string, Action>("Gunakan kontraktor", () => { game.Hire(); Refresh(); }) });
        }

        // ------------------------------------------------------------------ aksi 3 dan 4: pemulihan
        void AskRestore(SystemState s, BackupEntry b)
        {
            switch (game.CanRestore(s, b))
            {
                case RestoreCheck.NotNeeded:
                    popup.Show("Tidak Perlu Dipulihkan", s.data.displayName + " tidak terinfeksi atau sudah selesai ditangani.", "Kembali", null);
                    return;
                case RestoreCheck.NotContained:
                    popup.Show("Serangan Belum Terkendali",
                        "Isolasi dulu semua sistem yang terinfeksi dan mencurigakan. Memulihkan data saat ransomware masih menyebar akan membuat data terenkripsi lagi.",
                        "Kembali", null);
                    return;
                case RestoreCheck.Unusable:
                case RestoreCheck.Busy:
                    return;
            }
            string body = $"Pulihkan {s.data.displayName} dari cadangan <b>{game.TimeLabel(b.minute)}</b>? " +
                          $"Data setelah waktu itu hilang ({game.DataGapText(b)}). Lama pemulihan sekitar {Mathf.CeilToInt(game.RestoreSeconds(b))} detik.";
            if (game.StateOf(b) == BackupState.Unknown)
                body += "\n\n<b>Cadangan ini belum diverifikasi.</b> Jika ternyata rusak, pemulihan gagal, waktu terbuang, dan kerugian bertambah.";
            if (game.FirstRestored == null)
                body += "\n\nIni adalah sistem yang kamu pulihkan <b>lebih dulu</b>. " +
                        (game.ShowsRto ? "Utamakan yang RTO-nya paling pendek." : "Utamakan yang paling dibutuhkan perusahaan.");
            popup.Show("Pulihkan Cadangan", body, "Batal", null,
                new[] { new KeyValuePair<string, Action>("Ya, pulihkan", () => { game.Restore(s, b); Refresh(); }) });
        }

        // ------------------------------------------------------------------ pencurian data
        /// <summary>Cadangan memulihkan data, tetapi tidak membatalkan kebocoran: pemain memutuskan cara menghadapinya sebelum hasil ditampilkan.</summary>
        void AskLeak()
        {
            if (!game.CanAskLeak) { ShowResult(); return; }
            running = false;
            backupWindow.SetActive(false);
            Sfx.Play(Sfx.Wrong);
            popup.Show("Peretas Mencuri Data", database.leakStory, "", null, database.leakOptions.Select(option =>
                new KeyValuePair<string, Action>(option.label, () =>
                {
                    game.ChooseLeak(option);
                    Refresh();
                    popup.Show(option.resultTitle, $"{option.consequence}\n\n<b>Kerugian bertambah {Rupiah(game.LeakLoss)}</b>: {game.LeakCost(option)}.",
                        "Lihat Hasil", ShowResult);
                })).ToList());
        }

        // ------------------------------------------------------------------ hasil
        void ShowResult()
        {
            running = false;
            backupWindow.SetActive(false);
            report = new ResultScreen.Report();
            GameSession.Chapter3Score = game.CalculateScore(out GameSession.Chapter3Summary, report);
            GameSession.Chapter3Report = report;

            // Sebelum skor, jelaskan kenapa perusahaan rugi sebesar ini (juga saat pemulihan berhasil).
            Sfx.Play(game.Recovered ? Sfx.Correct : Sfx.Wrong);
            // Laporan bergambar; teks lengkap tetap ada di tombol "Rincian".
            LossReportView view = null;
            view = LossReportView.Show(game, () =>
            {
                view.SetVisible(false);
                popup.Show(game.Recovered ? "Pemulihan Berhasil - Laporan Kerugian" : "Pemulihan Gagal - Laporan Kerugian",
                    game.LossBreakdown(), "Kembali", () => view.SetVisible(true));
            }, ShowSummary);
        }

        void ShowSummary()
        {
            if (resultScreen && report != null) resultScreen.Show("Chapter 3 Selesai", report, "Lanjut ke Hasil Akhir", GoToFinalResult);
            else popup.Show("Chapter 3 Selesai", GameSession.Chapter3Summary, "Lanjut ke Hasil Akhir", GoToFinalResult);
        }

        void GoToFinalResult()
        {
            if (Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                SceneFade.LoadScene(nextSceneName);
                return;
            }
            popup.Show("Hasil Akhir", $"Layar hasil akhir belum tersedia.\nSkor Chapter 3 tersimpan: {GameSession.Chapter3Score}/100.",
                "Kembali ke Ringkasan", ShowSummary);
        }

        public static string Rupiah(long amount) =>
            "Rp" + amount.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
