using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Menyimpan skor antar-chapter selama satu permainan (maks. 100 per chapter, 300 total).
/// </summary>
public static class GameSession
{
    const string LastChapter1VariationKey = "chapter1_last_variation";
    const string LastChapter3OpeningKey = "chapter3_last_opening";

    public static int Chapter1Score = -1;
    public static string Chapter1Summary = "";
    public static int Chapter1Variation = -1;
    /// <summary>Kelalaian di Chapter 1 yang dimanfaatkan ransomware di Chapter 3: judul email berbahaya yang tidak dibuang
    /// dan nama software bercelah kritis yang tidak diperbarui ("" = tidak ada).</summary>
    public static string Chapter1KeptPhishing = "";
    public static string Chapter1OpenFlaw = "";
    /// <summary>Software lama (bukan celah kritis) yang tidak diperbarui ("" = tidak ada).</summary>
    public static string Chapter1OldSoftware = "";
    /// <summary>Kesalahan Chapter 1 lain yang tidak memperparah serangan, tetapi tetap disebut di Chapter 3.</summary>
    public static readonly List<string> Chapter1OtherMistakes = new List<string>();

    /// <summary>Keputusan pencadangan satu berkas/sistem, dasar pemulihan pada Chapter 3.</summary>
    public class BackupRecord
    {
        public string fileName;
        public bool isBackedUp;
        /// <summary>Jarak antar-cadangan dalam jam.</summary>
        public int intervalHours;
        public Chapter2.BackupLocation[] locations = new Chapter2.BackupLocation[0];
        public string storageLabel = "";
    }

    public static int Chapter2Score = -1;
    public static string Chapter2Summary = "";
    /// <summary>Rencana DR membuat restore di Chapter 3 lebih cepat (0,75 = 25% lebih cepat).</summary>
    public const float DisasterRecoveryRestore = 0.75f;
    public static int DisasterRecoveryPercent => Mathf.RoundToInt((1f - DisasterRecoveryRestore) * 100);
    public static bool Chapter2HasDisasterRecovery;
    public static bool Chapter2HasIncidentResponse;
    public static bool Chapter2HasTraining;
    /// <summary>Menit sampai serangan terdeteksi; -1 = tanpa monitoring.</summary>
    public static int Chapter2DetectMinutes = -1;
    public static float Chapter2RestoreMultiplier = 1f;
    /// <summary>Sisa uang Chapter 2, dipakai untuk menyewa kontraktor pada Chapter 3.</summary>
    public static int Chapter2MoneyLeft;
    public static readonly List<BackupRecord> Chapter2Backups = new List<BackupRecord>();

    public static int Chapter3Score = -1;
    public static string Chapter3Summary = "";

    /// <summary>Rincian skor tiap chapter untuk layar Hasil Akhir (null jika belum dimainkan).</summary>
    public static ResultScreen.Report Chapter1Report, Chapter2Report, Chapter3Report;

    /// <summary>Skor total ketiga chapter (maks. 300). Chapter yang belum dimainkan dihitung 0.</summary>
    public static int TotalScore =>
        Mathf.Max(0, Chapter1Score) + Mathf.Max(0, Chapter2Score) + Mathf.Max(0, Chapter3Score);

    /// <summary>Efek lokasi cadangan pada Chapter 3, dipakai layar hasil Chapter 2 dan pembuka Chapter 3.</summary>
    public static string LocationEffect(Chapter2.BackupLocation[] locations)
    {
        bool Has(Chapter2.BackupLocation l) => System.Array.IndexOf(locations, l) >= 0;
        if (Has(Chapter2.BackupLocation.Connected))
            return "Servernya biasanya paling cepat terenkripsi. Kalau terlambat diisolasi, cadangan ini hilang dan datanya tidak bisa dipulihkan.";
        if (Has(Chapter2.BackupLocation.Separate) && Has(Chapter2.BackupLocation.Offline))
            return "Kalau server terpisahnya terenkripsi, salinan offline harian tetap aman. Ini paling dekat dengan aturan 3-2-1.";
        return Has(Chapter2.BackupLocation.Offline)
            ? "Ransomware tidak bisa menjangkaunya, tetapi cadangannya hanya sehari sekali dan pemulihannya lebih lama."
            : "Servernya lebih lambat terjangkau, tetapi tetap harus diisolasi agar cadangan ini tidak hilang.";
    }

    /// <summary>Hapus hasil permainan sebelum memulai permainan baru.</summary>
    public static void Reset()
    {
        Chapter1Score = Chapter2Score = Chapter3Score = -1;
        Chapter1Summary = Chapter2Summary = Chapter3Summary = "";
        Chapter1Report = Chapter2Report = Chapter3Report = null;
        Chapter1Variation = -1;
        Chapter1KeptPhishing = Chapter1OpenFlaw = Chapter1OldSoftware = "";
        Chapter1OtherMistakes.Clear();
        Chapter2HasDisasterRecovery = Chapter2HasIncidentResponse = Chapter2HasTraining = false;
        Chapter2DetectMinutes = -1;
        Chapter2RestoreMultiplier = 1f;
        Chapter2MoneyLeft = 0;
        Chapter2Backups.Clear();
    }

    /// <summary>Pilih variasi acak yang berbeda dari variasi permainan sebelumnya.</summary>
    public static int PickChapter1Variation(int count) => Chapter1Variation = PickVariation(LastChapter1VariationKey, count);

    /// <summary>Sistem yang pertama terinfeksi pada serangan Chapter 3 sebelumnya, agar serangan berikutnya dibuka berbeda.</summary>
    public static string LastChapter3Opening
    {
        get => PlayerPrefs.GetString(LastChapter3OpeningKey, "");
        set { PlayerPrefs.SetString(LastChapter3OpeningKey, value); PlayerPrefs.Save(); }
    }

    static int PickVariation(string key, int count)
    {
        int last = PlayerPrefs.GetInt(key, -1);
        int pick = Random.Range(0, count);
        if (count > 1 && pick == last)
            pick = (pick + 1 + Random.Range(0, count - 1)) % count;
        PlayerPrefs.SetInt(key, pick);
        PlayerPrefs.Save();
        return pick;
    }
}
