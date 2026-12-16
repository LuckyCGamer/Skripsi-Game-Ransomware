using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chapter3
{
    /// <summary>Kartu sistem pada tab File (prefab ui_system_card).</summary>
    public class SystemCardView : MonoBehaviour
    {
        public TMP_Text nameText;
        public TMP_Text statusText;
        public TMP_Text descriptionText;
        public TMP_Text symptomText;
        public Button backupsButton;
        public Button isolateButton;
        public Button reconnectButton;
        [Tooltip("Ikon sistem (opsional); diambil dari ikon berkas Chapter 2 yang terhubung")]
        public Image systemIcon;

        [Header("Penanda status")]
        public Image background;
        public Image statusBadge;
        public Color cardColor = new Color(1f, 1f, 1f, 0.55f);
        [Tooltip("Warna kartu selama sistem terinfeksi")]
        public Color infectedCardColor = new Color(1f, 0.72f, 0.7f, 1f);
        public Color neutralColor = new Color(0.85f, 0.85f, 0.85f);
        public Color infectedColor = new Color(0.8f, 0.1f, 0.1f);
        public Color suspiciousColor = new Color(0.8f, 0.42f, 0f);
        [Tooltip("Warna kartu selama sistem disusupi tetapi belum terenkripsi")]
        public Color suspiciousCardColor = new Color(1f, 0.88f, 0.68f, 1f);
        public Color isolatedColor = new Color(1f, 0.78f, 0.3f);
        public Color safeColor = new Color(0.5f, 0.9f, 0.5f);
        public Color darkTextColor = new Color(0.196f, 0.196f, 0.196f);

        public void Show(SystemState s)
        {
            nameText.text = s.data.displayName;
            descriptionText.text = s.data.description;
            if (systemIcon)
            {
                var icon = s.data.backupSource ? s.data.backupSource.icon : null;
                systemIcon.sprite = icon;
                systemIcon.enabled = icon != null;
            }
        }

        /// <param name="minutesLeft">Menit sampai sistem yang disusupi ikut terenkripsi.</param>
        public void Refresh(SystemState s, Chapter3Game game, bool revealInfection, int minutesLeft = 0)
        {
            // Gejala berubah saat ransomware menyebar ke sistem ini.
            descriptionText.text = (game.ShowsRto ? $"<b>RTO {Rto(s.data.rtoHours)}.</b> " : "") + s.data.description;
            symptomText.text = s.IsIdle ? $"<color=#B4560A>Sehat, tetapi tidak bisa dipakai. Rugi {Chapter3Controller.Rupiah(game.IdleLossPerMinute(s))}/menit.</color>"
                : s.isInfected ? s.data.infectedSymptom
                : !s.dormant ? s.data.normalSymptom
                : revealInfection ? $"{(s.phished ? "Disusupi lewat email berbahaya!" : "Ada proses asing!")} Terenkripsi sekitar {minutesLeft} menit lagi."
                : "Ada proses asing yang berjalan dan komputer terasa lambat.";
            bool infected = false, suspicious = false;
            if (s.outcome == Outcome.Restored) SetStatus(s.isolated ? "PULIH - TERISOLASI" : "PULIH", safeColor, darkTextColor);
            else if (s.outcome == Outcome.Failed)
            {
                infected = !s.isolated;
                SetStatus(s.isolated ? "GAGAL DIPULIHKAN" : "GAGAL - ISOLASI!", infectedColor, Color.white);
            }
            else if (s.isolated) SetStatus("TERISOLASI", isolatedColor, darkTextColor);
            else if (!revealInfection) SetStatus("TERHUBUNG", neutralColor, darkTextColor);
            else if (s.isInfected)
            {
                infected = true;
                SetStatus("TERINFEKSI", infectedColor, Color.white);
            }
            else if (s.dormant)
            {
                suspicious = true;
                SetStatus("MENCURIGAKAN", suspiciousColor, Color.white);
            }
            else SetStatus("NORMAL", safeColor, darkTextColor);

            background.color = infected ? infectedCardColor : suspicious ? suspiciousCardColor : cardColor;
            isolateButton.interactable = !s.isolated && !s.busy;
            reconnectButton.interactable = s.isolated && !s.busy;
            CancelLabel.Refresh(isolateButton, game.Running(ActivityKind.Isolate, s));
            CancelLabel.Refresh(reconnectButton, game.Running(ActivityKind.Reconnect, s));
        }

        static string Rto(int hours) => hours < 48 ? $"{hours} jam" : $"{hours / 24} hari";

        void SetStatus(string text, Color badge, Color textColor)
        {
            statusText.text = text;
            statusText.color = textColor;
            statusBadge.color = badge;
        }
    }
}
