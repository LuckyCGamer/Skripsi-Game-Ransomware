using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Chapter2;
using UnityEngine;

namespace Chapter3
{
    public enum Outcome { None, Restored, Failed }
    public enum BackupState { Verified, Unknown, Failed, Corrupt, Encrypted }
    public enum RestoreCheck { Ok, NotContained, Unusable, NotNeeded, Busy }

    /// <summary>Satu cadangan pada riwayat sebuah sistem.</summary>
    public class BackupEntry
    {
        public int minute;        // menit sejak hari pertama riwayat jam 00:00
        public bool failed;       // pekerjaan backup gagal, tidak ada salinan
        public bool corrupt;      // salinan rusak, baru ketahuan saat diverifikasi
        public bool? verified;    // null = belum diverifikasi
        public BackupLocation[] locations;
    }

    public class SystemState
    {
        public Chapter3System data;
        public GameSession.BackupRecord record; // keputusan Chapter 2; null = tidak dicadangkan
        public readonly List<BackupEntry> backups = new List<BackupEntry>(); // terlama di depan
        public bool isolated, busy, isInfected, investigated;
        public Outcome outcome;
        public string failureReason;
        public BackupEntry restoredFrom;
        public int failedRestores;
        /// <summary>Urutan sistem ini mulai ditangani (verifikasi pertama); 0 = belum.</summary>
        public int handledOrder;
        /// <summary>Menit yang terbuang untuk pemulihan dari cadangan rusak.</summary>
        public float wastedMinutes;
        /// <summary>Sudah disusupi tetapi belum terenkripsi; akan terenkripsi pada <see cref="dormantMinute"/> jika tidak diisolasi.</summary>
        public bool dormant;
        public int dormantMinute;
        /// <summary>Disusupi lewat email berbahaya yang tidak dibuang di Chapter 1.</summary>
        public bool phished;
        /// <summary>Diisolasi dan dibersihkan saat masih mencurigakan, sebelum terenkripsi.</summary>
        public bool savedInTime;
        /// <summary>Isolasi berguna walaupun sistem masih sehat, karena ransomware benar-benar sampai ke sini.</summary>
        public bool shielded;
        /// <summary>Menit sistem sehat ini terputus tanpa perlu.</summary>
        public float idleMinutes;
        /// <summary>Sehat tetapi diisolasi: karyawan tidak bisa memakainya, jadi perusahaan rugi sampai disambungkan lagi.</summary>
        public bool IsIdle => isolated && !isInfected && !savedInTime && !shielded;
        /// <summary>Menit serangan saat terenkripsi setelah serangan terdeteksi (-1 = tidak, atau sudah sejak sebelum terdeteksi).</summary>
        public int lateMinute = -1;

        public bool HasBackup => record != null && record.isBackedUp;
        /// <summary>Chapter 2 mengajarkan sistem tidak penting tidak perlu dicadangkan, jadi kehilangannya tidak mengurangi poin pemulihan.</summary>
        public bool IsImportant => !data.backupSource || data.backupSource.isImportant;
        public bool NeedsRestore => isInfected && outcome == Outcome.None;
    }

    public class ServerState
    {
        public Chapter3BackupServer data;
        public bool isolated, busy, encrypted;
        /// <summary>Menit serangan ini menjangkau server (-1 = tidak pernah).</summary>
        public int encryptMinute = -1;
        /// <summary>Diincar langsung: tetap terancam walaupun semua sistem sudah diisolasi.</summary>
        public bool targeted;
        /// <summary>Ada cadangan pemain di server ini.</summary>
        public bool storesBackups;
        /// <summary>Menit serangan saat server ini terenkripsi (-1 = belum).</summary>
        public int encryptedAt = -1;
        public bool IsOffline => data.location == BackupLocation.Offline;
    }

    public enum ActivityKind { Isolate, Reconnect, Investigate, Verify, Restore }

    public class Activity
    {
        public ActivityKind kind;
        /// <summary>Sistem, server, atau cadangan yang dikerjakan; dipakai tombolnya untuk berubah menjadi "Batal".</summary>
        public object target;
        /// <summary>Jeda singkat agar klik ganda tidak langsung membatalkan.</summary>
        public bool CancelReady => CanCancel && elapsed >= 0.4f;
        public string label;
        public float duration, elapsed;
        public Action onComplete;
        public ActivityGuide guide;
        /// <summary>Daftar langkah dibuka pemain pada tab Activity.</summary>
        public bool expanded;
        public bool finished;
        /// <summary>Hasil aktivitas (pesan log saat selesai), ditampilkan pada riwayat.</summary>
        public string result;
        public bool success = true;
        /// <summary>Dijalankan saat pemain membatalkan; null = aktivitas ini tidak dapat dibatalkan.</summary>
        public Action onCancel;
        public bool cancelled;
        public bool CanCancel => onCancel != null && !finished;
        public float Progress => Mathf.Clamp01(elapsed / duration);
        public int StepCount => guide?.steps?.Length ?? 0;
        /// <summary>Langkah yang sedang dikerjakan, mengikuti progres.</summary>
        public int CurrentStep => StepCount == 0 ? -1 : Mathf.Min(StepCount - 1, Mathf.FloorToInt(Progress * StepCount));
    }

    /// <summary>Pencegahan dari Chapter 1 dan kesiapan dari Chapter 2 yang memengaruhi Chapter 3.</summary>
    public struct Readiness
    {
        public bool hasIncidentResponse, hasDisasterRecovery, hasTraining;
        public int money, detectMinutes; // detectMinutes -1 = tanpa monitoring
        public float restoreMultiplier;
        /// <summary>Chapter 1 sudah dimainkan, jadi pencegahannya boleh dibahas.</summary>
        public bool hasPrevention;
        /// <summary>Email phishing yang dibiarkan dan software bercelah kritis yang tidak diperbarui (kosong = tidak ada).</summary>
        public string keptPhishing, openFlaw, oldSoftware;
        /// <summary>Kesalahan Chapter 1 lain, yang tidak memperparah serangan.</summary>
        public IReadOnlyList<string> otherMistakes;
    }

    /// <summary>
    /// Aturan Chapter 3 (Gambar 3.9), tanpa UI:
    ///   Aktifkan rencana IR (+20), isolasi sistem terinfeksi sebelum serangan menyebar (+20),
    ///   tentukan sistem yang dipulihkan lebih dulu (+30), pulihkan data dari backup (+30). Pemulihan gagal: -30.
    /// Riwayat cadangan dibuat dari keputusan Chapter 2: frekuensi menentukan waktu cadangan,
    /// lokasi menentukan apakah cadangan ikut terenkripsi.
    /// </summary>
    public class Chapter3Game
    {
        public const int ResponsePoints = 20;
        public const int IsolationPoints = 20;
        public const int PriorityPoints = 30;
        public const int RestorePoints = 30;

        readonly Chapter3Database database;
        readonly Chapter3Attack attack;
        readonly Readiness readiness;
        readonly HashSet<SpreadStep> spreadDone = new HashSet<SpreadStep>();
        SystemState expectedFirst;
        bool spreadAfterDetection;

        public readonly List<SystemState> Systems = new List<SystemState>();
        public readonly List<ServerState> Servers = new List<ServerState>();
        public readonly List<Activity> Activities = new List<Activity>();
        /// <summary>Aktivitas yang sudah selesai, terbaru di depan.</summary>
        public readonly List<Activity> History = new List<Activity>();
        public const int HistoryLimit = 20;
        Activity completing;
        public event Action<string> Logged;

        /// <summary>Menit setelah serangan terdeteksi (waktu bermain).</summary>
        public float Minutes { get; private set; }
        public int DetectMinute { get; }
        /// <summary>Menit sejak serangan dimulai.</summary>
        public float AttackMinutes => DetectMinute + Minutes;
        /// <summary>Waktu serangan, dalam menit sejak hari pertama riwayat jam 00:00.</summary>
        public int AttackAbs { get; }
        public int Contractors { get; private set; }
        public bool ResponseActivated { get; private set; }
        public SystemState FirstRestored { get; private set; }

        float Speed => readiness.hasTraining ? database.trainingSpeed : 1f;
        public int StaffTotal => database.staffCount + (readiness.hasTraining ? database.trainingStaff : 0) + Contractors;
        public int StaffFree => StaffTotal - Activities.Count;
        public bool ContractorAvailable => Contractors < database.maxContractors;
        public bool CanHire => ContractorAvailable && Money >= database.contractorCost;
        public int ContractorCost => Contractors * database.contractorCost;
        public int Money => RansomPaid > 0 ? 0 : readiness.money - ContractorCost;
        /// <summary>Tebusan yang dibayar pemain (0 = tidak membayar).</summary>
        public int RansomPaid { get; private set; }
        /// <summary>Tindakan pertama yang salah: sebutannya, menit yang terbuang, dan yang terenkripsi selama itu.</summary>
        string mistake = "";
        int lostMinutes;
        List<string> lostTo = new List<string>();
        string MistakeText => lostMinutes <= 0 || RansomPaid > 0 ? "" // tebusan punya kartu sendiri
            : $" {lostMinutes} menit terbuang" + (lostTo.Count > 0 ? $", dan selama itu {Join(lostTo)} ikut terenkripsi." : ".");
        public bool Contained => Systems.All(s => s.isolated || (s.isInfected ? s.outcome == Outcome.Restored : !s.dormant));
        /// <summary>Semua sistem terinfeksi selesai ditangani dan tidak ada lagi yang bisa diserang.</summary>
        public bool Finished => Systems.All(s => !s.NeedsRestore) && (Contained || spreadDone.Count >= attack.spread.Count);
        /// <summary>Perkiraan menit sampai sistem yang disusupi ikut terenkripsi.</summary>
        public int DormantMinutesLeft(SystemState s) => Mathf.Max(0, Mathf.CeilToInt(s.dormantMinute - AttackMinutes));
        /// <summary>Semua sistem penting yang terinfeksi berhasil dipulihkan.</summary>
        public bool Recovered => Systems.All(s => !s.isInfected || !s.IsImportant || s.outcome == Outcome.Restored);

        public Chapter3Game(Chapter3Database database, Chapter3Attack attack, IList<GameSession.BackupRecord> records,
                            Readiness readiness, int seed)
        {
            this.database = database;
            this.attack = attack;
            this.readiness = readiness;
            DetectMinute = DetectMinuteFor(database, readiness);
            int days = Mathf.CeilToInt(database.historyHours / 24f);
            AttackAbs = days * 1440 + attack.startMinute;

            foreach (var d in database.backupServers)
                if (d) Servers.Add(new ServerState { data = d, encryptMinute = attack.serverMinutes.TryGetValue(d, out int at) ? at : -1, targeted = attack.targetedServers.Contains(d) });

            var random = new System.Random(seed);
            // Urutan kartu diacak agar urutan di layar tidak membocorkan prioritas pemulihan.
            var shuffle = new System.Random(seed ^ 0x5bd1e995);
            foreach (var d in database.systems.OrderBy(_ => shuffle.Next()).ToList())
            {
                if (!d) continue;
                var s = new SystemState
                {
                    data = d,
                    record = d.backupSource ? records.FirstOrDefault(r => r.fileName == d.backupSource.displayName) : null,
                    isInfected = attack.infectedSystems.Contains(d),
                    phished = attack.phishedSystem == d,
                };
                GenerateBackups(s, random);
                Systems.Add(s);
            }
            foreach (var server in Servers)
                server.storesBackups = Systems.Any(s => s.backups.Any(b => b.locations.Contains(server.data.location)));
        }

        /// <summary>Akibat Chapter 1, sebagai (benar, judul, penjelasan). Kosong jika Chapter 1 tidak dimainkan.</summary>
        public IEnumerable<(bool ok, string title, string detail)> Prevention()
        {
            if (!readiness.hasPrevention) yield break;
            bool clean = true;
            if (!string.IsNullOrEmpty(readiness.keptPhishing))
            {
                clean = false;
                yield return (false, $"Email \"{readiness.keptPhishing}\" dibuka karyawan", "Email berbahaya itu tidak kamu buang" +
                    (attack.phishedSystem ? $", sehingga ransomware juga menyusup ke {attack.phishedSystem.displayName}." : "."));
            }
            bool flaw = !string.IsNullOrEmpty(readiness.openFlaw);
            if (flaw || !string.IsNullOrEmpty(readiness.oldSoftware))
            {
                clean = false;
                yield return (false, flaw ? $"Celah di {readiness.openFlaw} dimanfaatkan" : $"{readiness.oldSoftware} masih versi lama",
                    $"Tidak kamu perbarui, sehingga ransomware menyebar antar-sistem {Mathf.RoundToInt((1f - SpreadFactorFor(database, readiness)) * 100)}% lebih cepat.");
            }
            var others = readiness.otherMistakes;
            if (others != null && others.Count > 0)
            {
                clean = false;
                const int shown = 3;
                var names = others.Take(shown).ToList();
                if (others.Count > shown) names.Add($"{others.Count - shown} kesalahan lain");
                yield return (false, "Kesalahan lain", char.ToUpper(names[0][0]) + Join(names).Substring(1) + ". Ini tidak memperparah serangan.");
            }
            if (clean)
                yield return (true, "Pencegahanmu berhasil", "Email berbahaya dibuang dan semua celah ditutup, sehingga ransomware tidak mendapat jalan tambahan.");
        }

        /// <summary>Bekal dari Chapter 2 dan efeknya pada serangan ini, sebagai (baik, judul, penjelasan).</summary>
        public IEnumerable<(bool ok, string title, string detail)> Preparation()
        {
            yield return readiness.hasIncidentResponse
                ? (true, "Rencana IR siap", "Kalau diaktifkan, sistem yang terinfeksi dan mencurigakan ditandai.")
                : (false, "Tidak ada rencana IR", "Sistem yang terinfeksi tidak ditandai, jadi kamu harus membaca gejalanya sendiri.");
            yield return readiness.hasDisasterRecovery
                ? (true, "Rencana DR siap", $"Pemulihan {GameSession.DisasterRecoveryPercent}% lebih cepat, dan RTO (batas waktu sistem boleh berhenti) terlihat di setiap sistem.")
                : (false, "Tidak ada rencana DR", $"Pemulihan tidak mendapat percepatan {GameSession.DisasterRecoveryPercent}%, dan kamu menilai sendiri sistem mana yang paling penting.");
            var unsaved = Systems.Where(x => x.IsImportant && !x.HasBackup).Select(x => x.data.displayName).ToList();
            if (unsaved.Count > 0)
                yield return (false, "Tidak dicadangkan", $"{Join(unsaved)}. Datanya hilang jika terenkripsi.");
            foreach (var group in Systems.Where(x => x.HasBackup).GroupBy(x => x.record.storageLabel))
            {
                var l = group.First().record.locations;
                yield return (!l.Contains(BackupLocation.Connected), $"Cadangan {group.Key}", $"{Join(group.Select(x => x.data.displayName))}. {GameSession.LocationEffect(l)}");
            }
        }

        /// <summary>Pengali waktu penyebaran karena software yang tidak diperbarui di Chapter 1.</summary>
        public static float SpreadFactorFor(Chapter3Database database, Readiness readiness) =>
            !string.IsNullOrEmpty(readiness.openFlaw) ? database.openFlawSpread
            : !string.IsNullOrEmpty(readiness.oldSoftware) ? database.oldSoftwareSpread : 1f;

        public static int DetectMinuteFor(Chapter3Database database, Readiness readiness) =>
            readiness.detectMinutes >= 0 ? readiness.detectMinutes : database.detectMinutesWithoutMonitoring;

        void GenerateBackups(SystemState s, System.Random random)
        {
            if (!s.HasBackup || s.record.intervalHours <= 0) return;
            int step = s.record.intervalHours * 60;
            int start = AttackAbs - database.historyHours * 60;
            for (int t = (start + step - 1) / step * step; t < AttackAbs; t += step)
            {
                bool failed = random.NextDouble() < database.failRate;
                s.backups.Add(new BackupEntry
                {
                    minute = t,
                    failed = failed,
                    corrupt = !failed && random.NextDouble() < database.corruptRate,
                    locations = LocationsAt(s.record, t),
                });
            }
            // Ransomware merusak cadangan terbaru lewat jaringan; cadangan yang punya salinan offline tidak terjangkau.
            int sabotaged = 0;
            if (s.backups.Count > 1 && !s.backups.All(HasOffline) && random.NextDouble() < database.sabotageChance)
                sabotaged = Mathf.Min(s.backups.Count - 1, random.Next(1, database.maxSabotaged + 1));
            for (int i = s.backups.Count - sabotaged; i < s.backups.Count; i++)
                if (!s.backups[i].failed && !HasOffline(s.backups[i])) s.backups[i].corrupt = true;

            // Pastikan selalu ada setidaknya satu cadangan yang benar-benar baik (yang terbaru di luar yang dirusak ransomware).
            if (s.backups.Count > 0 && s.backups.All(b => b.failed || b.corrupt))
            {
                var last = s.backups[s.backups.Count - 1 - sabotaged];
                last.failed = last.corrupt = false;
            }
            // Salinan offline harus bisa diandalkan saat server cadangannya hilang: minimal satu pasti baik.
            if (s.backups.Any(HasOffline) && !s.backups.Any(b => HasOffline(b) && !b.failed && !b.corrupt))
            {
                var offline = s.backups.Last(HasOffline);
                offline.failed = offline.corrupt = false;
            }
        }

        static bool HasOffline(BackupEntry b) => b.locations.Contains(BackupLocation.Offline);

        /// <summary>Salinan offline dipasang manual, jadi hanya ada pada cadangan tengah malam; salinan lain mengikuti frekuensinya.</summary>
        static BackupLocation[] LocationsAt(GameSession.BackupRecord record, int minute) =>
            minute % (StorageOption.OfflineIntervalHours * 60) == 0 || record.locations.All(l => l == BackupLocation.Offline)
                ? record.locations : record.locations.Where(l => l != BackupLocation.Offline).ToArray();

        /// <summary>Jalankan kejadian sebelum serangan terdeteksi. Dipanggil sekali sebelum permainan dimulai.</summary>
        public void Begin()
        {
            foreach (var s in Systems.Where(x => x.isInfected))
                Log($"{s.data.displayName} terenkripsi saat serangan dimulai.", 0);
            CheckEvents(false);
            Log($"Pesan tebusan ditemukan. Serangan terdeteksi {DetectMinute} menit setelah dimulai.", DetectMinute);
            foreach (var server in Servers.Where(x => x.targeted && x.storesBackups && !x.encrypted))
                Log($"Ransomware juga mengincar cadangan di {server.data.displayName}!", DetectMinute);
            foreach (var step in attack.spread.Where(x => x.dormant && !spreadDone.Contains(x)))
            {
                var s = Systems.FirstOrDefault(x => x.data == step.system);
                if (s == null || s.isInfected) continue;
                s.dormant = true;
                s.dormantMinute = step.minute;
                Log($"Aktivitas mencurigakan di {s.data.displayName}: ransomware sudah masuk" +
                    (step.system == attack.phishedSystem ? $" lewat email \"{readiness.keptPhishing}\"" : "") + " tetapi belum aktif.", DetectMinute);
            }
        }

        // ------------------------------------------------------------------ waktu dan aktivitas
        public void Tick(float seconds)
        {
            Minutes += seconds * database.minutesPerSecond;
            foreach (var s in Systems)
                if (s.IsIdle) s.idleMinutes += seconds * database.minutesPerSecond;
            foreach (var a in Activities.ToArray())
            {
                a.elapsed += seconds;
                if (a.elapsed < a.duration) continue;
                Activities.Remove(a);
                completing = a;
                a.onComplete();
                completing = null;
                a.finished = true;
                History.Insert(0, a);
                if (History.Count > HistoryLimit) History.RemoveAt(History.Count - 1);
            }
            CheckEvents(true);
        }

        void CheckEvents(bool afterDetection)
        {
            float now = AttackMinutes;
            foreach (var step in attack.spread)
            {
                if (spreadDone.Contains(step) || step.system == null || now < step.minute) continue;
                spreadDone.Add(step);
                var s = Systems.FirstOrDefault(x => x.data == step.system);
                if (s == null || s.isInfected) continue;
                if (!s.dormant && Contained && afterDetection) Log($"Penyebaran ke {s.data.displayName} tercegah karena serangan sudah terkendali.", step.minute);
                else if (s.isolated)
                {
                    s.shielded = true;
                    s.idleMinutes = 0f;
                    Log($"{s.data.displayName} selamat karena sudah diisolasi sebelum terjangkau.", step.minute);
                }
                else
                {
                    s.isInfected = true;
                    s.dormant = false;
                    spreadAfterDetection |= afterDetection;
                    if (afterDetection) s.lateMinute = step.minute;
                    Log($"Ransomware menyebar: {s.data.displayName} terenkripsi.", step.minute);
                }
            }

            foreach (var server in Servers)
            {
                int at = server.encryptMinute;
                if (at < 0 || server.encrypted || server.isolated || !server.storesBackups || now < at ||
                    (Contained && afterDetection && !server.targeted)) continue;
                server.encrypted = true;
                server.encryptedAt = at;
                Log($"{server.data.displayName} terjangkau ransomware. Semua cadangan di sana ikut terenkripsi.", at);
            }

            // Sistem terinfeksi tanpa cadangan yang masih dapat dipakai otomatis dinyatakan gagal dipulihkan.
            foreach (var s in Systems)
            {
                if (!s.NeedsRestore || s.busy || s.backups.Any(IsUsable)) continue;
                s.outcome = Outcome.Failed;
                s.failureReason = !s.HasBackup ? "tidak dicadangkan pada Chapter 2" : "tidak ada cadangan yang masih dapat dipakai";
                Log($"{s.data.displayName} tidak dapat dipulihkan: {s.failureReason}.");
            }
        }

        bool StartActivity(ActivityKind kind, object target, string label, float duration, ActivityGuide guide, Action onComplete, Action onCancel = null)
        {
            if (StaffFree <= 0)
            {
                Log("Semua staf IT sedang sibuk. Tunggu aktivitas selesai atau tekan Sewa Kontraktor.");
                return false;
            }
            Activities.Add(new Activity { kind = kind, target = target, label = label, duration = Mathf.Max(0.5f, duration * Speed), guide = guide, onComplete = onComplete, onCancel = onCancel });
            Log(label + " dimulai.");
            return true;
        }

        /// <summary>Aktivitas yang sedang berjalan untuk sebuah sistem, server, atau cadangan (null = tidak ada).</summary>
        public Activity Running(ActivityKind kind, object target) =>
            Activities.FirstOrDefault(a => a.kind == kind && a.target == target);

        /// <summary>Batalkan aktivitas yang sedang berjalan.
        /// Kondisi sistem tidak berubah dan IT Staff kembali bebas.</summary>
        public void Cancel(Activity a)
        {
            if (!a.CanCancel || !Activities.Remove(a)) return;
            a.onCancel();
            a.cancelled = true;
            a.success = false;
            a.finished = true;
            a.result = "Dibatalkan oleh pemain. Kondisi sistem tidak berubah.";
            History.Insert(0, a);
            if (History.Count > HistoryLimit) History.RemoveAt(History.Count - 1);
            Log(a.label + " dibatalkan.");
        }

        void Log(string message, float attackMinute = -1)
        {
            float at = attackMinute >= 0 ? attackMinute : AttackMinutes;
            if (completing != null && completing.result == null) completing.result = message;
            Logged?.Invoke($"[{Clock(AttackAbs + Mathf.FloorToInt(at))}] {message}");
        }

        public void Hire()
        {
            if (!CanHire) return;
            Contractors++;
            Log("Kontraktor bergabung membantu staf IT.");
        }

        // ------------------------------------------------------------------ aksi 1: Incident Response
        /// <summary>Mengembalikan umpan balik untuk pemain.</summary>
        string chosenResponse = "";

        public string ChooseResponse(ResponseOption option)
        {
            chosenResponse = option.label;
            ResponseActivated = option.activatesIncidentResponse && readiness.hasIncidentResponse;
            if (option.activatesIncidentResponse && !readiness.hasIncidentResponse)
                return "Rencana penanganan insiden (IR) tidak dapat diaktifkan karena belum disiapkan pada Chapter 2. Penanganan berjalan tanpa rencana.";
            return option.feedback + ApplyConsequences(option);
        }

        /// <summary>Akibat nyata pilihan yang salah: uang keluar, dan ransomware menyebar selama waktu terbuang.
        /// Mengembalikan laporan singkat untuk popup.</summary>
        string ApplyConsequences(ResponseOption option)
        {
            if (option.ransomCost <= 0 && option.minutesLost <= 0) return "";
            var text = new StringBuilder("\n\n<b>Akibatnya:</b>");
            if (option.ransomCost > 0)
            {
                RansomPaid = option.ransomCost;
                Log($"Tebusan {Chapter3Controller.Rupiah(RansomPaid)} dibayar, tetapi data tetap terkunci.");
                text.Append($"\n- Perusahaan kehilangan <b>{Chapter3Controller.Rupiah(RansomPaid)}</b>, dan sisa uang tim IT habis.");
            }

            var clean = Systems.Where(x => !x.isInfected).ToList();
            var safe = Servers.Where(x => !x.encrypted).ToList();
            float before = Minutes;
            Minutes += option.minutesLost;
            CheckEvents(true);
            // Dinyalakan ulang: semua sistem mencurigakan terenkripsi. Menunggu: setidaknya satu, yang paling dekat waktunya.
            var activated = option.triggersDormant ? Systems.Where(x => x.dormant).ToList()
                : option.spreadGuaranteed && clean.All(x => !x.isInfected) ? Systems.Where(x => x.dormant).OrderBy(x => x.dormantMinute).Take(1).ToList()
                : new List<SystemState>();
            foreach (var s in activated)
            {
                s.isInfected = true;
                s.dormant = false;
                s.lateMinute = Mathf.FloorToInt(AttackMinutes);
                spreadAfterDetection = true;
                Log(option.triggersDormant ? $"Ransomware di {s.data.displayName} aktif saat komputer dinyalakan ulang. Sistem terenkripsi."
                                           : $"Ransomware menyebar: {s.data.displayName} terenkripsi.");
            }

            mistake = option.mistake;
            lostMinutes = Mathf.RoundToInt(Minutes - before);
            lostTo = clean.Where(x => x.isInfected).Select(x => x.data.displayName)
                          .Concat(safe.Where(x => x.encrypted).Select(x => x.data.displayName)).ToList();
            text.Append($"\n- <b>{lostMinutes} menit</b> terbuang, sekarang jam {Clock(AttackAbs + Mathf.FloorToInt(AttackMinutes))}.");
            text.Append(lostTo.Count > 0 ? $"\n- Selama itu <b>{Join(lostTo)}</b> ikut terenkripsi."
                                         : "\n- Ransomware masih aktif dan terus menyebar.");
            return text.ToString();
        }

        // ------------------------------------------------------------------ aksi 2: isolasi
        public void Isolate(SystemState s)
        {
            if (s.isolated || s.busy) return;
            s.busy = StartActivity(ActivityKind.Isolate, s, "Isolasi " + s.data.displayName, database.isolateSeconds, ActivityGuide.IsolateSystem, () =>
            {
                s.busy = false;
                s.isolated = true;
                bool cleaned = s.dormant;
                s.savedInTime |= cleaned;
                s.dormant = false;
                Log(s.data.displayName + (cleaned ? " terisolasi dan dibersihkan sebelum sempat terenkripsi." : " sudah terisolasi.") + (Contained ? " Penyebaran serangan terkendali." : ""));
                if (s.IsIdle)
                    Log($"{s.data.displayName} masih sehat, tetapi sekarang tidak bisa dipakai. Rugi {Chapter3Controller.Rupiah(IdleLossPerMinute(s))} per menit sampai disambungkan lagi.");
            }, () => s.busy = false);
        }

        public void Reconnect(SystemState s)
        {
            if (!s.isolated || s.busy) return;
            s.busy = StartActivity(ActivityKind.Reconnect, s, "Menghubungkan " + s.data.displayName, database.reconnectSeconds, ActivityGuide.Reconnect, () =>
            {
                s.busy = false;
                s.isolated = false;
                Log(s.data.displayName + " terhubung kembali." + (Contained ? "" : " Serangan dapat menyebar lagi!"));
            }, () => s.busy = false);
        }

        /// <summary>Sisa menit sebelum server terjangkau ransomware yang membuat statusnya "TERANCAM".</summary>
        public const int ImminentMinutes = 15;

        /// <summary>
        /// Ancaman terhadap server cadangan: 0 aman (terisolasi, offline, kosong, sudah terenkripsi, tidak terjangkau
        /// atau serangan sudah terkendali), 1 berisiko (masih terhubung ke jaringan yang terserang),
        /// 2 terancam (ransomware akan menjangkaunya dalam <see cref="ImminentMinutes"/> menit).
        /// </summary>
        public int ThreatLevel(ServerState s, out int minutesLeft)
        {
            minutesLeft = -1;
            int at = s.encryptMinute;
            if (at < 0 || s.encrypted || s.isolated || s.IsOffline || !s.storesBackups || (Contained && !s.targeted)) return 0;
            minutesLeft = Mathf.Max(0, Mathf.CeilToInt(at - AttackMinutes));
            return minutesLeft <= ImminentMinutes ? 2 : 1;
        }

        public void Isolate(ServerState s)
        {
            if (s.isolated || s.busy || s.encrypted || s.IsOffline) return;
            s.busy = StartActivity(ActivityKind.Isolate, s, "Isolasi " + s.data.displayName, database.isolateSeconds, ActivityGuide.IsolateServer, () =>
            {
                s.busy = false;
                s.isolated = true;
                Log(s.data.displayName + (s.encrypted ? " terisolasi, tetapi isinya sudah terenkripsi." : " terlindungi dari serangan."));
            }, () => s.busy = false);
        }

        // ------------------------------------------------------------------ aksi 3 dan 4: cadangan dan pemulihan
        ServerState ServerFor(BackupLocation l) => Servers.FirstOrDefault(s => s.data.location == l);

        /// <summary>Lokasi salinan yang masih dapat dipakai; offline dipakai terakhir karena paling lambat.</summary>
        public BackupLocation? UsableLocation(BackupEntry b)
        {
            bool offline = false;
            foreach (var l in b.locations)
            {
                if (l == BackupLocation.Offline) { offline = true; continue; }
                var server = ServerFor(l);
                if (server == null || !server.encrypted) return l;
            }
            return offline ? BackupLocation.Offline : (BackupLocation?)null;
        }

        public BackupState StateOf(BackupEntry b) =>
            b.failed ? BackupState.Failed
            : UsableLocation(b) == null ? BackupState.Encrypted
            : b.verified == false ? BackupState.Corrupt
            : b.verified == true ? BackupState.Verified
            : BackupState.Unknown;

        public bool IsUsable(BackupEntry b) => StateOf(b) == BackupState.Verified || StateOf(b) == BackupState.Unknown;

        public void Investigate(SystemState s)
        {
            if (s.busy) return;
            s.busy = StartActivity(ActivityKind.Investigate, s, "Investigasi cadangan " + s.data.displayName, database.investigateSeconds, ActivityGuide.Investigate, () =>
            {
                s.busy = false;
                s.investigated = true;
                var latest = s.backups.Skip(Mathf.Max(0, s.backups.Count - database.investigateCount)).ToList();
                int failed = latest.Count(b => b.failed), corrupt = 0;
                foreach (var b in latest)
                    if (!b.failed && b.corrupt && b.verified == null) { b.verified = false; corrupt++; }
                Log($"{s.data.displayName}: dari {latest.Count} cadangan terbaru, {failed} pekerjaan gagal dan {corrupt} salinan rusak ditemukan.");
            });
        }

        public void Verify(SystemState s, BackupEntry b)
        {
            if (s.busy || StateOf(b) != BackupState.Unknown) return;
            int before = s.handledOrder;
            s.busy = StartActivity(ActivityKind.Verify, b, $"Verifikasi cadangan {TimeLabel(b.minute)} {s.data.displayName}", database.verifySeconds, ActivityGuide.Verify, () =>
            {
                s.busy = false;
                b.verified = !b.corrupt;
                Log($"Cadangan {TimeLabel(b.minute)} {s.data.displayName} " + (b.corrupt ? "rusak dan tidak dapat dipakai." : "terverifikasi utuh."));
            }, () => { s.busy = false; s.handledOrder = before; });
            if (s.busy && s.handledOrder == 0) s.handledOrder = ++handledCount;
        }

        public RestoreCheck CanRestore(SystemState s, BackupEntry b) =>
            !s.NeedsRestore ? RestoreCheck.NotNeeded
            : s.busy ? RestoreCheck.Busy
            : !Contained ? RestoreCheck.NotContained
            : !IsUsable(b) ? RestoreCheck.Unusable
            : RestoreCheck.Ok;

        public float RestoreSeconds(BackupEntry b)
        {
            float extra = UsableLocation(b) == BackupLocation.Offline ? ServerFor(BackupLocation.Offline)?.data.restoreExtraSeconds ?? 0f : 0f;
            return database.restoreSeconds * readiness.restoreMultiplier * (readiness.hasDisasterRecovery ? GameSession.DisasterRecoveryRestore : 1f) + extra;
        }

        int handledCount;

        /// <summary>Pemulihan pertama menentukan nilai prioritas.</summary>
        public void Restore(SystemState s, BackupEntry b)
        {
            if (CanRestore(s, b) != RestoreCheck.Ok) return;
            // Sistem yang lebih dulu ditangani dan cadangannya masih diverifikasi atau dipulihkan tidak dihitung salah urutan:
            // pemain mengerjakan sistem lain sambil menunggu. Memverifikasi semuanya asal urut tetap dinilai salah.
            bool Handled(SystemState x) => (s.handledOrder == 0 || (x.handledOrder > 0 && x.handledOrder < s.handledOrder)) && Activities.Any(a => (a.kind == ActivityKind.Verify || a.kind == ActivityKind.Restore) &&
                                                               a.target is BackupEntry t && x.backups.Contains(t));
            var candidates = Systems.Where(x => x.NeedsRestore && !Handled(x) && x.backups.Any(IsUsable)).ToList();
            if (candidates.Count == 0) candidates = Systems.Where(x => x.NeedsRestore).ToList();

            s.busy = StartActivity(ActivityKind.Restore, b, $"Pemulihan {s.data.displayName} dari {TimeLabel(b.minute)}", RestoreSeconds(b),
                UsableLocation(b) == BackupLocation.Offline ? ActivityGuide.RestoreOffline : ActivityGuide.Restore, () => CompleteRestore(s, b), () => CancelRestore(s));
            if (!s.busy) return;
            var expected = candidates.OrderBy(x => x.data.priority).First();
            restoreOrder.Add((s, expected));
            if (FirstRestored != null) return;
            FirstRestored = s;
            expectedFirst = expected;
        }

        /// <summary>Urutan pemulihan yang dimulai; yang dibatalkan dihapus agar salah tekan tidak memengaruhi nilai prioritas.</summary>
        readonly List<(SystemState system, SystemState expected)> restoreOrder = new List<(SystemState, SystemState)>();

        void CancelRestore(SystemState s)
        {
            s.busy = false;
            restoreOrder.RemoveAt(restoreOrder.FindLastIndex(x => x.system == s));
            FirstRestored = restoreOrder.Count > 0 ? restoreOrder[0].system : null;
            expectedFirst = restoreOrder.Count > 0 ? restoreOrder[0].expected : null;
        }

        void CompleteRestore(SystemState s, BackupEntry b)
        {
            s.busy = false;
            if (b.corrupt || !IsUsable(b))
            {
                if (b.corrupt) // server yang terenkripsi di tengah pemulihan bukan karena lupa verifikasi
                {
                    s.failedRestores++;
                    if (completing != null) s.wastedMinutes += completing.duration * database.minutesPerSecond;
                }
                if (completing != null) completing.success = false;
                if (b.corrupt) b.verified = false;
                Log($"Pemulihan {s.data.displayName} dari {TimeLabel(b.minute)} gagal: cadangan {(b.corrupt ? "rusak" : "tidak dapat dipakai")}. Pilih cadangan lain.");
                return;
            }
            s.outcome = Outcome.Restored;
            s.restoredFrom = b;
            Log($"{s.data.displayName} berhasil dipulihkan dari {TimeLabel(b.minute)}. Data hilang {DataGapText(b)}.");
        }

        // ------------------------------------------------------------------ waktu
        public static string Clock(int abs) => $"{abs / 60 % 24:00}:{abs % 60:00}";

        /// <summary>Contoh: "Hari ini 16:00", "Kemarin 20:00".</summary>
        public string TimeLabel(int minute)
        {
            int day = Mathf.FloorToInt(minute / 1440f) - AttackAbs / 1440;
            string d = day == 0 ? "Hari ini" : day == -1 ? "Kemarin" : $"{-day} hari lalu";
            return d + " " + Clock(minute);
        }

        public string DataGapText(BackupEntry b)
        {
            int gap = AttackAbs - b.minute;
            return gap < 60 ? $"{gap} menit" : $"{gap / 60} jam {gap % 60:00} menit";
        }

        // ------------------------------------------------------------------ hasil
        /// <summary>Kerugian karena gangguan operasional: lama gangguan x kerugian per jam.</summary>
        public long DowntimeLoss => (long)Mathf.Round(Mathf.Floor(AttackMinutes) / 60f * database.lossPerHour);

        /// <summary>Kerugian karena data sistem yang gagal dipulihkan hilang.</summary>
        public long DataLoss => Systems.Where(s => s.outcome == Outcome.Failed).Sum(s => (long)s.data.lossIfFailed);

        /// <summary>Kerugian perusahaan = kerugian data hilang + kerugian gangguan operasional + tebusan yang dibayar.</summary>
        public long CalculateLoss() => DataLoss + DowntimeLoss + IdleLoss + RansomPaid + LeakLoss;

        /// <summary>Kerugian karena sistem sehat ikut diisolasi.</summary>
        public long IdleLoss => IdleSystems.Sum(IdleLossOf);
        public long IdleLossPerMinute(SystemState s) => database.idleLossPerHour / (s.IsImportant ? 60 : 300);
        public IEnumerable<SystemState> IdleSystems => Systems.Where(s => s.idleMinutes >= 1f);
        long IdleLossOf(SystemState s) => Mathf.FloorToInt(s.idleMinutes) * IdleLossPerMinute(s);
        /// <summary>RTO hanya diketahui jika pemain menyiapkan rencana DR.</summary>
        public bool ShowsRto => readiness.hasDisasterRecovery;

        /// <summary>Jawaban atas ancaman penyebaran data; null = belum atau tidak ditanya.</summary>
        public LeakOption Leak { get; private set; }
        /// <summary>Kerugian karena data yang dicuri, termasuk uang yang dibayar agar data dihapus.</summary>
        public long LeakLoss => Leak == null ? 0 : (long)Leak.loss + Leak.ransomCost;
        public bool CanAskLeak => Leak == null && database.leakOptions != null && database.leakOptions.Length > 0;

        public string LeakCost(LeakOption option) =>
            (option.ransomCost > 0 ? $"tebusan {Chapter3Controller.Rupiah(option.ransomCost)}, ditambah " : "") +
            (option.correct ? "biaya memberi tahu dan membantu pelanggan" : "ganti rugi dan pelanggan yang pergi") +
            (option.ransomCost > 0 ? " " + Chapter3Controller.Rupiah(option.loss) : "");

        public void ChooseLeak(LeakOption option)
        {
            Leak = option;
            Log(option.resultTitle + ".");
        }

        public int LossPerHour => database.lossPerHour;

        /// <summary>Penjelasan singkat kenapa perusahaan rugi sebesar ini, ditampilkan sebelum skor.</summary>
        static string Duration(int m) => m < 60 ? $"{m} menit" : m % 60 == 0 ? $"{m / 60} jam" : $"{m / 60} jam {m % 60} menit";

        public string LossBreakdown()
        {
            var s = new StringBuilder();
            int minutes = Mathf.FloorToInt(AttackMinutes);
            string R(long v) => Chapter3Controller.Rupiah(v);

            s.Append($"<b>Total kerugian: <color=#C0392B>{R(CalculateLoss())}</color></b>\n\n");

            // 1. Gangguan operasional
            s.Append($"<b>1. Operasional berhenti {Duration(minutes)}: {R(DowntimeLoss + IdleLoss)}</b>\n");
            s.Append($"<margin-left=4%>Dari serangan jam {Clock(AttackAbs)} (terdeteksi jam {Clock(AttackAbs + DetectMinute)}) sampai pemulihan selesai jam {Clock(AttackAbs + minutes)}, " +
                     $"perusahaan tidak bisa bekerja. Setiap jam rugi {R(database.lossPerHour)}.</margin>\n");

            foreach (var x in IdleSystems)
                s.Append($"<margin-left=4%>- {x.data.displayName} sehat tetapi diisolasi {Duration(Mathf.FloorToInt(x.idleMinutes))}: tambahan {R(IdleLossOf(x))}.</margin>\n");

            // 2. Data hilang permanen
            var failed = Systems.Where(x => x.outcome == Outcome.Failed).ToList();
            s.Append($"<b>2. Data hilang permanen: {R(DataLoss)}</b>\n");
            if (failed.Count == 0) s.Append("<margin-left=4%>Tidak ada. Semua sistem berhasil dipulihkan.</margin>\n");
            for (int i = 0; i < failed.Count; i++)
            {
                var x = failed[i];
                string why = string.IsNullOrEmpty(x.failureReason) ? "belum dipulihkan" : x.failureReason;
                // Indentasi dibuka sekali dan ditutup di baris terakhir agar baris terbungkus tetap menjorok.
                s.Append($"{(i == 0 ? "<margin-left=4%>" : "")}- {x.data.displayName} ({R(x.data.lossIfFailed)}): {why}.{(i == failed.Count - 1 ? "</margin>" : "")}\n");
            }

            int number = 3;
            // 3. Data sejak cadangan terakhir ikut hilang walaupun pemulihan berhasil
            var restored = Systems.Where(x => x.isInfected && x.outcome == Outcome.Restored && x.restoredFrom != null).ToList();
            if (restored.Count > 0)
            {
                s.Append($"<b>{number++}. Data terbaru tetap hilang</b>\n");
                s.Append("<margin-left=4%>Cadangan hanya berisi data sampai saat cadangan dibuat. Data setelahnya hilang dan harus diinput ulang:\n");
                foreach (var x in restored)
                    s.Append($"- {x.data.displayName}: {Duration(AttackAbs - x.restoredFrom.minute)} terakhir (cadangan {TimeLabel(x.restoredFrom.minute)})\n");
                s.Append("</margin>");
            }

            if (RansomPaid > 0)
                s.Append($"<b>{number++}. Tebusan: {R(RansomPaid)}</b>\n<margin-left=4%>Uang dibayarkan ke peretas, tetapi kuncinya tidak bisa membuka data.</margin>\n");
            if (Leak != null)
                s.Append($"<b>{number}. {Leak.resultTitle}: {R(LeakLoss)}</b>\n<margin-left=4%>{Leak.consequence}\nUntuk apa: {LeakCost(Leak)}.</margin>\n");

            s.Append("\n<i>Tips: isolasi lebih cepat, cadangkan lebih sering, dan verifikasi cadangan agar kerugian lebih kecil.</i>");
            return s.ToString();
        }

        /// <summary>Contoh: "A", "A dan B", "A, B, dan C".</summary>
        public static string Join(IEnumerable<string> names) => ResultScreen.JoinNames(names);

        /// <summary>Nama sistem yang cadangannya disimpan di server ini.</summary>
        IEnumerable<string> StoredIn(ServerState server) =>
            Systems.Where(s => s.backups.Any(b => b.locations.Contains(server.data.location))).Select(s => s.data.displayName);

        /// <summary>Kenapa sebuah sistem penting gagal dipulihkan, dan apa yang seharusnya dilakukan.</summary>
        string FailureDetail(SystemState s)
        {
            string loss = $"Kerugian {Chapter3Controller.Rupiah(s.data.lossIfFailed)}. ";
            if (!s.HasBackup) return loss + "Sistem penting ini tidak dicadangkan di Chapter 2, jadi datanya tidak bisa dikembalikan.";
            var lost = Servers.Where(x => x.encrypted && s.backups.Any(b => b.locations.Contains(x.data.location))).ToList();
            return lost.Count > 0
                ? loss + $"Cadangannya ada di {Join(lost.Select(x => x.data.displayName))}, yang ikut terenkripsi sebelum sistem ini selesai dipulihkan."
                : loss + "Tidak ada cadangannya yang masih dapat dipakai.";
        }

        /// <summary>Penanda hijau "Benar" atau merah "Salah" pada ringkasan keputusan.</summary>
        static string Mark(bool ok) => ok ? "<color=#1d7a32>Benar</color> -" : "<color=#b42318>Salah</color> -";

        /// <param name="report">Diisi kategori dan kartu keputusan untuk layar hasil (opsional).</param>
        public int CalculateScore(out string summary, ResultScreen.Report report = null)
        {
            var r = report ?? new ResultScreen.Report();
            var s = new StringBuilder();
            int response = ResponseActivated ? ResponsePoints : 0;
            s.Append($"<b>1. Aktifkan rencana IR: {response}/{ResponsePoints}</b>\n");
            if (response > 0)
                s.Append($"   {Mark(true)} Rencana IR diaktifkan sebagai tindakan pertama, sehingga tim langsung tahu sistem mana yang terinfeksi dan langkah apa yang harus diambil.\n");
            else
                s.Append(readiness.hasIncidentResponse
                    ? $"   {Mark(false)} Rencana IR seharusnya diaktifkan sebagai tindakan pertama. Membayar tebusan, menyalakan ulang, atau menunggu tidak menghentikan serangan.{MistakeText}\n"
                    : $"   {Mark(false)} Rencana IR belum disiapkan pada Chapter 2, sehingga tidak dapat diaktifkan.\n");

            if (response > 0)
                r.Add(true, "Rencana IR", "Rencana IR diaktifkan sebagai tindakan pertama",
                      "Tim langsung tahu sistem mana yang terinfeksi dan langkah apa yang harus diambil.");
            else if (readiness.hasIncidentResponse)
                r.Add(false, "Rencana IR", "Rencana IR tidak diaktifkan lebih dulu",
                      $"Pilihanmu: {chosenResponse}. Itu tidak menghentikan serangan.{MistakeText} Seharusnya aktifkan rencana IR dulu.");
            else
                r.Add(false, "Rencana IR", "Rencana IR belum disiapkan di Chapter 2", 
                      "Tanpa rencana IR, tidak ada panduan saat serangan terjadi. Siapkan rencana IR di Chapter 2." +
                      (lostMinutes > 0 && RansomPaid == 0 ? $" Pilihanmu: {chosenResponse}.{MistakeText}" : ""));

            if (RansomPaid > 0)
            {
                string paid = $"Perusahaan kehilangan {Chapter3Controller.Rupiah(RansomPaid)} dan {lostMinutes} menit, tetapi data tetap terkunci. " +
                              "Peretas tidak wajib menepati janji, dan uangnya membiayai serangan berikutnya. Pulihkan data dari cadangan yang bersih.";
                s.Append($"   {Mark(false)} Membayar tebusan. {paid}\n");
                r.Add(false, "Tebusan", $"Membayar tebusan {Chapter3Controller.Rupiah(RansomPaid)}", paid + " Skor tidak berkurang karena ini.");
            }

            var infected = Systems.Where(x => x.isInfected).Select(x => x.data.displayName).ToList();
            // Poin hanya jika pemain benar-benar mengisolasi (atau memulihkan) semua sistem terinfeksi
            // dan ransomware tidak sempat menyebar setelah terdeteksi.
            var notIsolated = Systems.Where(x => x.isInfected && !x.isolated && x.outcome != Outcome.Restored)
                                     .Select(x => x.data.displayName).ToList();
            int isolation = !spreadAfterDetection && notIsolated.Count == 0 ? IsolationPoints : 0;
            var late = Systems.Where(x => x.lateMinute >= 0).OrderBy(x => x.lateMinute).ToList();
            string isolationWrong = spreadAfterDetection
                ? $"{Join(late.Select(x => $"{x.data.displayName} (jam {Clock(AttackAbs + x.lateMinute)})"))} terenkripsi setelah serangan terdeteksi jam " +
                  $"{Clock(AttackAbs + DetectMinute)}. Isolasi semua sistem TERINFEKSI dan MENCURIGAKAN lebih cepat." +
                  (lostMinutes > 0 ? $" {lostMinutes} menit terbuang karena {mistake}." : "")
                : $"{Join(notIsolated)} tidak diisolasi, sehingga ransomware masih dapat menyebar ke sistem lain.";
            s.Append($"<b>2. Isolasi sistem terinfeksi: {isolation}/{IsolationPoints}</b>\n");
            s.Append(isolation > 0
                ? $"   {Mark(true)} {Join(infected)} diisolasi sebelum ransomware sempat menyebar, sehingga sistem lain tetap aman.\n"
                : $"   {Mark(false)} {isolationWrong}\n");

            if (isolation > 0)
                r.Add(true, "Isolasi", "Sistem terinfeksi diisolasi tepat waktu",
                      $"{Join(infected)} diisolasi sebelum ransomware menyebar, sehingga sistem lain aman.");
            else
                r.Add(false, "Isolasi", spreadAfterDetection
                          ? (late.Count == 1 ? $"{late[0].data.displayName} terlambat diisolasi" : $"{late.Count} sistem terlambat diisolasi")
                          : notIsolated.Count == 1 ? $"{notIsolated[0]} tidak diisolasi" : $"{notIsolated.Count} sistem tidak diisolasi",
                      isolationWrong);

            // Sistem mencurigakan yang sempat diselamatkan, dan server cadangan. Server tidak punya poin sendiri:
            // jika terenkripsi, akibatnya terasa pada poin pemulihan.
            foreach (var x in Systems.Where(x => x.savedInTime && !x.isInfected))
                r.Add(true, "Isolasi", $"{x.data.displayName} diselamatkan", "Diisolasi saat masih mencurigakan, sebelum sempat terenkripsi.");
            foreach (var x in IdleSystems)
            {
                string idle = $"Sistem ini sehat, tetapi terputus {Duration(Mathf.FloorToInt(x.idleMinutes))} sehingga kerugian bertambah {Chapter3Controller.Rupiah(IdleLossOf(x))}. " +
                              "Isolasi hanya yang terinfeksi dan mencurigakan. Kalau terlanjur, tekan Sambungkan Lagi. Skor tidak berkurang karena ini.";
                s.Append($"   {Mark(false)} {x.data.displayName} diisolasi tanpa perlu. {idle}\n");
                r.Add(false, "Isolasi", $"{x.data.displayName} diisolasi tanpa perlu", idle);
            }
            foreach (var x in Servers.Where(x => x.storesBackups && !x.IsOffline))
                if (x.encrypted)
                {
                    s.Append($"   {Mark(false)} {x.data.displayName} terenkripsi, sehingga cadangan di sana hilang.\n");
                    r.Add(false, "Lindungi cadangan", $"{x.data.displayName} terenkripsi",
                          $"Terenkripsi jam {Clock(AttackAbs + x.encryptedAt)}, sehingga cadangan {Join(StoredIn(x))} di sana hilang. " +
                          "Isolasi server ini di tab Server Cadangan sebelum terjangkau.");
                }
                else if (x.isolated)
                    r.Add(true, "Lindungi cadangan", $"{x.data.displayName} dilindungi", $"Server diisolasi, sehingga cadangan {Join(StoredIn(x))} di sana tidak ikut terenkripsi.");

            int priority = FirstRestored != null && FirstRestored.data.priority == expectedFirst.data.priority ? PriorityPoints : 0;
            s.Append($"<b>3. Sistem yang dipulihkan lebih dulu: {priority}/{PriorityPoints}</b>\n");
            if (FirstRestored != null)
                s.Append(priority > 0
                    ? $"   {Mark(true)} {FirstRestored.data.displayName} dipulihkan lebih dulu karena {FirstRestored.data.reason}\n"
                    : $"   {Mark(false)} Pilihanmu {FirstRestored.data.displayName}. Seharusnya {expectedFirst.data.displayName}, karena {expectedFirst.data.reason}\n");

            // Urutan pemulihan yang benar di antara sistem yang terinfeksi.
            var order = Systems.Where(x => x.isInfected && x.IsImportant).OrderBy(x => x.data.priority).ToList();
            string orderText = order.Count > 1 ? $" Urutan yang benar: {string.Join(", lalu ", order.Select(x => x.data.displayName))}." : "";
            if (FirstRestored == null)
                r.Add(false, "Prioritas pemulihan", "Tidak ada sistem yang dipulihkan",
                      order.Count == 0 ? "Tidak ada sistem penting yang terinfeksi."
                      : $"Seharusnya {order[0].data.displayName} dulu, karena {order[0].data.reason}{orderText}");
            else if (priority > 0)
                r.Add(true, "Prioritas pemulihan", $"{FirstRestored.data.displayName} dipulihkan lebih dulu", "Karena " + FirstRestored.data.reason);
            else
                r.Add(false, "Prioritas pemulihan", $"Salah urutan: {FirstRestored.data.displayName} dipulihkan lebih dulu",
                      $"Seharusnya {expectedFirst.data.displayName} dulu, karena {expectedFirst.data.reason}");

            // Pemulihan gagal = 30 poin pemulihan tidak didapat (sama dengan +30 lalu -30 pada rancangan).
            // Membayar tebusan dan memulihkan dari cadangan rusak tidak mengurangi poin (sesuai flowchart); akibatnya waktu, uang, dan kerugian.
            int failedRestores = Systems.Sum(x => x.failedRestores);
            int restore = Recovered ? RestorePoints : 0;
            s.Append($"<b>4. Pulihkan data dari cadangan: {restore}/{RestorePoints}</b>\n");
            foreach (var x in Systems.Where(x => x.isInfected))
                s.Append(x.outcome == Outcome.Restored
                    ? $"   {Mark(true)} {x.data.displayName} dipulihkan dari cadangan {TimeLabel(x.restoredFrom.minute)}" +
                      (x.restoredFrom.verified == true ? " yang sudah diverifikasi utuh" : "") + $", data hilang {DataGapText(x.restoredFrom)}.\n"
                    : $"   {Mark(false)} {x.data.displayName} gagal dipulihkan: {x.failureReason}.{(x.IsImportant ? "" : " Bukan sistem penting, jadi poin pemulihan tidak berkurang.")}\n");
            foreach (var x in Systems.Where(x => x.isInfected))
                if (x.outcome == Outcome.Restored)
                    r.Add(true, "Pulihkan data", $"{x.data.displayName} dipulihkan",
                          $"Dari cadangan {TimeLabel(x.restoredFrom.minute)}" + (x.restoredFrom.verified == true ? " yang sudah diverifikasi utuh" : "") +
                          $". Data hilang {DataGapText(x.restoredFrom)}.");
                else if (!x.IsImportant)
                    r.Add(false, "Isolasi", $"{x.data.displayName} hilang",
                          "Bukan sistem penting, jadi poin pemulihan tidak berkurang. " +
                          (x.lateMinute >= 0 ? $"Tetapi sistem ini terenkripsi jam {Clock(AttackAbs + x.lateMinute)} karena terlambat diisolasi." : "Isolasi lebih cepat agar tidak ikut terenkripsi."));
                else
                    r.Add(false, "Pulihkan data", $"{x.data.displayName} gagal dipulihkan", FailureDetail(x));
            if (failedRestores > 0)
            {
                s.Append($"   {Mark(false)} {failedRestores}x memulihkan dari cadangan rusak. Verifikasi cadangan dulu sebelum memulihkan.\n");
                r.Add(false, "Pulihkan data", $"{failedRestores}x memulihkan dari cadangan rusak", $"{Join(Systems.Where(x => x.failedRestores > 0).Select(x => $"{x.data.displayName} {x.failedRestores}x"))}. " +
                      $"Sekitar {Mathf.RoundToInt(Systems.Sum(x => x.wastedMinutes))} menit terbuang, sehingga kantor lumpuh lebih lama. Tekan Verifikasi dulu sebelum Pulihkan. Skor tidak berkurang karena ini.");
            }

            if (Leak != null)
            {
                s.Append($"<b>Pencurian data (tanpa poin)</b>\n   {Mark(Leak.correct)} {Leak.resultTitle}. {Leak.consequence}\n");
                r.Add(Leak.correct, "Pencurian data", Leak.resultTitle, Leak.consequence +
                      (Leak.correct ? "" : $" Kerugian bertambah {Chapter3Controller.Rupiah(LeakLoss)}. Seharusnya beri tahu pelanggan dan laporkan paling lambat 3 x 24 jam. Skor tidak berkurang karena ini."));
            }

            if (Contractors > 0) s.Append($"\nBiaya kontraktor: {Chapter3Controller.Rupiah(ContractorCost)}. Sisa uang: {Chapter3Controller.Rupiah(Money)}\n");
            s.Append($"\nKerugian perusahaan: {Chapter3Controller.Rupiah(CalculateLoss())} " +
                     $"(data hilang {Chapter3Controller.Rupiah(DataLoss)} + gangguan operasional {Chapter3Controller.Rupiah(DowntimeLoss + IdleLoss)}{(RansomPaid > 0 ? $" + tebusan {Chapter3Controller.Rupiah(RansomPaid)}" : "")}{(LeakLoss > 0 ? $" + pencurian data {Chapter3Controller.Rupiah(LeakLoss)}" : "")})\n");

            int total = Mathf.Clamp(response + isolation + priority + restore, 0, 100);
            r.total = total;
            r.AddCategory("Aktifkan rencana IR", response, ResponsePoints);
            r.AddCategory("Isolasi sistem terinfeksi", isolation, IsolationPoints, "harus semua");
            r.AddCategory("Prioritas pemulihan", priority, PriorityPoints);
            r.AddCategory("Pulihkan data dari cadangan", restore, RestorePoints, "semua yang penting");
            r.note = $"Kerugian perusahaan: {Chapter3Controller.Rupiah(CalculateLoss())}" +
                     (Contractors > 0 ? $"\nBiaya kontraktor: {Chapter3Controller.Rupiah(ContractorCost)}" : "");
            s.Append($"\n<b>Total Chapter 3: {total} / 100</b>");
            summary = s.ToString();
            return total;
        }
    }
}
