using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chapter3
{
    /// <summary>Penyebaran ransomware ke satu sistem pada menit tertentu setelah serangan dimulai.</summary>
    public class SpreadStep
    {
        public Chapter3System system;
        public int minute;
        /// <summary>Ransomware sudah masuk ke sistem ini sebelum serangan terdeteksi dan tetap aktif pada menitnya,
        /// walaupun sistem lain sudah diisolasi. Hanya mengisolasi sistem ini yang mencegahnya.</summary>
        public bool dormant;
    }

    /// <summary>Satu serangan Chapter 3 hasil acakan.</summary>
    public class Chapter3Attack
    {
        /// <summary>Jam serangan dimulai, dalam menit sejak 00:00.</summary>
        public int startMinute;
        /// <summary>Sistem yang langsung terenkripsi saat serangan dimulai.</summary>
        public readonly List<Chapter3System> infectedSystems = new List<Chapter3System>();
        /// <summary>Sistem yang terjangkau berikutnya, urut waktu.</summary>
        public readonly List<SpreadStep> spread = new List<SpreadStep>();
        /// <summary>Menit tiap server cadangan ikut terenkripsi (server yang tidak terjangkau tidak ada di sini).</summary>
        public readonly Dictionary<Chapter3BackupServer, int> serverMinutes = new Dictionary<Chapter3BackupServer, int>();

        /// <summary>Server cadangan yang diincar langsung: hanya mengisolasi server itu yang menyelamatkannya.</summary>
        public readonly HashSet<Chapter3BackupServer> targetedServers = new HashSet<Chapter3BackupServer>();

        /// <summary>Sistem yang ikut disusupi karena email phishing Chapter 1 dibiarkan (null = tidak ada).</summary>
        public Chapter3System phishedSystem;

        /// <summary>Penanda pembuka serangan, agar dua permainan berturut-turut tidak dibuka dengan cara yang sama.</summary>
        public string Opening => string.Join("+", infectedSystems.Select(s => s.name).OrderBy(n => n));
    }

    /// <summary>
    /// Membuat serangan Chapter 3 sepenuhnya acak, tanpa cerita: jam mulai, sistem yang pertama terinfeksi
    /// (satu atau dua), urutan dan jarak waktu penyebaran, serta kapan server cadangan terjangkau.
    /// Beberapa batas menjaga agar setiap serangan tetap adil:
    ///   - sistem yang tidak penting (boleh tidak dicadangkan di Chapter 2) tidak pernah terinfeksi sebelum terdeteksi,
    ///   - selalu ada sistem yang bisa dipulihkan saat serangan terdeteksi, selama pemain punya cadangannya,
    ///   - selalu ada ancaman lanjutan (sistem yang sudah disusupi), jadi mengisolasi satu sistem tidak pernah cukup,
    ///   - setelah terdeteksi, pemain selalu punya waktu untuk mengisolasi sebelum penyebaran berikutnya.
    /// </summary>
    public static class Chapter3Generator
    {
        /// <summary>Menit antara terdeteksinya serangan dan penyebaran berikutnya yang paling cepat.</summary>
        public const int ReactionMinutes = 12;
        const int ServerReactionMinutes = 15;
        /// <summary>Deteksi selambat ini atau lebih: minimal dua sistem sudah terenkripsi.</summary>
        const int LateDetection = 15;

        /// <summary>Batas waktu bereaksi jika software Chapter 1 tidak diperbarui: lebih sempit, tetapi tetap bisa dikejar.</summary>
        const int FlawReactionMinutes = 10;

        /// <param name="detectMinute">Menit serangan terdeteksi (dari monitoring Chapter 2).</param>
        /// <param name="canRestore">Apakah pemain punya cadangan untuk sistem ini.</param>
        /// <param name="lastOpening">Pembuka serangan sebelumnya; dihindari selama masih ada pilihan lain.</param>
        /// <param name="phished">Email phishing Chapter 1 dibiarkan: satu sistem lagi sudah disusupi.</param>
        /// <param name="spreadFactor">Pengali waktu penyebaran setelah terdeteksi, karena software Chapter 1 tidak diperbarui (1 = normal).</param>
        public static Chapter3Attack Generate(Chapter3Database database, int detectMinute, Func<Chapter3System, bool> canRestore,
                                              System.Random rng, string lastOpening = null,
                                              bool phished = false, float spreadFactor = 1f)
        {
            var attack = Roll(database, detectMinute, canRestore, rng);
            for (int i = 0; i < 20 && attack.Opening == lastOpening; i++)
                attack = Roll(database, detectMinute, canRestore, rng);
            if (phished) OpenPhishing(attack, detectMinute);
            if (spreadFactor < 1f) SpeedUp(attack, detectMinute, spreadFactor);
            attack.spread.Sort((a, b) => a.minute.CompareTo(b.minute));
            return attack;
        }

        /// <summary>Satu sistem lagi sudah disusupi. Jika semua sistem yang tersisa memang sudah disusupi, salah satunya aktif lebih awal.</summary>
        static void OpenPhishing(Chapter3Attack attack, int detectMinute)
        {
            var later = attack.spread.Where(x => x.minute > detectMinute).ToList();
            var step = later.FirstOrDefault(x => !x.dormant);
            if (step != null) step.dormant = true;
            else if ((step = later.LastOrDefault()) != null) step.minute = Mathf.Min(step.minute, detectMinute + ReactionMinutes);
            attack.phishedSystem = step?.system;
        }

        static void SpeedUp(Chapter3Attack attack, int detectMinute, float factor)
        {
            // Server cadangan sengaja tidak ikut dipercepat: kehilangan cadangan menghapus poin pemulihan, terlalu berat untuk satu kelalaian.
            foreach (var x in attack.spread.Where(x => x.minute > detectMinute))
                x.minute = Mathf.Min(x.minute, detectMinute + Mathf.Max(FlawReactionMinutes, Mathf.RoundToInt((x.minute - detectMinute) * factor)));
        }

        static Chapter3Attack Roll(Chapter3Database database, int detectMinute, Func<Chapter3System, bool> canRestore, System.Random rng)
        {
            var attack = new Chapter3Attack();

            // Jam mulai: kelipatan 5 menit dalam rentang jam serangan (boleh melewati tengah malam).
            int range = Mathf.Max(1, (database.attackToHour - database.attackFromHour + 24) % 24) * 60;
            attack.startMinute = (database.attackFromHour * 60 + rng.Next(range / 5) * 5) % 1440;

            var order = database.systems.Where(s => s).OrderBy(_ => rng.Next()).ToList();
            bool Important(Chapter3System s) => !s.backupSource || s.backupSource.isImportant;
            // Yang pertama terinfeksi selalu sistem penting.
            int first = order.FindIndex(s => Important(s));
            if (first > 0) { var s = order[first]; order.RemoveAt(first); order.Insert(0, s); }

            int initial = rng.NextDouble() < database.doubleStartChance && order.Count > 2 && Important(order[1]) ? 2 : 1;
            attack.infectedSystems.AddRange(order.Take(initial));

            int minute = 0;
            foreach (var s in order.Skip(initial))
            {
                minute += rng.Next(database.minSpreadGap, Mathf.Max(database.minSpreadGap, database.maxSpreadGap) + 1);
                attack.spread.Add(new SpreadStep { system = s, minute = minute });
            }

            // Jika pemain punya cadangan, pastikan minimal satu sistem yang bisa dipulihkan terinfeksi sebelum terdeteksi.
            bool Early(SpreadStep x) => x.minute <= detectMinute && Important(x.system);
            if (!attack.infectedSystems.Any(canRestore) && !attack.spread.Any(x => Early(x) && canRestore(x.system)))
            {
                var step = attack.spread.FirstOrDefault(x => Important(x.system) && canRestore(x.system));
                if (step != null) step.minute = rng.Next(1, Mathf.Max(1, detectMinute) + 1);
            }

            // Deteksi lambat: ransomware sudah sempat menyebar ke sistem kedua.
            if (detectMinute >= LateDetection && attack.infectedSystems.Count + attack.spread.Count(Early) < 2)
            {
                var step = attack.spread.FirstOrDefault(x => Important(x.system));
                if (step != null) step.minute = rng.Next(5, detectMinute + 1);
            }

            // Beri waktu bereaksi: penyebaran tidak terjadi tepat setelah serangan terdeteksi.
            int earliest = detectMinute + ReactionMinutes;
            foreach (var x in attack.spread)
            {
                if (Early(x)) continue;
                int min = earliest + (Important(x.system) ? 0 : 10);
                if (x.minute < min) x.minute = min + rng.Next(0, 11);
            }
            attack.spread.Sort((a, b) => a.minute.CompareTo(b.minute));

            // Sistem yang sudah disusupi: satu sistem acak pasti, sisanya menurut peluang. Dibuat acak agar sering ada
            // sistem yang sehat, sehingga pemain harus membaca statusnya dan tidak asal mengisolasi semuanya.
            var later = attack.spread.Where(x => !Early(x)).OrderBy(_ => rng.Next()).ToList();
            for (int i = 0; i < later.Count; i++)
                later[i].dormant = i == 0 || rng.NextDouble() < database.dormantChance;

            foreach (var server in database.backupServers)
            {
                if (!server || server.encryptMinute < 0) continue;
                int at = Mathf.RoundToInt(server.encryptMinute * (0.85f + 0.3f * (float)rng.NextDouble()));
                // Server yang diincar diserang tak lama setelah terdeteksi, jadi deteksi cepat saja tidak cukup.
                if (rng.NextDouble() < database.serverTargetChance)
                {
                    attack.targetedServers.Add(server);
                    at = Mathf.Min(at, detectMinute + rng.Next(25, 46));
                }
                attack.serverMinutes[server] = at >= detectMinute + ServerReactionMinutes ? at : detectMinute + ServerReactionMinutes + rng.Next(0, 6);
            }
            return attack;
        }
    }
}
