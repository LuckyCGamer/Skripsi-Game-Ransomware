using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Chapter2
{
    /// <summary>
    /// Menghubungkan UI Chapter 2 (Gambar 3.16 dan 3.17) dengan aturan permainan di Chapter2Game (Gambar 3.8).
    /// </summary>
    public class Chapter2Controller : MonoBehaviour
    {
        [SerializeField] Chapter2Database database;

        [Header("Header")]
        [SerializeField] TMP_Text moneyText;
        [SerializeField] TMP_Text storageText;

        [Header("Navigasi")]
        [SerializeField] Button backupTab;
        [SerializeField] Button shopTab;
        [SerializeField] Button finishButton;
        [SerializeField] GameObject backupPanel;
        [SerializeField] GameObject shopPanel;
        [SerializeField] Color tabActiveColor = Color.white;
        [SerializeField] Color tabInactiveColor = new Color(0.75f, 0.75f, 0.75f);

        [Header("Backup Strategy")]
        [SerializeField] BackupCardView cardPrefab;
        [SerializeField] Transform cardContainer;

        [Header("Shop")]
        [SerializeField] ShopItemView shopItemPrefab;
        [SerializeField] Transform shopContainer;
        [SerializeField] ShopDetailView shopDetail;
        [SerializeField] Color itemNormalColor = Color.white;
        [SerializeField] Color itemSelectedColor = new Color(0.7f, 0.85f, 1f);

        [Header("Panduan (tombol Baca Panduan di detail item)")]
        [SerializeField] BookReader bookReader;
        [Tooltip("Buku yang dibuka dari item Rencana DR")]
        [SerializeField] KnowledgeBook drGuideBook;
        [Tooltip("Buku yang dibuka dari item Rencana IR")]
        [SerializeField] KnowledgeBook irGuideBook;

        [Header("Popup & alur")]
        [SerializeField] UIPopup popup;
        [Tooltip("Layar hasil bergaya skor game (opsional); jika kosong, hasil ditampilkan di popup")]
        [SerializeField] ResultScreen resultScreen;
        ResultScreen.Report report;
        [SerializeField] string nextSceneName = "UI_chapter3_scenario";

        readonly List<BackupCardView> cards = new List<BackupCardView>();
        readonly List<ShopItemView> shopItems = new List<ShopItemView>();
        Chapter2Game game;
        ShopItemView selectedItem;

        // Teks bar atas tetap satu baris dan mengecil bila tidak muat.
        static void FitOneLine(TMP_Text t)
        {
            if (!t) return;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Ellipsis;
            t.fontSizeMax = t.enableAutoSizing ? t.fontSizeMax : t.fontSize;
            t.fontSizeMin = Mathf.Min(7f, t.fontSizeMax);
            t.enableAutoSizing = true;
        }

        void Start()
        {
            game = new Chapter2Game(database);
            FitOneLine(moneyText);
            FitOneLine(storageText);

            ButtonTween.SetSound(backupTab, Sfx.Tab);
            ButtonTween.SetSound(shopTab, Sfx.Tab);
            backupTab.onClick.AddListener(() => ShowTab(false));
            shopTab.onClick.AddListener(() => ShowTab(true));
            finishButton.onClick.AddListener(OnFinish);
            shopDetail.buyButton.onClick.AddListener(BuySelected);
            if (shopDetail.guideButton) shopDetail.guideButton.onClick.AddListener(OpenGuide);

            HideSamples(cardContainer);
            foreach (var choice in game.Choices)
            {
                var card = Instantiate(cardPrefab, cardContainer);
                card.Show(choice, o => ChooseFrequency(choice, o), o => ChooseStorage(choice, o));
                cards.Add(card);
            }

            HideSamples(shopContainer);
            foreach (var data in database.shopItems)
            {
                if (!data) continue;
                var item = Instantiate(shopItemPrefab, shopContainer);
                item.Show(data);
                item.button.onClick.AddListener(() => SelectItem(item));
                shopItems.Add(item);
            }
            shopDetail.gameObject.SetActive(shopItems.Count > 0);
            if (shopItems.Count > 0) selectedItem = shopItems[0];

            ShowTab(false);
            Refresh();
            TutorialGuide.SetReplay(() => { if (!popup.IsOpen) PlayTutorial(true); });
            popup.Show("Chapter 2 - Persiapan Pertahanan", database.introduction, "Mulai", () => PlayTutorial(false));
        }

        // ------------------------------------------------------------------ tampilan
        long shownMoney = -1, shownStorage = -1; // untuk animasi saat nilai berubah

        void ShowTab(bool shop)
        {
            if (shopPanel.activeSelf != shop) UITween.FadeIn(shop ? shopPanel : backupPanel);
            backupPanel.SetActive(!shop);
            shopPanel.SetActive(shop);
            backupTab.targetGraphic.color = shop ? tabInactiveColor : tabActiveColor;
            shopTab.targetGraphic.color = shop ? tabActiveColor : tabInactiveColor;
        }

        // Resepsionis memandu layar persiapan (sekali; bisa diulang dari menu jeda).
        void PlayTutorial(bool force)
        {
            RectTransform R(Component c) => c ? (RectTransform)c.transform : null;
            var steps = new[]
            {
                new TutorialStep { text = "Sekarang waktunya bersiap sebelum serangan berikutnya. Aku jelaskan layarnya sebentar, ya." },
                new TutorialStep { text = "Ini sisa uangmu. Pilihan cadangan dan barang di Toko memakai uang ini, jadi belanjakan dengan bijak.",
                                   target = () => R(moneyText) },
                new TutorialStep { text = "Ini sisa penyimpanan. Semakin banyak dan semakin sering berkas dicadangkan, semakin banyak penyimpanan terpakai.",
                                   target = () => R(storageText) },
                new TutorialStep { text = "Tab Strategi Cadangan: tentukan cadangan untuk setiap berkas dan sistem penting.",
                                   target = () => R(backupTab), enter = () => ShowTab(false) },
                new TutorialStep { text = "Di setiap kartu, pilih seberapa sering dicadangkan dan di mana cadangannya disimpan. " +
                                          "Perhatikan biaya, penyimpanan, dan berapa banyak data yang bisa hilang.",
                                   target = () => TutorialGuide.Visible(cardContainer) },
                new TutorialStep { text = "Sekarang klik tab Toko. Di sana kamu bisa membeli penyimpanan tambahan, rencana " +
                                          "pemulihan bencana (DR) dan penanganan insiden (IR), serta perlengkapan lain.",
                                   target = () => R(shopTab), until = () => shopPanel.activeSelf },
                new TutorialStep { text = "Pilih barang untuk melihat penjelasannya di sini. Untuk rencana DR dan IR ada tombol Baca Panduan.",
                                   target = () => R(shopDetail) },
                new TutorialStep { text = "Kalau persiapan sudah selesai, tekan Selesai. Keputusanmu di sini menentukan nasib data di Chapter 3!",
                                   target = () => R(finishButton) },
                new TutorialStep { text = "Tekan Esc kalau mau menjeda atau mengulang tutorial ini. Semangat!" },
            };
            TutorialGuide.Play("chapter2", steps, null, force);
        }

        void Refresh()
        {
            if (shownMoney >= 0 && game.Money != shownMoney) UITween.Punch(moneyText);
            if (shownMoney >= 0 && game.Money < shownMoney) Sfx.Play(Sfx.Coin); // uang terpakai
            if (shownStorage >= 0 && game.StorageFree != shownStorage) UITween.Punch(storageText);
            shownMoney = game.Money;
            shownStorage = game.StorageFree;
            moneyText.text = "Sisa uang: " + Rupiah(game.Money);
            storageText.text = $"Sisa penyimpanan: {game.StorageFree} GB / {game.StorageTotal} GB";
            foreach (var card in cards) card.Refresh();
            foreach (var item in shopItems)
            {
                item.Refresh(game.IsOwned(item.Data), game.CanBuy(item.Data));
                item.background.color = item == selectedItem ? itemSelectedColor : itemNormalColor;
            }
            if (selectedItem)
                shopDetail.Show(selectedItem.Data, game.IsOwned(selectedItem.Data), game.CanBuy(selectedItem.Data));
        }

        // Objek contoh di scene hanya untuk melihat tata letak di Editor.
        static void HideSamples(Transform container)
        {
            foreach (Transform child in container) child.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ Backup Strategy
        void ChooseFrequency(BackupChoice choice, FrequencyOption option)
        {
            var result = game.SetFrequency(choice, option, out int missingGB);
            Refresh();
            if (result == ChoiceResult.OfflineDaily)
                ShowOfflineDaily(choice, "Ganti lokasi", option, null);
            else ShowChoiceResult(choice, result, missingGB, choice.storage);
        }

        void ShowChoiceResult(BackupChoice choice, ChoiceResult result, int missingGB, StorageOption storage)
        {
            if (result == ChoiceResult.NeedStorage)
            {
                popup.Show("Penyimpanan Tidak Cukup",
                    $"{choice.file.displayName} membutuhkan tambahan {missingGB} GB. Uangmu masih cukup untuk menambah penyimpanan.\n\n" +
                    "Beli penyimpanan di Toko, lalu pilih kembali.",
                    "Batal", null,
                    new[] { new KeyValuePair<string, Action>("Buka Toko", () => ShowTab(true)) });
            }
            else if (result == ChoiceResult.NoBudget)
            {
                popup.Show("Anggaran Tidak Cukup",
                    $"{choice.file.displayName} membutuhkan tambahan {missingGB} GB, tetapi sisa uang tidak cukup untuk menambah penyimpanan. " +
                    $"Poin dikurangi {Chapter2Game.NoBudgetPenalty}.\n\nPilih kembali berkas atau sistem yang akan dicadangkan.",
                    "Kembali", null);
            }
            else if (result == ChoiceResult.NoMoney && storage != null)
            {
                popup.Show("Uang Tidak Cukup",
                    $"Biaya {storage.label} untuk {choice.file.displayName} adalah {Rupiah(storage.cost)}, sedangkan sisa uangmu {Rupiah(game.Money)}.",
                    "Kembali", null);
            }
        }

        void ChooseStorage(BackupChoice choice, StorageOption option)
        {
            var result = game.SetStorage(choice, option, out int missingGB);
            Refresh();
            if (result == ChoiceResult.OfflineDaily)
                ShowOfflineDaily(choice, $"Offline, {choice.DailyFrequency?.label.ToLower()}", choice.DailyFrequency, option);
            else ShowChoiceResult(choice, result, missingGB, option);
        }

        /// <summary>Offline dan cadangan yang lebih sering dari sehari sekali tidak bisa digabung: jelaskan alasannya dan beri jalan keluar.</summary>
        void ShowOfflineDaily(BackupChoice choice, string action, FrequencyOption frequency, StorageOption storage)
        {
            popup.Show("Offline Hanya Sehari Sekali",
                "Media offline aman karena terputus dari jaringan. Akibatnya, staf harus memasang dan mencabutnya <b>secara manual</b>, " +
                "jadi salinannya hanya bisa dibuat sehari sekali.\n\n" +
                "Butuh cadangan setiap 4 jam? Pakai <b>Server Terpisah</b>, atau <b>Salinan Ganda</b> yang menambahkan salinan offline harian.",
                "Kembali", null,
                frequency == null ? null : new[] { new KeyValuePair<string, Action>(action, () =>
                {
                    var result = game.SetBoth(choice, frequency, storage, out int missingGB);
                    Refresh();
                    ShowChoiceResult(choice, result, missingGB, storage);
                }) });
        }

        // ------------------------------------------------------------------ Shop
        void SelectItem(ShopItemView item)
        {
            selectedItem = item;
            Refresh();
        }

        // Item Rencana DR membuka buku panduan DR, item Rencana IR membuka buku panduan IR.
        void OpenGuide()
        {
            if (!selectedItem || !bookReader) return;
            var book = selectedItem.Data.effect == ShopItemEffect.DisasterRecovery ? drGuideBook : irGuideBook;
            if (book) bookReader.OpenBook(book);
        }

        void BuySelected()
        {
            if (!selectedItem) return;
            game.Buy(selectedItem.Data);
            Refresh();
        }

        // ------------------------------------------------------------------ Finish
        void OnFinish()
        {
            var missing = game.MissingDecisions();
            if (missing.Count > 0)
            {
                popup.Show("Persiapan Belum Lengkap",
                    "Tentukan dulu keputusan berikut:\n\n" + string.Join("\n", missing), "Kembali", null);
                return;
            }

            string body = "Pemilihan berkas dan lokasi cadangan akan diselesaikan, dan keputusanmu tidak dapat diubah lagi.";
            var plans = game.MissingPlans();
            if (plans.Count > 0)
                body += $"\n\n<b>Belum disiapkan:</b> {string.Join(" dan ", plans)}. {game.MissingPlanDetail()}";
            popup.Show("Selesaikan Persiapan?", body, "Kembali", null,
                new[] { new KeyValuePair<string, Action>("Ya, selesaikan", Complete) });
        }

        void Complete()
        {
            report = new ResultScreen.Report();
            int score = game.CalculateScore(out string summary, report);

            // Dasar pemulihan data pada Chapter 3.
            GameSession.Chapter2Score = score;
            GameSession.Chapter2Summary = summary;
            GameSession.Chapter2Report = report;
            GameSession.Chapter2HasDisasterRecovery = game.HasDisasterRecovery;
            GameSession.Chapter2HasIncidentResponse = game.HasIncidentResponse;
            GameSession.Chapter2HasTraining = game.HasTraining;
            GameSession.Chapter2DetectMinutes = game.DetectMinutes;
            GameSession.Chapter2RestoreMultiplier = game.RestoreMultiplier;
            GameSession.Chapter2MoneyLeft = game.Money;
            GameSession.Chapter2Backups.Clear();
            foreach (var c in game.Choices)
                GameSession.Chapter2Backups.Add(new GameSession.BackupRecord
                {
                    fileName = c.file.displayName,
                    isBackedUp = c.IsBackedUp,
                    intervalHours = c.IsBackedUp ? c.frequency.intervalHours : 0,
                    locations = c.IsBackedUp ? c.storage.locations : new BackupLocation[0],
                    storageLabel = c.IsBackedUp ? c.storage.label : "",
                });

            ShowSummary();
        }

        void ShowSummary()
        {
            if (resultScreen && report != null) resultScreen.Show("Chapter 2 Selesai", report, "Lanjut ke Chapter 3", GoToNextChapter);
            else popup.Show("Chapter 2 Selesai", GameSession.Chapter2Summary, "Lanjut ke Chapter 3", GoToNextChapter);
        }

        void GoToNextChapter()
        {
            if (Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                SceneFade.LoadScene(nextSceneName);
                return;
            }
            // Kembali ke ringkasan supaya pemain tidak mengubah keputusan yang sudah dinilai.
            popup.Show("Chapter 3", $"Scene Chapter 3 belum tersedia.\nSkor Chapter 2 tersimpan: {GameSession.Chapter2Score}/100.",
                "Kembali ke Ringkasan", ShowSummary);
        }

        public static string Rupiah(int amount) =>
            "Rp" + amount.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
