using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Chapter3
{
    /// <summary>
    /// Mengubah tombol aksi menjadi "Batal (detik)" selama aktivitasnya berjalan, lalu mengembalikan tulisan semula.
    /// Dengan begitu tombol yang tidak sengaja tertekan bisa langsung dibatalkan di tempat yang sama.
    /// </summary>
    public class CancelLabel : MonoBehaviour
    {
        TMP_Text label;
        string original;

        /// <param name="running">Aktivitas milik tombol ini; null = tidak berjalan.</param>
        public static void Refresh(Button button, Activity running)
        {
            if (!button) return;
            if (!button.TryGetComponent(out CancelLabel c))
            {
                if (running == null) return;
                c = button.gameObject.AddComponent<CancelLabel>();
                c.label = button.GetComponentInChildren<TMP_Text>(true);
                c.original = c.label ? c.label.text : "";
            }
            bool cancel = running != null && running.CanCancel;
            if (cancel) button.interactable = running.CancelReady;
            if (!c.label) return;
            string text = cancel ? $"Batal ({Mathf.CeilToInt(Mathf.Max(0f, running.duration - running.elapsed))})" : c.original;
            if (c.label.text != text) c.label.text = text;
        }
    }
}
