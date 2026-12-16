using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chapter3
{
    /// <summary>
    /// Kartu server cadangan pada tab Backup Protection (prefab ui_backup_server_card).
    /// Menandai server yang berisiko, terancam (ransomware hampir menjangkaunya) dan yang sudah terenkripsi,
    /// supaya enkripsi cadangan tidak terjadi tiba-tiba tanpa peringatan.
    /// </summary>
    public class BackupServerCardView : MonoBehaviour
    {
        public TMP_Text nameText;
        public TMP_Text statusText;
        public TMP_Text descriptionText;
        public Button isolateButton;
        [Tooltip("Ikon server (opsional)")]
        public Image serverIcon;

        [Header("Penanda status")]
        [Tooltip("Latar kartu; kosong = Image pada objek ini")]
        public Image background;
        public Color safeColor = new Color32(29, 122, 50, 255);
        public Color riskColor = new Color32(196, 120, 0, 255);
        public Color threatColor = new Color32(214, 58, 48, 255);
        public Color encryptedColor = new Color32(180, 35, 24, 255);
        public Color neutralColor = new Color32(22, 24, 60, 255);
        public Color threatCardColor = new Color(1f, 0.9f, 0.82f, 1f);
        public Color encryptedCardColor = new Color(1f, 0.72f, 0.7f, 1f);

        string description;
        Color cardColor = Color.white;
        int lastState = -1;
        Tween pulse;

        void Awake()
        {
            if (!background) background = GetComponent<Image>();
            if (background) cardColor = background.color;
        }

        void OnDestroy() => pulse?.Kill();

        public void Show(Chapter3BackupServer data)
        {
            nameText.text = data.displayName;
            description = data.description;
            descriptionText.text = description;
            if (serverIcon)
            {
                serverIcon.sprite = data.icon;
                serverIcon.enabled = data.icon != null;
            }
        }

        /// <summary>Perbarui status. Kembalikan true saat server baru saja menjadi "TERANCAM".</summary>
        public bool Refresh(ServerState s, Chapter3Game game)
        {
            int threat = game.ThreatLevel(s, out int left);
            // 0 aman/netral, 1 berisiko, 2 terancam, 3 terenkripsi
            int state = s.encrypted ? 3 : threat;
            string warning = null;

            if (s.encrypted)
            {
                SetStatus("TERENKRIPSI", encryptedColor);
                warning = Line(encryptedColor, $"Terenkripsi pukul {Chapter3Game.Clock(game.AttackAbs + s.encryptedAt)}. " +
                                               "Cadangan di server ini tidak dapat dipakai lagi.");
            }
            else if (s.IsOffline) SetStatus("OFFLINE - AMAN", safeColor);
            else if (s.isolated) SetStatus("TERISOLASI - AMAN", safeColor);
            else if (s.busy) SetStatus("SEDANG DIISOLASI...", riskColor);
            else if (threat == 2)
            {
                SetStatus("TERANCAM!", threatColor);
                warning = Line(threatColor, left <= 0
                    ? "Ransomware sedang menjangkau server ini! Isolasi sekarang."
                    : $"Ransomware akan menjangkau server ini sekitar {left} menit lagi! Isolasi sekarang.");
            }
            else if (threat == 1)
            {
                SetStatus("BERISIKO", riskColor);
                warning = Line(riskColor, s.targeted ? "Cadangan di sini sedang diincar ransomware! Isolasi server ini."
                    : "Masih terhubung ke jaringan yang terserang dan dapat ikut terenkripsi.");
            }
            else
            {
                SetStatus("TERHUBUNG", neutralColor);
                if (!s.storesBackups) warning = Line(neutralColor, "Tidak ada cadanganmu di server ini.");
            }

            descriptionText.text = warning == null ? description : description + "\n" + warning;
            if (background) background.color = state == 3 ? encryptedCardColor : state == 2 && !s.busy ? threatCardColor : cardColor;
            isolateButton.interactable = !s.IsOffline && !s.encrypted && !s.isolated && !s.busy;
            CancelLabel.Refresh(isolateButton, game.Running(ActivityKind.Isolate, s));

            SetPulse(state == 2 && !s.busy);
            bool becameThreat = state == 2 && lastState != 2 && lastState != -1;
            if (state != lastState && lastState != -1 && state >= 2) UITween.Shake(this);
            lastState = state;
            return becameThreat;
        }

        void SetStatus(string text, Color color)
        {
            statusText.text = text;
            statusText.color = color;
        }

        static string Line(Color c, string text) => $"<color=#{ColorUtility.ToHtmlStringRGB(c)}>{text}</color>";

        // Status "TERANCAM" berkedip agar menarik perhatian.
        void SetPulse(bool on)
        {
            if (on == (pulse != null)) return;
            pulse?.Kill();
            pulse = null;
            statusText.alpha = 1f;
            if (on) pulse = statusText.DOFade(0.25f, 0.45f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);
        }
    }
}
