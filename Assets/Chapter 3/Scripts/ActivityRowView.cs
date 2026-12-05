using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chapter3
{
    /// <summary>
    /// Satu aktivitas beserta bilah progresnya pada tab Activity (prefab ui_activity_row).
    /// Menampilkan tujuan tindakan dan langkah yang sedang dikerjakan IT Staff agar pemain mempelajari prosesnya.
    /// </summary>
    public class ActivityRowView : MonoBehaviour
    {
        public TMP_Text nameText;
        public TMP_Text remainingText;
        [Tooltip("Bagian bilah yang terisi; lebarnya mengikuti progres")]
        public RectTransform fill;

        [Header("Penjelasan proses (opsional)")]
        [Tooltip("Alasan tindakan ini dilakukan")]
        public TMP_Text purposeText;
        [Tooltip("Langkah yang sedang dikerjakan, mis. \"Langkah 2/4: ...\"")]
        public TMP_Text currentStepText;
        [Tooltip("Daftar semua langkah; tampil saat tombol detail ditekan")]
        public TMP_Text stepListText;
        public Button detailButton;
        public TMP_Text detailLabel;
        [Tooltip("Tombol \"Batalkan\"; hanya tampil untuk aktivitas yang dapat dibatalkan (isolasi dan menghubungkan kembali)")]
        public Button cancelButton;
        /// <summary>Diisi Chapter3Controller: dipanggil saat pemain menekan Batalkan.</summary>
        public System.Action<Activity> cancelRequested;

        public string doneColor = "#2E8B57";
        public string currentColor = "#16183C";
        public string pendingColor = "#8A90A6";
        public string failedColor = "#C0392B";

        [Header("Aktivitas selesai")]
        [Tooltip("Latar kartu; diwarnai saat aktivitas sudah selesai")]
        public Image background;
        public Color runningColor = Color.white;
        public Color finishedColor = new Color(0.88f, 0.96f, 0.91f);
        public Color failedCardColor = new Color(0.99f, 0.88f, 0.87f);
        public Color cancelledCardColor = new Color(0.90f, 0.91f, 0.94f);
        public string cancelledColor = "#606880";
        [Tooltip("Ikon jam pasir; disembunyikan saat aktivitas selesai")]
        public GameObject runningIcon;

        Activity current;
        int shownStep = -2;
        bool shownExpanded, shownFinished;

        bool initialized;

        // Baris dibuat saat tab Activity mungkin tersembunyi (Awake belum berjalan), jadi disiapkan di sini.
        void Init()
        {
            if (initialized) return;
            initialized = true;
            if (!background) background = GetComponent<Image>();
            if (!runningIcon) runningIcon = transform.Find("activity_icon")?.gameObject;
            if (detailButton) detailButton.onClick.AddListener(ToggleDetail);
            if (cancelButton) cancelButton.onClick.AddListener(() => { if (current != null && current.CanCancel) cancelRequested?.Invoke(current); });
        }

        void ToggleDetail()
        {
            if (current == null) return;
            current.expanded = !current.expanded;
            shownStep = -2; // paksa gambar ulang
            Refresh(current);
            LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform.parent);
        }

        public void Refresh(Activity a)
        {
            Init();
            if (a != current) shownStep = -2;
            current = a;
            nameText.text = a.label;
            remainingText.text = !a.finished ? $"Sisa {Mathf.CeilToInt(Mathf.Max(0f, a.duration - a.elapsed))} detik"
                : a.cancelled ? $"<color={cancelledColor}>✗ Dibatalkan</color>"
                : a.success ? $"<color={doneColor}>✓ Selesai</color>" : $"<color={failedColor}>✗ Selesai, gagal</color>";
            fill.anchorMax = new Vector2(a.finished && !a.cancelled ? 1f : a.Progress, 1f); // batal: bilah berhenti di titik pembatalan

            int step = a.finished ? a.StepCount : a.CurrentStep;
            if (step == shownStep && a.expanded == shownExpanded && a.finished == shownFinished) return; // teks hanya berubah saat langkah berganti
            shownStep = step;
            shownExpanded = a.expanded;
            shownFinished = a.finished;

            if (background) background.color = !a.finished ? runningColor : a.cancelled ? cancelledCardColor : a.success ? finishedColor : failedCardColor;
            if (cancelButton) cancelButton.gameObject.SetActive(a.CanCancel);
            if (runningIcon) runningIcon.SetActive(!a.finished);

            bool hasGuide = a.StepCount > 0;
            if (purposeText)
            {
                purposeText.gameObject.SetActive(hasGuide);
                if (hasGuide) purposeText.text = a.guide.purpose;
            }
            if (currentStepText)
            {
                currentStepText.gameObject.SetActive(hasGuide);
                if (hasGuide) currentStepText.text = a.finished
                    ? $"<color={(a.cancelled ? cancelledColor : a.success ? doneColor : failedColor)}>Hasil:</color> {a.result}"
                    : $"<color={currentColor}>▶ Langkah {step + 1}/{a.StepCount}:</color> {a.guide.steps[step]}";
            }
            if (detailButton) detailButton.gameObject.SetActive(hasGuide);
            if (detailLabel) detailLabel.text = a.expanded ? "Sembunyikan langkah" : "Lihat semua langkah";
            if (stepListText)
            {
                stepListText.gameObject.SetActive(hasGuide && a.expanded);
                if (hasGuide && a.expanded) stepListText.text = StepList(a.guide.steps, step);
            }
        }

        string StepList(string[] steps, int step)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < steps.Length; i++)
            {
                if (i > 0) sb.Append('\n');
                if (i < step) sb.Append($"<color={doneColor}>✓ {i + 1}. {steps[i]}</color>");
                else if (i == step) sb.Append($"<color={currentColor}><b>▶ {i + 1}. {steps[i]}</b></color>");
                else sb.Append($"<color={pendingColor}>○ {i + 1}. {steps[i]}</color>");
            }
            return sb.ToString();
        }
    }
}
