using System;
using System.Globalization;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Chapter3
{
    /// <summary>
    /// Laporan kerugian bergambar di akhir Chapter 3. Sengaja hanya menampilkan empat hal, berurutan dari atas:
    /// berhasil/gagal, total kerugian, penyebabnya, dan nasib tiap sistem, ditutup satu saran.
    /// Jam kejadian, alasan, dan nominal persis ada di tombol "Rincian".
    /// </summary>
    public class LossReportView : MonoBehaviour
    {
        static readonly Color Orange = new Color(0.8f, 0.42f, 0.06f);
        static readonly Color Red = new Color(0.78f, 0.2f, 0.18f);
        static readonly Color Green = new Color(0.18f, 0.54f, 0.3f);
        static readonly Color Blue = new Color(0.16f, 0.43f, 0.66f);
        static readonly Color Muted = new Color(0.36f, 0.38f, 0.46f);
        static readonly Color Primary = new Color(0.62f, 0.93f, 0.88f);

        const float W = 640f, H = 376f;
        const float Pad = 20f, Inner = W - 2 * Pad;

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
        void Build(Transform canvas, Chapter3Game game, Action onDetail, Action onScore)
        {
            var r = OverlayUI.Rect("root", canvas);
            OverlayUI.Stretch(r);
            root = r.gameObject;
            OverlayUI.Dimmer(root.transform, 0.7f);
            window = OverlayUI.Window(root.transform, new Vector2(W, H)).transform;
            var skin = UISkin.Get();

            bool ok = game.Recovered;
            int minutes = Mathf.FloorToInt(game.AttackMinutes);
            long down = game.DowntimeLoss + game.IdleLoss, data = game.DataLoss, total = game.CalculateLoss();
            var failed = game.Systems.Where(x => x.outcome == Outcome.Failed).ToList();

            // 1. Berhasil atau gagal
            var banner = Box("banner", window, Pad, -18, Inner, 28, ok ? Green : Red);
            Label(banner, ok ? "PEMULIHAN BERHASIL" : "PEMULIHAN GAGAL", 0, 0, Inner, 28, 16, Color.white, true);

            // 2. Total kerugian: satu angka besar
            Label(window, "Kerugian perusahaan", Pad, -54, Inner, 16, 12, Muted);
            var totalText = Label(window, Short(total), Pad + (skin && skin.lossMoneyIcon ? 25 : 0), -70, Inner, 42, 34, ok ? Orange : Red, true);
            if (skin && skin.lossMoneyIcon)
            {
                float half = totalText.GetPreferredValues(totalText.text).x / 2f;
                Icon(window, skin.lossMoneyIcon, W / 2f - half - 25, -72, 38);
            }

            // 3. Penyebabnya, dijumlahkan: waktu, data, dan yang diambil peretas (tebusan, pencurian data)
            int ransom = game.RansomPaid;
            long third = ransom + game.LeakLoss;
            const float causeH = 58f;
            float plus = third > 0 ? 20f : 32f;
            float cw = third > 0 ? (Inner - 2 * plus) / 3f : (Inner - plus) / 2f;
            var cause1 = Cause(Pad, -120, cw, causeH, skin ? skin.lossTimeIcon : null, $"Kantor lumpuh {Duration(minutes)}", down, Orange);
            Label(window, "+", Pad + cw, -120, plus, causeH, 22, Muted, true);
            var cause2 = Cause(Pad + cw + plus, -120, cw, causeH, skin ? skin.lossDataIcon : null,
                failed.Count == 0 ? "Tidak ada data hilang" : $"Data {failed.Count} sistem hilang", data, failed.Count == 0 ? Green : Red);
            Image cause3 = null;
            if (third > 0)
            {
                Label(window, "+", Pad + 2 * cw + plus, -120, plus, causeH, 22, Muted, true);
                cause3 = Cause(Pad + 2 * (cw + plus), -120, cw, causeH, skin ? skin.lossMoneyIcon : null, game.LeakLoss == 0 ? "Tebusan dibayar" : ransom > 0 ? "Tebusan, data dicuri" : "Data dicuri", third,
                    ransom == 0 && game.Leak.correct ? Orange : Red);
            }

            // 4. Nasib tiap sistem: ikon, nama, dan satu kata
            const float gap = 8f, tileH = 88f;
            int n = Mathf.Max(1, game.Systems.Count);
            float tw = (Inner - gap * (n - 1)) / n;
            var tiles = game.Systems.Select((s, i) => Tile(s, Pad + i * (tw + gap), -190, tw, tileH)).ToArray();

            // 5. Satu saran yang sesuai hasil permainan
            var worst = failed.OrderByDescending(x => x.data.lossIfFailed).FirstOrDefault();
            string restored = Chapter3Game.Join(game.Systems.Where(x => x.isInfected && x.outcome == Outcome.Restored).Select(x => x.data.displayName));
            var tip = Label(window, ransom > 0
                    ? $"Tebusan {Short(ransom)} dibayar, tetapi data tetap terkunci. Aktifkan rencana IR dulu, lalu pulihkan dari cadangan."
                    : worst != null && ok
                    ? $"{restored} pulih. Isolasi lebih cepat agar {worst.data.displayName} juga selamat."
                    : worst != null
                    ? $"Cadangan yang aman untuk {worst.data.displayName} bisa mencegah kerugian {Short(worst.data.lossIfFailed)}."
                    : game.Leak != null && !game.Leak.correct
                    ? "Cadangan tidak membatalkan kebocoran data. Beri tahu pelanggan dan laporkan paling lambat 3 x 24 jam."
                    : game.IdleLoss > 0
                    ? $"{Chapter3Game.Join(game.IdleSystems.Select(x => x.data.displayName))} sehat tetapi diisolasi, rugi {Short(game.IdleLoss)}. Sambungkan lagi setelah terkendali."
                    : $"{restored} pulih! Makin cepat serangan diisolasi, makin kecil kerugiannya.",
                Pad, -288, Inner, 34, 12, null);

            var detail = OverlayUI.Button(window, "Rincian", () => onDetail?.Invoke(), 13);
            Bottom(detail, -86, 160);
            var score = OverlayUI.Button(window, "Lihat Skor", () => { Close(); onScore?.Invoke(); }, 13);
            Bottom(score, 86, 160);
            score.targetGraphic.color = Primary;

            // Muncul bertahap supaya dibaca satu per satu: total, penyebab, sistem, saran.
            UITween.PopIn(root, 0.28f, window);
            long shown = 0, step = Math.Max(1, total / 12);
            totalText.text = Short(0);
            DOVirtual.Float(0f, 1f, 1f, t =>
            {
                long v = (long)(total * t);
                if (v / step != shown / step) Sfx.Play(Sfx.ScoreTick, 0.5f);
                shown = v;
                totalText.text = Short(v);
            }).SetDelay(0.3f).SetEase(Ease.OutCubic).SetUpdate(true).SetLink(gameObject)
              .OnComplete(() => { totalText.text = Short(total); UITween.Punch(totalText); });
            UITween.Appear(cause1, 1.0f);
            UITween.Appear(cause2, 1.25f);
            if (cause3) UITween.Appear(cause3, 1.45f);
            for (int i = 0; i < tiles.Length; i++) UITween.Appear(tiles[i], 1.6f + i * 0.12f);
            UITween.Appear(tip, 2.2f);
        }

        // ------------------------------------------------------------------ bagian
        Image Cause(float x, float y, float w, float h, Sprite icon, string label, long amount, Color color)
        {
            var card = Box("cause", window, x, y, w, h, Color.Lerp(Color.white, color, 0.12f));
            // Kartu sempit (tiga penyebab) memakai ikon lebih kecil agar teksnya tetap muat.
            float size = w < 220f ? 28f : 36f, pad = w < 220f ? 8f : 14f;
            if (icon) Icon(card, icon, pad, -(h - size) / 2f, size);
            float tx = icon ? pad + size + (w < 220f ? 8f : 12f) : pad, width = w - tx - (w < 220f ? 4f : 10f);
            Label(card, label, tx, -8, width, 16, 12, null, false, TextAlignmentOptions.MidlineLeft);
            Label(card, Short(amount), tx, -25, width, 26, 20, color, true, TextAlignmentOptions.MidlineLeft);
            return card;
        }

        Image Tile(SystemState s, float x, float y, float w, float h)
        {
            bool lost = s.isInfected && s.outcome != Outcome.Restored, idle = !s.isInfected && s.idleMinutes >= 1f;
            var color = lost ? Red : idle ? Orange : s.isInfected ? Blue : Green;
            var tile = Box("system", window, x, y, w, h, Color.Lerp(Color.white, color, 0.12f));
            var sprite = s.data.backupSource ? s.data.backupSource.icon : null;
            if (sprite) Icon(tile, sprite, (w - 32) / 2f, -7, 32);
            Label(tile, s.data.displayName, 4, -43, w - 8, 16, 11, null);
            var chip = Box("status", tile.transform, 0, -(h - 22), w, 22, color);
            Label(chip, lost ? "HILANG" : s.isInfected ? "PULIH" : idle ? "SEMPAT TERPUTUS" : "AMAN", 0, 0, w, 22, 12, Color.white, true);
            return tile;
        }

        // ------------------------------------------------------------------ alat bantu
        /// <summary>Nominal ringkas, mis. "Rp66,2 juta"; nominal persis ada di Rincian.</summary>
        static string Short(long v) =>
            v < 1000000 ? Chapter3Controller.Rupiah(v)
                        : "Rp" + (v / 1000000d).ToString("0.#", CultureInfo.InvariantCulture).Replace('.', ',') + " juta";

        static Image Box(string name, Transform parent, float x, float y, float w, float h, Color color)
        {
            var img = OverlayUI.Rect(name, parent).gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            Corner(img.rectTransform, x, y, w, h);
            return img;
        }

        static void Icon(Component parent, Sprite sprite, float x, float y, float size)
        {
            var img = Box("icon", parent.transform, x, y, size, size, Color.white);
            img.sprite = sprite;
            img.preserveAspect = true;
        }

        // Huruf mengecil sendiri bila teksnya panjang, jadi tidak pernah keluar kotak.
        static TMP_Text Label(Component parent, string text, float x, float y, float w, float h, float size, Color? color,
                              bool bold = false, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = OverlayUI.Text(parent.transform, text, size, color, align);
            if (bold) t.fontStyle = FontStyles.Bold;
            Corner(t.rectTransform, x, y, w, h);
            t.enableAutoSizing = true;
            t.fontSizeMin = Mathf.Min(8f, size);
            t.fontSizeMax = size;
            return t;
        }

        // Ditambatkan ke kiri atas induk.
        static void Corner(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        static void Bottom(Button b, float x, float w)
        {
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(x, 16);
            rt.sizeDelta = new Vector2(w, 30);
        }

        static string Duration(int m) => m < 60 ? $"{m} menit" : m % 60 == 0 ? $"{m / 60} jam" : $"{m / 60} jam {m % 60} menit";
    }
}
