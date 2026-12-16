using System;
using UnityEngine;

namespace Chapter3
{
    /// <summary>Pilihan tindakan pertama saat serangan terjadi.</summary>
    [Serializable]
    public class ResponseOption
    {
        public string label;
        [Tooltip("Centang untuk pilihan yang mengaktifkan rencana Incident Response")]
        public bool activatesIncidentResponse;
        [Tooltip("Tebusan yang dibayar (rupiah). Menambah kerugian perusahaan dan menghabiskan sisa uang tim IT; 0 = tidak membayar")]
        [Min(0)] public int ransomCost;
        [Tooltip("Menit yang terbuang karena pilihan ini. Ransomware terus menyebar selama itu")]
        [Min(0)] public int minutesLost;
        [Tooltip("Setidaknya satu sistem mencurigakan pasti terenkripsi selama waktu yang terbuang")]
        public bool spreadGuaranteed;
        [Tooltip("Ransomware di sistem yang mencurigakan langsung aktif, mis. karena komputer dinyalakan ulang")]
        public bool triggersDormant;
        [Tooltip("Sebutan singkat untuk penjelasan skor, mis. \"membayar tebusan\"")]
        public string mistake;
        [TextArea(1, 4)] public string feedback;
    }

    /// <summary>Pilihan saat peretas mengancam menyebarkan data yang sudah disalinnya. Tidak memengaruhi skor, hanya kerugian.</summary>
    [Serializable]
    public class LeakOption
    {
        public string label;
        [Tooltip("Centang untuk pilihan yang benar")]
        public bool correct;
        [Tooltip("Tebusan yang dibayar agar data dihapus (rupiah); 0 = tidak membayar")]
        [Min(0)] public int ransomCost;
        [Tooltip("Kerugian lain (rupiah) akibat pilihan ini, mis. biaya memberi tahu pelanggan atau pelanggan yang pergi")]
        [Min(0)] public int loss;
        [Tooltip("Judul di layar hasil")]
        public string resultTitle;
        [Tooltip("Penjelasan akibatnya, untuk popup, rincian kerugian, dan layar hasil")]
        [TextArea(2, 5)] public string consequence;
    }

    /// <summary>Semua isi dan pengaturan Chapter 3.</summary>
    [CreateAssetMenu(fileName = "Chapter3Database", menuName = "Chapter 3/Database")]
    public class Chapter3Database : ScriptableObject
    {
        [Tooltip("Petunjuk umum, ditampilkan di awal chapter setelah data serangan")]
        [TextArea(4, 10)] public string introduction;
        public ResponseOption[] responseOptions = new ResponseOption[0];
        public Chapter3System[] systems = new Chapter3System[0];
        public Chapter3BackupServer[] backupServers = new Chapter3BackupServer[0];

        [Header("Serangan acak")]
        [Tooltip("Serangan dimulai pada jam acak antara jam ini...")]
        [Range(0, 23)] public int attackFromHour = 18;
        [Tooltip("...dan jam ini (boleh melewati tengah malam)")]
        [Range(0, 23)] public int attackToHour = 4;
        [Tooltip("Peluang serangan langsung mengenai dua sistem sekaligus")]
        [Range(0, 1f)] public float doubleStartChance = 0.3f;
        [Tooltip("Peluang sistem lain sudah disusupi (selain satu yang pasti) dan tetap terenkripsi jika tidak diisolasi")]
        [Range(0, 1f)] public float dormantChance = 0.15f;
        [Tooltip("Jarak tercepat dan terlama (menit) antara satu penyebaran dan penyebaran berikutnya")]
        [Min(1)] public int minSpreadGap = 8;
        [Min(1)] public int maxSpreadGap = 25;

        [Tooltip("Pengali waktu penyebaran antar-sistem setelah terdeteksi jika celah kritis Chapter 1 tidak diperbarui (0,75 = 25% lebih cepat)")]
        [Range(0.5f, 1f)] public float openFlawSpread = 0.75f;

        [Tooltip("Sama, tetapi untuk software lama yang bukan celah kritis (0,9 = 10% lebih cepat)")]
        [Range(0.5f, 1f)] public float oldSoftwareSpread = 0.9f;

        [Header("Waktu")]
        [Tooltip("Menit di dalam game untuk setiap detik nyata")]
        [Min(0)] public float minutesPerSecond = 0.6f;
        [Tooltip("Menit sampai serangan terdeteksi jika tidak membeli monitoring pada Chapter 2")]
        [Min(0)] public int detectMinutesWithoutMonitoring = 35;

        [Header("Riwayat cadangan")]
        [Tooltip("Rentang riwayat cadangan sebelum serangan, dalam jam")]
        [Min(1)] public int historyHours = 48;
        [Tooltip("Peluang satu pekerjaan backup gagal")]
        [Range(0, 0.6f)] public float failRate = 0.12f;
        [Tooltip("Peluang cadangan yang berhasil ternyata rusak (baru ketahuan saat diverifikasi)")]
        [Range(0, 0.6f)] public float corruptRate = 0.2f;
        [Tooltip("Peluang ransomware merusak cadangan terbaru sebuah sistem (cadangan yang punya salinan offline tidak tersentuh)")]
        [Range(0, 1f)] public float sabotageChance = 0.65f;
        [Tooltip("Paling banyak berapa cadangan terbaru yang dirusak")]
        [Min(1)] public int maxSabotaged = 3;
        [Tooltip("Peluang server cadangan diincar langsung: tetap terenkripsi walaupun semua sistem sudah diisolasi, kecuali servernya sendiri diisolasi")]
        [Range(0, 1f)] public float serverTargetChance = 0.75f;
        [Tooltip("Jumlah cadangan terbaru yang diperiksa oleh Investigate Backup")]
        [Min(1)] public int investigateCount = 10;

        [Header("IT Staff")]
        [Min(1)] public int staffCount = 3;
        [Tooltip("Pengali lama aktivitas jika membeli pelatihan IR pada Chapter 2 (0,8 = 20% lebih cepat)")]
        [Range(0.1f, 1f)] public float trainingSpeed = 0.8f;
        [Tooltip("Tambahan IT Staff dari pelatihan IR")]
        [Min(0)] public int trainingStaff = 1;
        [Min(0)] public int maxContractors = 2;
        [Tooltip("Biaya (rupiah) per kontraktor, dibayar dari sisa uang Chapter 2")]
        [Min(0)] public int contractorCost = 1000000;
        [Tooltip("Sisa uang untuk mode uji, saat scene dibuka tanpa Chapter 2")]
        [Min(0)] public int testMoney = 1500000;

        [Header("Lama aktivitas (detik)")]
        [Min(0.1f)] public float isolateSeconds = 5f;
        [Min(0.1f)] public float reconnectSeconds = 5f;
        [Min(0.1f)] public float investigateSeconds = 3f;
        [Min(0.1f)] public float verifySeconds = 4f;
        [Min(0.1f)] public float restoreSeconds = 10f;

        [Header("Kerugian")]
        [Tooltip("Kerugian (rupiah) untuk setiap jam gangguan")]
        [Min(0)] public int lossPerHour = 10000000;
        [Tooltip("Kerugian tambahan (rupiah) per jam untuk setiap sistem penting yang sehat tetapi diisolasi. Sistem tidak penting: seperlimanya")]
        [Min(0)] public int idleLossPerHour = 6000000;

        [Header("Pencurian data (setelah penanganan selesai, tanpa poin)")]
        [TextArea(3, 8)] public string leakStory =
            "Penanganan selesai, tetapi ada pesan baru dari peretas:\n\n" +
            "<b>\"Kami sudah menyalin data pelanggan kalian sebelum menyerang. Bayar, atau kami sebarkan.\"</b>\n\n" +
            "Tim IT memeriksa log jaringan. Data pelanggan memang sempat dikirim ke luar. Apa yang kamu lakukan?";
        [Tooltip("Kosongkan untuk melewati kejadian ini")]
        public LeakOption[] leakOptions =
        {
            new LeakOption
            {
                label = "Diam saja, sistem sudah ditangani", loss = 40000000,
                resultTitle = "Kebocoran data didiamkan",
                consequence = "Datanya disebar, dan pelanggan mengetahuinya dari berita. Banyak yang tertipu karena tidak sempat waspada, lalu pindah ke perusahaan lain. " +
                              "Backup memulihkan data, tetapi tidak bisa menarik kembali data yang sudah dicuri.",
            },
            new LeakOption
            {
                label = "Beri tahu pelanggan dan laporkan", correct = true, loss = 5000000,
                resultTitle = "Kebocoran data dilaporkan",
                consequence = "Pelanggan sempat mengganti kata sandi dan mewaspadai penipuan. UU PDP mewajibkan pemberitahuan ke pemilik data dan lembaga terkait " +
                              "paling lambat 3 x 24 jam. Insidennya juga dilaporkan ke BSSN.",
            },
            new LeakOption
            {
                label = "Bayar agar datanya dihapus", ransomCost = 25000000, loss = 40000000,
                resultTitle = "Membayar agar data dihapus",
                consequence = "Uangnya diterima, tetapi datanya tetap dijual. Tidak ada cara memastikan peretas menghapus semua salinannya, " +
                              "dan pelanggan terlambat tahu karena tidak diberi kabar.",
            },
        };
    }
}
