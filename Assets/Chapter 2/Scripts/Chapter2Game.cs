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

        /// <summary>Ukuran data x pengali frekuensi x jumlah salinan.</summary>
        public int StorageFor(FrequencyOption f, StorageOption s) =>
            f != null && f.isBackup ? Mathf.CeilToInt(file.sizeGB * f.storageMultiplier * (s != null ? s.Copies : 1)) : 0;
    }

    /// <summary>
    /// Aturan Chapter 2 (Gambar 3.8), tanpa UI:
    ///   Pilih berkas/sistem penting (+30), frekuensi (4 jam +25 / 24 jam +10), pemilihan selesai (+15),
    ///   lokasi (berbeda/offsite +20 / terhubung +5), DR dan IR (+10). Storage dan uang tidak cukup: -5.
    /// Poin frekuensi dan lokasi sebanding dengan jumlah berkas penting yang dicadangkan (mis. 1 dari 3 = sepertiga).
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

        ChoiceResult Apply(BackupChoice choice, FrequencyOption f, StorageOption s, out int missingGB)
        {
            int extraGB = choice.StorageFor(f, s) - choice.StorageNeeded;
            missingGB = extraGB - StorageFree;
            if (extraGB > 0 && missingGB > 0)
            {
                if (CanAffordStorage(missingGB)) return ChoiceResult.NeedStorage;
                noBudgetCount++;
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
                if (c.frequency == null) missing.Add($"- {c.file.displayName}: pilih Backup Frequency.");
                else if (c.IsBackedUp && c.storage == null) missing.Add($"- {c.file.displayName}: pilih Storage Strategy.");
            }
            return missing;
        }

        /// <summary>Penanda hijau "Benar" atau merah "Salah" pada ringkasan keputusan.</summary>
        static string Mark(bool ok) => ok ? "<color=#1d7a32>Benar</color> -" : "<color=#b42318>Salah</color> -";

        /// <param name="report">Diisi kategori dan kartu keputusan untuk layar hasil (opsional).</param>
        public int CalculateScore(out string summary, ResultScreen.Report report = null)
        {
            var r = report ?? new ResultScreen.Report();
            var s = new StringBuilder();
            var backedUp = Choices.Where(c => c.IsBackedUp).ToList();
            int score = 0;

            // Pilih berkas/sistem penting: penuh jika tepat, 0 jika tidak. Setiap berkas dijelaskan.
            var wrong = Choices.Where(c => c.IsBackedUp != c.file.isImportant).ToList();
            int selection = backedUp.Count > 0 && wrong.Count == 0 ? SelectionPoints : 0;
            score += selection;
            s.Append($"<b>1. Pilih berkas/sistem penting: {selection}/{SelectionPoints}</b>\n");
            foreach (var c in Choices)
            {
                bool ok = c.IsBackedUp == c.file.isImportant;
                string action = c.file.isImportant ? "dicadangkan" : "tidak dicadangkan";
                s.Append($"   {Mark(ok)} {c.file.displayName} {(ok ? action : "seharusnya " + action)}: {c.file.reason}\n");
                r.Add(ok, "Pilih berkas penting", $"{c.file.displayName} {(ok ? action : "seharusnya " + action)}", c.file.reason);
            }

            // Frekuensi dan lokasi memakai pilihan terendah di antara berkas yang dicadangkan, lalu dikalikan
            // bagian berkas penting yang dicadangkan. Tanpa ini, mencadangkan satu berkas saja memberi nilai penuh.
            int importantTotal = Choices.Count(c => c.file.isImportant);
            int importantDone = backedUp.Count(c => c.file.isImportant);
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
                s.Append($"   {Mark(ok)} {c.file.displayName}: {c.frequency.label}. {c.frequency.description}" +
                         (ok ? "\n" : $" Pilihan terbaik: {best.label}.\n"));
                r.Add(ok, "Frekuensi pencadangan", $"{c.file.displayName}: {c.frequency.label}" + (ok ? "" : $" (terbaik: {best.label})"),
                      c.frequency.description);
            }
            if (backedUp.Count == 0)
            {
                s.Append($"   {Mark(false)} Tidak ada berkas yang dicadangkan.\n");
                r.Add(false, "Frekuensi pencadangan", "Tidak ada berkas yang dicadangkan", "Tanpa cadangan, data yang dienkripsi tidak bisa dipulihkan.");
            }

            int done = backedUp.Count > 0 ? SelectionDonePoints : 0;
            score += done;
            s.Append($"<b>3. Pemilihan berkas selesai: {done}/{SelectionDonePoints}</b>\n");
            s.Append(done > 0
                ? $"   {Mark(true)} Semua berkas sudah ditentukan frekuensi dan lokasinya sebelum persiapan diselesaikan.\n"
                : $"   {Mark(false)} Tidak ada berkas yang dicadangkan, sehingga tidak ada data yang bisa dipulihkan.\n");

            if (done == 0)
                r.Add(false, "Pemilihan berkas", "Pemilihan berkas belum lengkap", "Tidak ada berkas yang dicadangkan, sehingga tidak ada data yang bisa dipulihkan.");

            int location = backedUp.Count > 0 ? Covered(backedUp.Min(c => c.storage.points)) : 0;
            int locationMax = Max(c => c.file.storageOptions.Select(o => o.points));
            score += location;
            s.Append($"<b>4. Lokasi server cadangan: {location}/{locationMax}</b>\n{coverageNote}");
            foreach (var c in backedUp)
            {
                var best = c.file.storageOptions.OrderByDescending(o => o.points).First();
                bool ok = c.storage.points >= best.points;
                s.Append($"   {Mark(ok)} {c.file.displayName}: {c.storage.label}. {c.storage.description}" +
                         (ok ? (c.storage.IsOffsite ? " Lokasinya terpisah dari jaringan produksi, jadi tidak ikut terenkripsi bersama sistem utama.\n" : "\n")
                             : " Pilih lokasi yang terpisah dari jaringan produksi.\n"));
                r.Add(ok, "Lokasi server cadangan", $"{c.file.displayName}: {c.storage.label}" + (ok ? "" : $" (terbaik: {best.label})"),
                      c.storage.description + (ok ? (c.storage.IsOffsite ? " Terpisah dari jaringan produksi, jadi tidak ikut terenkripsi." : "")
                                                  : " Pilih lokasi yang terpisah dari jaringan produksi."));
            }

            int plan = HasDisasterRecovery && HasIncidentResponse ? PlanPoints : 0;
            score += plan;
            s.Append($"<b>5. Rencana DR dan IR: {plan}/{PlanPoints}</b>\n");
            s.Append(plan > 0
                ? $"   {Mark(true)} Rencana DR menyiapkan cara memulihkan sistem dan data yang dienkripsi ransomware, dan rencana IR menyiapkan langkah saat ransomware menyerang, sehingga bisa langsung diaktifkan pada Chapter 3.\n"
                : $"   {Mark(false)} Belum disiapkan: {string.Join(" dan ", MissingPlans())}. Tanpa rencana, penanganan serangan berjalan tanpa panduan.\n");

            if (plan > 0)
                r.Add(true, "Rencana DR dan IR", "Rencana DR dan IR sudah disiapkan",
                      "DR menyiapkan cara memulihkan data, IR menyiapkan langkah saat serangan. Keduanya bisa langsung dipakai di Chapter 3.");
            else
                r.Add(false, "Rencana DR dan IR", $"Belum disiapkan: {string.Join(" dan ", MissingPlans())}",
                      "Tanpa rencana, penanganan serangan berjalan tanpa panduan. Rencana dapat dibeli di Shop.");

            var extras = new List<string>();
            if (HasTraining) extras.Add("simulasi ransomware");
            if (DetectMinutes >= 0) extras.Add($"monitoring (deteksi ~{DetectMinutes} menit)");
            if (RestoreMultiplier < 1f) extras.Add("server pemulihan");
            if (extras.Count > 0) s.Append($"\nKesiapan tambahan untuk Chapter 3: {string.Join(", ", extras)}.\n");

            int penalty = noBudgetCount * NoBudgetPenalty;
            if (penalty > 0)
            {
                s.Append($"\nPengurangan ({noBudgetCount}x anggaran tidak cukup): -{penalty}\n");
                r.Add(false, "Anggaran", $"Anggaran tidak cukup {noBudgetCount}x (-{penalty} poin)",
                      "Membeli melebihi anggaran mengurangi poin. Periksa sisa uang sebelum membeli.");
            }

            int total = Mathf.Clamp(score - penalty, 0, 100);
            r.total = total;
            r.penalty = penalty;
            r.penaltyLabel = $"Anggaran tidak cukup {noBudgetCount}x";
            r.AddCategory("Pilih berkas penting", selection, SelectionPoints, "harus tepat semua");
            r.AddCategory("Frekuensi pencadangan", frequency, frequencyMax, coverageRule);
            r.AddCategory("Pemilihan berkas selesai", done, SelectionDonePoints);
            r.AddCategory("Lokasi server cadangan", location, locationMax, coverageRule);
            r.AddCategory("Rencana DR dan IR", plan, PlanPoints, "harus keduanya");
            if (extras.Count > 0) r.note = "Kesiapan tambahan: " + string.Join(", ", extras);
            s.Append($"\n<b>Total Chapter 2: {total} / 100</b>");
            summary = s.ToString();
            return total;
        }

        public List<string> MissingPlans()
        {
            var plans = new List<string>();
            if (!HasDisasterRecovery) plans.Add("Disaster Recovery (DR)");
            if (!HasIncidentResponse) plans.Add("Incident Response (IR)");
            return plans;
        }

        int Max(System.Func<BackupChoice, IEnumerable<int>> points) =>
            Choices.SelectMany(points).DefaultIfEmpty(0).Max();
    }
}
