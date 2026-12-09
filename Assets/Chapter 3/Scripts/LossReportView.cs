using System;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Chapter3
{
    /// <summary>
    /// Laporan kerugian bergambar di akhir Chapter 3, supaya pemain langsung paham tanpa banyak membaca:
    /// total kerugian yang menghitung naik, batang perbandingan penyebabnya, garis waktu serangan,
    /// dan kartu nasib tiap sistem. Penjelasan lengkap tetap tersedia lewat tombol "Rincian".
    /// </summary>
    public class LossReportView : MonoBehaviour
    {
        static readonly Color Downtime = new Color(0.93f, 0.55f, 0.15f);
        static readonly Color DataRed = new Color(0.78f, 0.2f, 0.18f);
        static readonly Color Good = new Color(0.18f, 0.58f, 0.3f);
        static readonly Color Track = new Color(0.82f, 0.83f, 0.87f);
        static readonly Color Muted = new Color(0.36f, 0.38f, 0.46f);
        const float W = 780f, H = 384f;

        GameObject root;
        Transform window;

        /// <param name="onDetail">Tombol "Rincian": tampilkan teks lengkap. Panggil <see cref="SetVisible"/> untuk kembali.</param>
        public static LossReportView Show(Chapter3Game game, Action onDetail, Action onScore)
        {
            var canvas = OverlayUI.CreateCanvas("loss_report", 28000);
            // Bagian dari scene chapter: ikut hilang saat scene berganti.
            SceneManager.MoveGameObjectToScene(canvas.gameObject, SceneManager.GetActiveScene());
            var view = canvas.gameObject.AddComponent<LossReportView>();
            view.Build(canvas.transform, game, onDetail, onScore);
            return view;
        }

        public void SetVisible(bool on) => root.SetActive(on);

        void Close() => Destroy(gameObject);

        // ------------------------------------------------------------------ susunan
        // Kanvas overlay 800x450: kiri = total, penyebab dan garis waktu; kanan = nasib tiap sistem.
        const float L = 22f, LW = 360f;          // kolom kiri
        const float RX = 404f, RW = 354f;        // kolom kanan

        void Build(Transform canvas, Chapter3Game game, Action onDetail, Action onScore)
        {
            var r = OverlayUI.Rect("root", canvas);
            OverlayUI.Stretch(r);
            root = r.gameObject;
            OverlayUI.Dimmer(root.transform, 0.6f);
            var win = OverlayUI.Window(root.transform, new Vector2(W, H));
            window = win.transform;

            bool ok = game.Recovered;
            int minutes = Mathf.FloorToInt(game.AttackMinutes);
            long down = game.DowntimeLoss, data = game.DataLoss, total = game.CalculateLoss();
            string R(long v) => Chapter3Controller.Rupiah(v);

            // Judul dan status
            var title = Text("Laporan Kerugian Perusahaan", 0, -10, W, 22, 17, null, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            var badge = OverlayUI.Rect("badge", window).gameObject.AddComponent<Image>();
            badge.color = ok ? Good : DataRed;
            badge.raycastTarget = false;
            Corner(badge.rectTransform, W / 2f - 90, -34, 180, 15);
            var bt = OverlayUI.Text(badge.transform, ok ? "PEMULIHAN BERHASIL" : "PEMULIHAN GAGAL", 9, Color.white);
            OverlayUI.Stretch(bt.rectTransform);
            bt.fontStyle = FontStyles.Bold;

            // ---- kolom kiri: total
            Text("Total kerugian", L, -58, LW, 12, 10, Muted, TextAlignmentOptions.Center);
            var totalText = Text(R(0), L, -70, LW, 28, 24, DataRed, TextAlignmentOptions.Center);
            totalText.fontStyle = FontStyles.Bold;
            Text("= kerugian kantor lumpuh + kerugian data hilang", L, -98, LW, 12, 9.5f, Muted, TextAlignmentOptions.Center);

            // ---- penyebab kerugian: batang sebanding nominal, dengan penjelasannya
            long max = Math.Max(1, Math.Max(down, data));
            var bar1 = CauseRow(-120, "1. Kantor lumpuh", down, (float)down / max, Downtime,
                $"Dari {Chapter3Game.Clock(game.AttackAbs)} sampai {Chapter3Game.Clock(game.AttackAbs + minutes)} ({Duration(minutes)}) " +
                $"perusahaan tidak bisa bekerja. Setiap jam rugi {R(game.LossPerHour)}.");
            var failed = game.Systems.Where(x => x.outcome == Outcome.Failed).ToList();
            var bar2 = CauseRow(-168, "2. Data hilang", data, (float)data / max, DataRed,
                failed.Count == 0
                    ? "Semua sistem yang terinfeksi berhasil dipulihkan, jadi tidak ada data yang hilang permanen."
                    : $"{failed.Count} sistem gagal dipulihkan sehingga datanya hilang permanen (lihat kartu merah di kanan).");

            // ---- garis waktu
            Text("Garis waktu serangan", L, -220, LW, 12, 10, Muted, TextAlignmentOptions.Center);
            Timeline(game, minutes, -254);

            // ---- kolom kanan: nasib tiap sistem (2 kolom)
            Text("Nasib setiap sistem", RX, -58, RW, 12, 10, Muted, TextAlignmentOptions.Center);
            var systems = game.Systems.ToList();
            const float gap = 8f, ch = 74f;
            float cw = (RW - gap) / 2f;
            var cards = new RectTransform[systems.Count];
            for (int i = 0; i < systems.Count; i++)
                cards[i] = SystemCard(systems[i], game, RX + (i % 2) * (cw + gap), -74 - (i / 2) * (ch + gap), cw, ch);
            int rows = (systems.Count + 1) / 2;
            Note(RX, -74 - rows * (ch + gap) + 2, RW, 56,
                "<b><color=#2E944D>PULIH</color></b> = kembali dari cadangan, tetapi data setelah cadangan dibuat tetap hilang.\n" +
                "<b><color=#C73330>DATA HILANG</color></b> = gagal dipulihkan, perusahaan menanggung kerugian penuh.");

            // ---- bawah
            var tip = Text("Tips: isolasi lebih cepat, cadangkan lebih sering, dan verifikasi cadangan agar kerugian lebih kecil.",
                           L, -H + 62, W - 2 * L, 14, 10, null, TextAlignmentOptions.Center);
            tip.fontStyle = FontStyles.Italic;
            var detail = OverlayUI.Button(window, "Rincian", () => onDetail?.Invoke(), 12);
            Bottom(detail, -72, 130);
            var score = OverlayUI.Button(window, "Lihat Skor", () => { Close(); onScore?.Invoke(); }, 12);
            Bottom(score, 72, 130);

            // Animasi: jendela muncul, angka menghitung naik, batang tumbuh, kartu muncul bergiliran.
            UITween.PopIn(root, 0.28f, window);
            long shown = -1;
            long step = Math.Max(1, total / 12);
            DOVirtual.Float(0f, 1f, 1.2f, t =>
            {
                long v = (long)(total * t);
                if (v / step != shown / step) Sfx.Play(Sfx.ScoreTick, 0.5f);
                shown = v;
                totalText.text = R(v);
            }).SetDelay(0.3f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject)
              .OnComplete(() => { totalText.text = R(total); UITween.Punch(totalText); });
            Grow(bar1, 0.4f);
            Grow(bar2, 0.6f);
            for (int i = 0; i < cards.Length; i++) UITween.Appear(cards[i], 0.9f + i * 0.15f);
        }

        // ------------------------------------------------------------------ bagian
        RectTransform CauseRow(float y, string title, long amount, float fill, Color color, string why)
        {
            var t = Text(title, L, y, 112, 14, 10, null, TextAlignmentOptions.MidlineLeft);
            t.fontStyle = FontStyles.Bold;
            var track = OverlayUI.Rect("track", window).gameObject.AddComponent<Image>();
            track.color = Track;
            track.raycastTarget = false;
            Corner(track.rectTransform, L + 114, y - 3, 140, 9);
            var bar = Segment(track.transform, 0f, Mathf.Clamp01(fill), color);
            var a = Text(Chapter3Controller.Rupiah(amount), L + 258, y, LW - 258, 14, 10, color, TextAlignmentOptions.MidlineRight);
            a.fontStyle = FontStyles.Bold;
            Note(L, y - 17, LW, 28, why);
            return bar;
        }

        void Timeline(Chapter3Game game, int minutes, float y)
        {
            float xs = L + 5, xe = L + LW - 5;
            var line = OverlayUI.Rect("line", window).gameObject.AddComponent<Image>();
            line.color = Track;
            line.raycastTarget = false;
            Corner(line.rectTransform, xs, y - 3, xe - xs, 4);
            Grow(Segment(line.transform, 0f, 1f, Downtime), 0.6f); // seluruh rentang: kantor tidak bisa bekerja

            float detect = minutes > 0 ? Mathf.Clamp01((float)game.DetectMinute / minutes) : 0f;
            float xd = Mathf.Clamp(Mathf.Lerp(xs, xe, detect), xs + 95f, xe - 95f); // jaga jarak label
            Dot(xs, y, game.AttackAbs, "Serangan dimulai", DataRed, TextAlignmentOptions.Left);
            Dot(xd, y, game.AttackAbs + game.DetectMinute, "Terdeteksi", Downtime, TextAlignmentOptions.Center);
            Dot(xe, y, game.AttackAbs + minutes, game.Recovered ? "Semua pulih" : "Selesai", game.Recovered ? Good : Muted,
                TextAlignmentOptions.Right);
            Note(L, y - 28, LW, 26, "Garis oranye = waktu kantor lumpuh. Makin cepat ditangani, makin pendek garisnya.");
        }

        // Titik di garis waktu; label rata kiri/kanan di ujung agar tidak keluar jendela.
        void Dot(float x, float y, int abs, string what, Color color, TextAlignmentOptions align)
        {
            var d = OverlayUI.Rect("dot", window).gameObject.AddComponent<Image>();
            Corner(d.rectTransform, x - 5, y, 10, 10);
            d.color = color;
            d.raycastTarget = false;
            const float w = 100f;
            float left = align == TextAlignmentOptions.Left ? x - 5 : align == TextAlignmentOptions.Right ? x + 5 - w : x - w / 2f;
            var time = Text(Chapter3Game.Clock(abs), left, y + 13, w, 12, 10, null, align);
            time.fontStyle = FontStyles.Bold;
            Text(what, left, y - 11, w, 12, 9, Muted, align);
        }

        RectTransform SystemCard(SystemState s, Chapter3Game game, float x, float y, float width, float height)
        {
            string status, note;
            Color tint;
            if (!s.isInfected) { status = "AMAN"; note = "Tidak terinfeksi, data utuh."; tint = Good; }
            else if (s.outcome == Outcome.Restored)
            {
                status = "PULIH";
                tint = Good;
                note = s.restoredFrom != null
                    ? $"Data {Duration(game.AttackAbs - s.restoredFrom.minute)} terakhir hilang (cadangan {Chapter3Game.Clock(s.restoredFrom.minute)})."
                    : "Dipulihkan dari cadangan.";
            }
            else
            {
                status = "DATA HILANG  -" + Chapter3Controller.Rupiah(s.data.lossIfFailed);
                tint = DataRed;
                string why = string.IsNullOrEmpty(s.failureReason) ? "belum dipulihkan" : s.failureReason;
                note = char.ToUpper(why[0]) + why.Substring(1) + ".";
            }

            var card = OverlayUI.Rect("card", window).gameObject.AddComponent<Image>();
            card.color = Color.Lerp(Color.white, tint, 0.14f);
            card.raycastTarget = false;
            var cardRt = card.rectTransform;
            Corner(cardRt, x, y, width, height);
            var edge = OverlayUI.Rect("edge", card.transform).gameObject.AddComponent<Image>();
            edge.color = tint;
            edge.raycastTarget = false;
            var er = edge.rectTransform;
            er.anchorMin = new Vector2(0, 0); er.anchorMax = new Vector2(0, 1);
            er.pivot = new Vector2(0, 0.5f); er.sizeDelta = new Vector2(3, 0); er.anchoredPosition = Vector2.zero;

            var iconSprite = s.data.backupSource ? s.data.backupSource.icon : null;
            float textX = 8f;
            if (iconSprite)
            {
                var icon = OverlayUI.Rect("icon", card.transform).gameObject.AddComponent<Image>();
                icon.sprite = iconSprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Corner(icon.rectTransform, 8, -4, 22, 22);
                textX = 34f;
            }
            var name = OverlayUI.Text(card.transform, s.data.displayName, 10, null, TextAlignmentOptions.MidlineLeft);
            name.fontStyle = FontStyles.Bold;
            Fit(name, 7, 10);
            Corner(name.rectTransform, textX, -3, width - textX - 4, 24);
            var st = OverlayUI.Text(card.transform, status, 9, tint, TextAlignmentOptions.TopLeft);
            st.fontStyle = FontStyles.Bold;
            Fit(st, 7, 9);
            Corner(st.rectTransform, 8, -30, width - 12, 12);
            var nt = OverlayUI.Text(card.transform, note, 9.5f, Muted, TextAlignmentOptions.TopLeft);
            Fit(nt, 7, 9.5f);
            Corner(nt.rectTransform, 8, -44, width - 12, height - 48);
            return cardRt;
        }

        // Penjelasan; huruf mengecil sendiri bila teksnya panjang, jadi tidak pernah keluar kotak.
        TMP_Text Note(float x, float y, float w, float h, string text)
        {
            var t = Text(text, x, y, w, h, 9.5f, Muted, TextAlignmentOptions.TopLeft);
            Fit(t, 7, 9.5f);
            return t;
        }

        TMP_Text Text(string text, float x, float y, float w, float h, float size, Color? color, TextAlignmentOptions align)
        {
            var t = OverlayUI.Text(window, text, size, color, align);
            Corner(t.rectTransform, x, y, w, h);
            return t;
        }

        static void Fit(TMP_Text t, float min, float max)
        {
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.enableAutoSizing = true;
            t.fontSizeMin = min;
            t.fontSizeMax = max;
        }

        // ------------------------------------------------------------------ alat bantu


        // Potongan batang dari a ke b (0..1 dari lebar induk), tumbuh dari kiri.
        static RectTransform Segment(Transform parent, float a, float b, Color color)
        {
            var img = OverlayUI.Rect("segment", parent).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(a, 0); rt.anchorMax = new Vector2(b, 1);
            rt.pivot = new Vector2(0, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        void Grow(RectTransform rt, float delay)
        {
            rt.localScale = new Vector3(0f, 1f, 1f);
            rt.DOScaleX(1f, 0.5f).SetDelay(delay).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject);
        }

        // Ditambatkan ke tengah atas jendela; x dan y relatif terhadap titik itu (pivot tengah atas).
        static void Top(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        // Ditambatkan ke kiri atas induk.
        static void Corner(RectTransform rt, float x, float y, float w, float h, bool _ = false)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void Bottom(Button b, float x, float w)
        {
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(x, 12);
            rt.sizeDelta = new Vector2(w, 24);
        }

        static string Duration(int m) => m < 60 ? $"{m} menit" : m % 60 == 0 ? $"{m / 60} jam" : $"{m / 60} jam {m % 60} menit";
    }
}
