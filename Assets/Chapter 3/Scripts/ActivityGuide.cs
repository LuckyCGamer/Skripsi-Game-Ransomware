namespace Chapter3
{
    /// <summary>
    /// Penjelasan proses tiap aktivitas IT Staff untuk tab Activity.
    /// Tujuan menjelaskan alasan tindakan; langkah-langkah berjalan mengikuti progres aktivitas.
    /// </summary>
    public class ActivityGuide
    {
        public string purpose;
        public string[] steps;

        public static readonly ActivityGuide IsolateSystem = new ActivityGuide
        {
            purpose = "Memutus sistem dari jaringan agar ransomware tidak menyebar ke sistem lain.",
            steps = new[]
            {
                "Mencabut kabel jaringan atau memindahkan sistem ke VLAN karantina",
                "Menonaktifkan akun dan akses jarak jauh (RDP/VPN) ke sistem ini",
                "Membiarkan mesin tetap menyala agar bukti forensik di memori tidak hilang",
                "Mencatat waktu dan tindakan pada log insiden",
            },
        };

        public static readonly ActivityGuide Reconnect = new ActivityGuide
        {
            purpose = "Mengembalikan sistem ke jaringan. Lakukan hanya jika sistem sudah bersih; sistem yang masih terinfeksi dapat menyebarkan serangan lagi.",
            steps = new[]
            {
                "Memindai sistem dengan antivirus/EDR",
                "Memasang patch keamanan terbaru",
                "Mengganti kata sandi akun yang terdampak",
                "Menyambungkan kembali ke jaringan secara bertahap",
                "Memantau lalu lintas jaringan untuk aktivitas mencurigakan",
            },
        };

        public static readonly ActivityGuide IsolateServer = new ActivityGuide
        {
            purpose = "Melindungi server cadangan agar salinan data tidak ikut dienkripsi ransomware.",
            steps = new[]
            {
                "Memutus server cadangan dari jaringan produksi",
                "Mencabut akses akun admin dan akun layanan ke penyimpanan cadangan",
                "Menghentikan jadwal backup otomatis agar data terinfeksi tidak ikut tersalin",
                "Mencatat kondisi server pada log insiden",
            },
        };

        public static readonly ActivityGuide Investigate = new ActivityGuide
        {
            purpose = "Memeriksa riwayat cadangan untuk menemukan pekerjaan backup yang gagal dan salinan yang rusak sebelum dipakai.",
            steps = new[]
            {
                "Membuka log pekerjaan backup",
                "Mencari pekerjaan backup yang gagal",
                "Memeriksa ukuran dan checksum salinan terbaru",
                "Menandai cadangan yang rusak",
            },
        };

        public static readonly ActivityGuide Verify = new ActivityGuide
        {
            purpose = "Memastikan satu salinan cadangan utuh dan bebas ransomware sebelum dipakai untuk pemulihan.",
            steps = new[]
            {
                "Menyalin cadangan ke lingkungan uji terpisah (sandbox)",
                "Mencocokkan checksum dengan catatan saat backup dibuat",
                "Memindai salinan untuk mencari ransomware",
                "Membuka beberapa berkas sebagai uji pemulihan",
            },
        };

        static readonly string[] RestoreSteps =
        {
            "Menghapus (wipe) sistem dan memasang ulang sistem operasi",
            "Memasang patch dan memperkuat konfigurasi keamanan",
            "Menyalin data dari cadangan ke sistem",
            "Memeriksa integritas data dan aplikasi",
            "Mengaktifkan sistem kembali dan memantaunya",
        };

        const string RestorePurpose = "Mengembalikan sistem dari cadangan bersih. Sistem dibangun ulang dulu agar tidak ada sisa ransomware yang tertinggal.";

        public static readonly ActivityGuide Restore = new ActivityGuide { purpose = RestorePurpose, steps = RestoreSteps };

        public static readonly ActivityGuide RestoreOffline = new ActivityGuide
        {
            purpose = RestorePurpose + " Cadangan offline aman dari serangan, tetapi butuh waktu lebih lama untuk diambil.",
            steps = Prepend("Mengambil media cadangan offline dari tempat penyimpanan", RestoreSteps),
        };

        static string[] Prepend(string first, string[] rest)
        {
            var r = new string[rest.Length + 1];
            r[0] = first;
            rest.CopyTo(r, 1);
            return r;
        }
    }
}
