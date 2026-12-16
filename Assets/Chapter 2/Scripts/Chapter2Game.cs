using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Chapter2
{
    public enum ChoiceResult
    {
        Accepted,
        NeedStorage, // storage kurang, uang cukup untuk menambah storage
        NoBudget,    // storage kurang dan uang juga kurang (-5 poin)
        NoMoney,     // uang tidak cukup untuk biaya lokasi penyimpanan
        OfflineDaily, // salinan offline tidak bisa dibuat lebih sering dari sehari sekali
    }

    /// <summary>Keputusan pemain untuk satu berkas/sistem. null = belum dipilih.</summary>
    public class BackupChoice
    {
        public Chapter2BackupStrategy file;
        public FrequencyOption frequency;
        public StorageOption storage;

        public bool IsBackedUp => frequency != null && frequency.isBackup;
        public int StorageNeeded => StorageFor(frequency, storage);
        public int Cost => IsBackedUp && storage != null ? storage.cost : 0;

        /// <summary>Frekuensi tersering yang masih bisa dipakai salinan offline (sehari sekali).</summary>
        public FrequencyOption DailyFrequency => file.frequencyOptions
            .Where(o => o.isBackup && o.intervalHours >= StorageOption.OfflineIntervalHours).OrderBy(o => o.intervalHours).FirstOrDefault();

        /// <summary>Ukuran data x pengali frekuensi untuk tiap salinan; salinan offline selalu memakai pengali harian.</summary>
        public int StorageFor(FrequencyOption f, StorageOption s)
        {
            if (f == null || !f.isBackup) return 0;
            if (s == null || s.locations.Length == 0) return Mathf.CeilToInt(file.sizeGB * f.storageMultiplier);
            float daily = Mathf.Min(f.storageMultiplier, DailyFrequency?.storageMultiplier ?? f.storageMultiplier);
            return Mathf.CeilToInt(file.sizeGB * s.locations.Sum(l => l == BackupLocation.Offline ? daily : f.storageMultiplier));
        }
    }

    /// <summary>
    /// Aturan Chapter 2 (Gambar 3.8), tanpa UI:
    ///   Pilih berkas/sistem penting (+30), frekuensi (4 jam +25 / 24 jam +10), pemilihan selesai (+15),
    ///   lokasi (berbeda/offsite +20 / terhubung +5), DR dan IR (+10). Storage dan uang tidak cukup: -5.
    /// Poin berkas penting 10 per berkas (dikurangi 10 per berkas tidak perlu), DR dan IR masing-masing 5, frekuensi dan lokasi sebanding dengan jumlah berkas penting yang dicadangkan (mis. 1 dari 3 = sepertiga).
    /// Item kesiapan (pelatihan, monitoring, infrastruktur DR) tidak memberi poin, tetapi membantu pada Chapter 3.
    /// </summary>
    public class Chapter2Game
    {
        public const int SelectionPoints = 30;
        public const int SelectionDonePoints = 15;
        public const int PlanPoints = 10;
        public const int NoBudgetPenalty = 5;

        readonly Chapter2Database database;
        readonly HashSet<Chapter2ShopItem> owned = new HashSet<Chapter2ShopItem>();
        int spentOnItems;
        int noBudgetCount;
        /// <summary>Pilihan yang ditolak karena storage dan uang kurang, untuk penjelasan skor.</summary>
        readonly List<string> noBudgetChoices = new List<string>();

        public readonly List<BackupChoice> Choices = new List<BackupChoice>();
        public int StorageTotal { get; private set; }
        public bool HasDisasterRecovery { get; private set; }
        public bool HasIncidentResponse { get; private set; }
        public bool HasTraining { get; private set; }
        /// <summary>Menit sampai serangan terdeteksi; -1 = tanpa monitoring.</summary>
        public int DetectMinutes { get; private set; } = -1;
        public float RestoreMultiplier { get; private set; } = 1f;

        public int StorageUsed => Choices.Sum(c => c.StorageNeeded);
        public int StorageFree => StorageTotal - StorageUsed;
        public int Money => database.startingMoney - spentOnItems - Choices.Sum(c => c.Cost);

        public Chapter2Game(Chapter2Database database)
        {
            this.database = database;
            StorageTotal = database.startingStorageGB;
            foreach (var file in database.backupStrategies)
                if (file) Choices.Add(new BackupChoice { file = file });
        }

        // ------------------------------------------------------------------ Backup Strategy
        public ChoiceResult SetFrequency(BackupChoice choice, FrequencyOption option, out int missingGB)
        {
            var storage = option.isBackup ? choice.storage : null;
            return Apply(choice, option, storage, out missingGB);
        }

        public ChoiceResult SetStorage(BackupChoice choice, StorageOption option, out int missingGB)
        {
            missingGB = 0;
            if (!choice.IsBackedUp) return ChoiceResult.Accepted;
            return Apply(choice, choice.frequency, option, out missingGB);
        }

        /// <summary>Pilih frekuensi dan lokasi sekaligus, untuk jalan keluar dari pilihan Offline yang tidak cocok.</summary>
        public ChoiceResult SetBoth(BackupChoice choice, FrequencyOption f, StorageOption s, out int missingGB) =>
            Apply(choice, f, s, out missingGB);

        ChoiceResult Apply(BackupChoice choice, FrequencyOption f, StorageOption s, out int missingGB)
        {
            missingGB = 0;
            if (s != null && !s.Supports(f)) return ChoiceResult.OfflineDaily;
            int extraGB = choice.StorageFor(f, s) - choice.StorageNeeded;
            missingGB = extraGB - StorageFree;
            if (extraGB > 0 && missingGB > 0)
            {
                if (CanAffordStorage(missingGB)) return ChoiceResult.NeedStorage;
                noBudgetCount++;
                string rejected = $"{choice.file.displayName} {f.label}{(s != null ? ", " + s.label : "")} (kurang {missingGB} GB)";
                if (!noBudgetChoices.Contains(rejected)) noBudgetChoices.Add(rejected);
                return ChoiceResult.NoBudget;
            }
            int newCost = f != null && f.isBackup && s != null ? s.cost : 0;
            if (newCost - choice.Cost > Money) return ChoiceResult.NoMoney;

            choice.frequency = f;
            choice.storage = s;
            return ChoiceResult.Accepted;
        }

        /// <summary>Apakah sisa uang cukup untuk membeli tambahan storage sebesar ini (boleh beberapa item).</summary>
        bool CanAffordStorage(int missingGB)
        {
            var items = database.shopItems.Where(i => i && i.effect == ShopItemEffect.AddStorage && i.storageGB > 0).ToArray();
            var cheapest = new long[missingGB + 1]; // biaya termurah untuk memperoleh minimal n GB
            for (int gb = 1; gb <= missingGB; gb++)
            {
                cheapest[gb] = long.MaxValue;
                foreach (var item in items)
                {
                    long rest = cheapest[Mathf.Max(0, gb - item.storageGB)];
                    if (rest != long.MaxValue) cheapest[gb] = System.Math.Min(cheapest[gb], rest + item.price);
                }
            }
            return cheapest[missingGB] <= Money;
        }

        // ------------------------------------------------------------------ Shop
        public bool IsOwned(Chapter2ShopItem item) => owned.Contains(item);
        public bool CanBuy(Chapter2ShopItem item) => !IsOwned(item) && item.price <= Money;

        public bool Buy(Chapter2ShopItem item)
        {
            if (!CanBuy(item)) return false;
            spentOnItems += item.price;
            if (item.effect != ShopItemEffect.AddStorage) owned.Add(item); // selain storage hanya dibeli sekali
            switch (item.effect)
            {
                case ShopItemEffect.AddStorage: StorageTotal += item.storageGB; break;
                case ShopItemEffect.DisasterRecovery: HasDisasterRecovery = true; break;
                case ShopItemEffect.IncidentResponse: HasIncidentResponse = true; break;
                case ShopItemEffect.Training: HasTraining = true; break;
                case ShopItemEffect.Monitoring:
                    DetectMinutes = DetectMinutes < 0 ? item.detectMinutes : Mathf.Min(DetectMinutes, item.detectMinutes);
                    break;
                case ShopItemEffect.RecoverySite: RestoreMultiplier = Mathf.Min(RestoreMultiplier, item.restoreMultiplier); break;
            }
            return true;
        }

        // ------------------------------------------------------------------ Finish
        /// <summary>Keputusan yang belum diambil; kosong berarti siap diselesaikan.</summary>
        public List<string> MissingDecisions()
        {
            var missing = new List<string>();
            foreach (var c in Choices)
            {
                if (c.frequency == null) missing.Add($"- {c.file.displayName}: pilih Frekuensi Cadangan.");
                else if (c.IsBackedUp && c.storage == null) missing.Add($"- {c.file.displayName}: pilih Lokasi Cadangan.");
            }
            return missing;
        }

        /// <summary>Penanda hijau "Benar" atau merah "Salah" pada ringkasan keputusan.</summary>
        static string Mark(bool ok) => ok ? "<color=#1d7a32>Benar</color> -" : "<color=#b42318>Salah</color> -";

        static string Sentence(string text) => string.IsNullOrEmpty(text) ? "" : char.ToUpper(text[0]) + text.Substring(1);

        /// <summary>Kenapa memilih berkas ini benar atau salah, dan akibatnya.</summary>
        static string SelectionDetail(BackupChoice c, bool ok, int points)
        {
            string why = Sentence(c.file.reason);
            if (ok) return why;
            return why + (c.file.isImportant
                ? " Tanpa cadangan, datanya tidak bisa dipulihkan jika terenkripsi di Chapter 3. Poin frekuensi dan lokasi juga berkurang."
                : $" Cadangannya memakai {c.StorageNeeded} GB penyimpanan yang lebih berguna untuk berkas penting. Poin berkurang {points}.");
        }

        static string FrequencyDetail(BackupChoice c, FrequencyOption best, bool ok)
        {
            string loss = $"Dengan cadangan {c.frequency.label.ToLower()}, data yang hilang bisa sampai {c.frequency.intervalHours} jam terakhir.";
            if (ok) return loss;
            return c.file.isImportant
                ? $"{loss} Pilih {best.label} agar yang hilang paling banyak {best.intervalHours} jam." +
                  (c.storage != null && !c.storage.Supports(best) ? " Offline hanya bisa sehari sekali, jadi pakai Server Terpisah atau Salinan Ganda." : "")
                : "Berkas ini seharusnya tidak dicadangkan. Karena dicadangkan, frekuensinya ikut dinilai dan menurunkan poin.";
        }

        static string InChapter3(BackupChoice c)
        {
            string effect = GameSession.LocationEffect(c.storage.locations);
            return "Di Chapter 3, " + char.ToLower(effect[0]) + effect.Substring(1);
        }

        static string LocationDetail(BackupChoice c, bool ok)
        {
            if (ok)
                return InChapter3(c);
            return c.file.isImportant
                ? $"{InChapter3(c)} Pilih Server Terpisah, Offline, atau Salinan Ganda."
                : "Berkas ini seharusnya tidak dicadangkan. Karena dicadangkan, lokasinya ikut dinilai dan menurunkan poin.";
        }

        /// <summary>Rencana yang belum dibeli, kegunaannya, dan nama itemnya di Shop.</summary>
        public string MissingPlanDetail()
        {
            string Item(ShopItemEffect e) => database.shopItems.Where(i => i && i.effect == e).Select(i => i.displayName).FirstOrDefault() ?? "rencana ini";
            var text = new List<string>();
            if (!HasDisasterRecovery) text.Add($"Dengan DR, pemulihan {GameSession.DisasterRecoveryPercent}% lebih cepat di Chapter 3.");
            if (!HasIncidentResponse) text.Add("Tanpa IR, sistem terinfeksi di Chapter 3 tidak ditandai dan 20 poin di sana hilang.");
            var items = new List<string>();
            if (!HasDisasterRecovery) items.Add(Item(ShopItemEffect.DisasterRecovery));
            if (!HasIncidentResponse) items.Add(Item(ShopItemEffect.IncidentResponse));
            return $"{string.Join(" ", text)} Beli {ResultScreen.JoinNames(items)} di Toko.";
        }

        /// <param name="report">Diisi kategori dan kartu keputusan untuk layar hasil (opsional).</param>
        public int CalculateScore(out string summary, ResultScreen.Report report = null)
        {
            var r = report ?? new ResultScreen.Report();
            var s = new StringBuilder();
            var backedUp = Choices.Where(c => c.IsBackedUp).ToList();
            int score = 0;

            // Pilih berkas/sistem penting: tiap berkas penting yang dicadangkan menambah poin yang sama besar (10 dari 30),
            // tiap berkas tidak penting yang ikut dicadangkan mengurangi sebesar itu. Tanpa pengurangan, mencadangkan semuanya bernilai penuh.
            int importantTotal = Choices.Count(c => c.file.isImportant);
            int importantDone = backedUp.Count(c => c.file.isImportant);
            int unneeded = backedUp.Count - importantDone;
            int perFile = importantTotal > 0 ? SelectionPoints / importantTotal : 0;
            int selection = importantTotal > 0 ? Mathf.Max(0, Mathf.RoundToInt((float)SelectionPoints * (importantDone - unneeded) / importantTotal)) : 0;
            score += selection;
            s.Append($"<b>1. Pilih berkas/sistem penting: {selection}/{SelectionPoints}</b>\n");
            foreach (var c in Choices)
            {
                bool ok = c.IsBackedUp == c.file.isImportant;
                string action = c.file.isImportant ? "dicadangkan" : "tidak dicadangkan";
                s.Append($"   {Mark(ok)} {c.file.displayName} {(ok ? action : "seharusnya " + action)}: {SelectionDetail(c, ok, perFile)}\n");
                r.Add(ok, "Pilih berkas penting", $"{c.file.displayName} {(ok ? action : "seharusnya " + action)}", SelectionDetail(c, ok, perFile));
            }

            // Frekuensi dan lokasi memakai pilihan terendah di antara berkas yang dicadangkan, lalu dikalikan
            // bagian berkas penting yang dicadangkan. Tanpa ini, mencadangkan satu berkas saja memberi nilai penuh.
            int Covered(int points) => importantTotal > 0 ? Mathf.RoundToInt((float)points * importantDone / importantTotal) : points;
            bool partial = importantDone < importantTotal;
            string coverageRule = partial ? $"{importantDone} dari {importantTotal} berkas penting" : "dari pilihan terendah";
            string coverageNote = partial
                ? $"   Nilai dihitung untuk {importantDone} dari {importantTotal} berkas penting yang dicadangkan.\n" : "";

            int frequency = backedUp.Count > 0 ? Covered(backedUp.Min(c => c.frequency.points)) : 0;
            int frequencyMax = Max(c => c.file.frequencyOptions.Select(o => o.points));
            score += frequency;
            s.Append($"<b>2. Frekuensi pencadangan: {frequency}/{frequencyMax}</b>\n{coverageNote}");
            foreach (var c in backedUp)
            {
                var best = c.file.frequencyOptions.OrderByDescending(o => o.points).First();
                bool ok = c.frequency.points >= best.points;
                s.Append($"   {Mark(ok)} {c.file.displayName}: {c.frequency.label}. {FrequencyDetail(c, best, ok)}\n");
                r.Add(ok, "Frekuensi pencadangan", $"{c.file.displayName}: {c.frequency.label}" + (ok || !c.file.isImportant ? "" : $" (terbaik: {best.label})"),
                      FrequencyDetail(c, best, ok));
            }
            string important = ResultScreen.JoinNames(Choices.Where(c => c.file.isImportant).Select(c => c.file.displayName));
            if (backedUp.Count == 0)
            {
                s.Append($"   {Mark(false)} Tidak ada berkas yang dicadangkan.\n");
                r.Add(false, "Frekuensi pencadangan", "Tidak ada berkas yang dicadangkan", $"Seharusnya cadangkan {important}, masing-masing setiap 4 jam.");
            }

            int done = backedUp.Count > 0 ? SelectionDonePoints : 0;
            score += done;
            s.Append($"<b>3. Pemilihan berkas selesai: {done}/{SelectionDonePoints}</b>\n");
            s.Append(done > 0
                ? $"   {Mark(true)} Semua berkas sudah ditentukan frekuensi dan lokasinya sebelum persiapan diselesaikan.\n"
                : $"   {Mark(false)} Tidak ada berkas yang dicadangkan, sehingga tidak ada data yang bisa dipulihkan.\n");

            if (done == 0)
                r.Add(false, "Pemilihan berkas", "Semua berkas dibiarkan tanpa cadangan",
                      $"Jika {important} terenkripsi di Chapter 3, tidak ada data yang bisa dipulihkan.");

            int location = backedUp.Count > 0 ? Covered(backedUp.Min(c => c.storage.points)) : 0;
            int locationMax = Max(c => c.file.storageOptions.Select(o => o.points));
            score += location;
            s.Append($"<b>4. Lokasi server cadangan: {location}/{locationMax}</b>\n{coverageNote}");
            foreach (var c in backedUp)
            {
                var best = c.file.storageOptions.OrderByDescending(o => o.points).First();
                bool ok = c.storage.points >= best.points;
                s.Append($"   {Mark(ok)} {c.file.displayName}: {c.storage.label}. {LocationDetail(c, ok)}\n");
                r.Add(ok, "Lokasi server cadangan", $"{c.file.displayName}: {c.storage.label}" + (ok || !c.file.isImportant ? "" : " (kurang aman)"), LocationDetail(c, ok));
            }

            // Rencana DR dan IR: masing-masing setengah poin.
            int plan = (HasDisasterRecovery ? PlanPoints / 2 : 0) + (HasIncidentResponse ? PlanPoints / 2 : 0);
            score += plan;
            s.Append($"<b>5. Rencana DR dan IR: {plan}/{PlanPoints}</b>\n");
            void Ready(string title, string detail)
            {
                s.Append($"   {Mark(true)} {title}. {detail}\n");
                r.Add(true, "Rencana DR dan IR", title, detail);
            }
            if (HasDisasterRecovery)
                Ready("Rencana DR sudah disiapkan", $"Di Chapter 3, pemulihan {GameSession.DisasterRecoveryPercent}% lebih cepat dan RTO tiap sistem terlihat.");
            if (HasIncidentResponse)
                Ready("Rencana IR sudah disiapkan", "Di Chapter 3, rencana IR bisa diaktifkan agar sistem terinfeksi ditandai.");
            if (plan < PlanPoints)
            {
                s.Append($"   {Mark(false)} Belum disiapkan: {string.Join(" dan ", MissingPlans())}. {MissingPlanDetail()}\n");
                r.Add(false, "Rencana DR dan IR", $"Belum disiapkan: {string.Join(" dan ", MissingPlans())}", MissingPlanDetail());
            }

            var extras = new List<string>();
            if (HasTraining) extras.Add("simulasi ransomware");
            if (DetectMinutes >= 0) extras.Add($"pemantauan (deteksi ~{DetectMinutes} menit)");
            if (RestoreMultiplier < 1f) extras.Add("server pemulihan");
            if (extras.Count > 0) s.Append($"\nKesiapan tambahan untuk Chapter 3: {string.Join(", ", extras)}.\n");

            int penalty = noBudgetCount * NoBudgetPenalty;
            if (penalty > 0)
            {
                s.Append($"\nPengurangan ({noBudgetCount}x anggaran tidak cukup): -{penalty}\n");
                r.Add(false, "Anggaran", $"Penyimpanan dan uang tidak cukup {noBudgetCount}x (-{penalty} poin)",
                      $"Pilihan yang ditolak: {ResultScreen.JoinNames(noBudgetChoices)}. Sisa uang tidak cukup untuk menambah penyimpanan. Cek ukuran berkas dulu sebelum memilih.");
            }

            int total = Mathf.Clamp(score - penalty, 0, 100);
            r.total = total;
            r.penalty = penalty;
            r.penaltyLabel = $"Anggaran tidak cukup {noBudgetCount}x";
            r.AddCategory("Pilih berkas penting", selection, SelectionPoints,
                unneeded > 0 ? $"{importantDone} benar, {unneeded} tidak perlu" : $"{importantDone} dari {importantTotal} berkas");
            r.AddCategory("Frekuensi pencadangan", frequency, frequencyMax, coverageRule);
            r.AddCategory("Pemilihan berkas selesai", done, SelectionDonePoints);
            r.AddCategory("Lokasi server cadangan", location, locationMax, coverageRule);
            r.AddCategory("Rencana DR dan IR", plan, PlanPoints, plan == PlanPoints ? "lengkap" : plan > 0 ? "1 dari 2" : "belum ada");
            if (extras.Count > 0) r.note = "Kesiapan tambahan: " + string.Join(", ", extras);
            s.Append($"\n<b>Total Chapter 2: {total} / 100</b>");
            summary = s.ToString();
            return total;
        }

        public List<string> MissingPlans()
        {
            var plans = new List<string>();
            if (!HasDisasterRecovery) plans.Add("pemulihan bencana (DR)");
            if (!HasIncidentResponse) plans.Add("penanganan insiden (IR)");
            return plans;
        }

        int Max(System.Func<BackupChoice, IEnumerable<int>> points) =>
            Choices.SelectMany(points).DefaultIfEmpty(0).Max();
    }
}
