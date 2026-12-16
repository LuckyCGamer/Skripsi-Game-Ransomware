using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Chapter1
{
    /// <summary>
    /// Merakit soal Chapter 1 secara acak dari bank soal (semua aset Chapter1Scenario).
    /// Setiap aset menyumbang satu "kasus": laporan insiden, petunjuk, alasan, dan penyebabnya
    /// (email berbahaya atau software bercelah). Kasus dipilih, lalu email dan software lain
    /// diambil acak dari seluruh bank sehingga isi inbox dan daftar software berbeda setiap kali main.
    /// </summary>
    public static class Chapter1Generator
    {
        /// <summary>Banyak email di inbox (min, maks).</summary>
        public static Vector2Int EmailCount = new Vector2Int(5, 6);

        /// <summary>Banyak email bertautan (min, maks). Nilai tautan dibagi rata, jadi jumlah yang mirip membuat satu kesalahan
        /// berharga hampir sama di setiap kasus.</summary>
        public static Vector2Int LinkCount = new Vector2Int(3, 4);

        public static Chapter1Scenario Generate(Chapter1Scenario[] bank, int caseIndex, System.Random rng = null)
        {
            rng ??= new System.Random();
            var source = bank[caseIndex];

            var allEmails = bank.SelectMany(b => b.emails).ToList();
            var allSoftware = bank.SelectMany(b => b.software).ToList();

            // ---- penyebab dari kasus terpilih
            EmailData culpritMail = null;
            SoftwareData culpritSoftware = null;
            if (source.correctMethod == EntryMethod.SoftwareVulnerability)
                culpritSoftware = source.software.FirstOrDefault(s => s.status == SoftwareStatus.Red);
            else
                culpritMail = FindCulpritMail(source);

            // ---- software: 1 merah, 1 kuning, 2 hijau, nama tidak kembar
            var software = new List<SoftwareData>();
            var used = new HashSet<string>();
            void AddSoftware(SoftwareData s) { software.Add(s); used.Add(Key(s)); }
            SoftwareData Pick(SoftwareStatus status) =>
                Shuffle(allSoftware.Where(s => s.status == status && !used.Contains(Key(s))), rng).FirstOrDefault();

            AddSoftware(culpritSoftware ?? Pick(SoftwareStatus.Red));
            var yellow = Pick(SoftwareStatus.Yellow);
            if (yellow != null) AddSoftware(yellow);
            for (int i = 0; i < 2; i++) { var g = Pick(SoftwareStatus.Green); if (g != null) AddSoftware(g); }
            software.RemoveAll(s => s == null);

            // ---- email
            // Email yang membahas software tertentu (mis. peringatan vendor) hanya boleh muncul jika software itu ada.
            bool Fits(EmailData m)
            {
                var owner = BoundSoftware(m, allSoftware);
                return owner == null || software.Contains(owner);
            }
            bool IsLinkThreat(EmailData m) => m.malicious && string.IsNullOrEmpty(m.attachmentName) && m.HasLink;
            bool IsFileThreat(EmailData m) => m.malicious && !string.IsNullOrEmpty(m.attachmentName);

            var mails = new List<EmailData>();
            void AddMail(EmailData m) { if (m != null && !mails.Contains(m)) mails.Add(m); }
            EmailData Any(System.Func<EmailData, bool> f) =>
                Shuffle(allEmails.Where(m => !mails.Contains(m) && Fits(m) && f(m)), rng).FirstOrDefault();

            AddMail(culpritMail);
            // Pengecoh: selalu ada email tautan berbahaya dan lampiran berbahaya, agar ketiga metode tampak mungkin.
            if (!mails.Any(IsLinkThreat)) AddMail(Any(IsLinkThreat));
            if (!mails.Any(IsFileThreat)) AddMail(Any(IsFileThreat));
            // Peringatan vendor untuk software bercelah ikut muncul sebagai petunjuk tambahan.
            if (culpritSoftware != null) AddMail(allEmails.FirstOrDefault(m => !m.malicious && BoundSoftware(m, allSoftware) == culpritSoftware));

            int total = rng.Next(EmailCount.x, EmailCount.y + 1);
            if (rng.NextDouble() < 0.4 && mails.Count < total - 2) AddMail(Any(m => m.malicious));
            while (mails.Count < total)
            {
                int links = mails.Count(x => x.HasLink);
                bool needLink = links < LinkCount.x, enough = links >= LinkCount.y;
                var m = Any(x => !x.malicious && (needLink ? x.HasLink : !enough || !x.HasLink)) ?? Any(x => !x.malicious);
                if (m == null) break;
                AddMail(m);
            }

            var result = ScriptableObject.CreateInstance<Chapter1Scenario>();
            result.name = "Generated_" + source.name;
            result.id = "acak-" + source.id;
            result.incidentReport = source.incidentReport;
            result.correctMethod = source.correctMethod;
            result.failHint = source.failHint;
            result.methodReason = source.methodReason;
            result.emails = Shuffle(mails, rng).ToArray();
            result.software = Shuffle(software, rng).ToArray();
            return result;
        }

        // Email penyebab: email berbahaya yang subjek atau lampirannya disebut di alasan kasus.
        static EmailData FindCulpritMail(Chapter1Scenario s)
        {
            string why = (s.methodReason ?? "") + " " + (s.failHint ?? "");
            bool wantFile = s.correctMethod == EntryMethod.MalwareAttachment;
            var candidates = s.emails.Where(m => m.malicious && (wantFile ? !string.IsNullOrEmpty(m.attachmentName) : m.HasLink)).ToList();
            return candidates.FirstOrDefault(m => why.Contains(m.subject) ||
                                                  (!string.IsNullOrEmpty(m.attachmentName) && why.Contains(m.attachmentName)) ||
                                                  (m.HasLink && !string.IsNullOrEmpty(m.link.FinalUrl) && why.Contains(Host(m.link.FinalUrl))))
                   ?? candidates.FirstOrDefault();
        }

        // Software yang dibahas sebuah email: email menyebut versi terbaru dari software yang perlu diperbarui.
        static SoftwareData BoundSoftware(EmailData m, List<SoftwareData> all)
        {
            string text = m.subject + " " + m.body + " " + m.link?.displayText + " " + m.link?.targetUrl;
            return all.FirstOrDefault(s => s.status != SoftwareStatus.Green && s.latestVersion != s.installedVersion &&
                                           !string.IsNullOrEmpty(s.latestVersion) && s.latestVersion.Length >= 4 &&
                                           text.Contains(s.latestVersion) && text.Contains(FirstWord(s)));
        }

        // "Microsoft Office 2016" dan "Microsoft Office" dianggap software yang sama.
        static string Key(SoftwareData s) => s == null ? "" : Regex.Replace(s.name, @"\s+\d{4}$", "").Trim().ToLowerInvariant();

        static string FirstWord(SoftwareData s)
        {
            // Kata paling khas dari nama, mis. "NetGuard" atau "Plugin" pada "CMS Nusantara - Plugin Upload".
            var words = s.name.Split(' ', '-').Where(w => w.Length >= 4).ToList();
            return words.Count > 0 ? words[words.Count > 2 ? words.Count - 2 : 0] : s.name;
        }

        static string Host(string url)
        {
            var m = Regex.Match(url ?? "", @"^[a-z]+://([^/]+)", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value : url;
        }

        static List<T> Shuffle<T>(IEnumerable<T> items, System.Random rng)
        {
            var list = items.ToList();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }
    }
}
