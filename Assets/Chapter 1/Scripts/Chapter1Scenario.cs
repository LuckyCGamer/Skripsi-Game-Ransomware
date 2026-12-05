using UnityEngine;

namespace Chapter1
{
    /// <summary>Satu variasi persoalan Chapter 1: email (beserta lampiran dan tautannya) dan perangkat lunak yang diselidiki.</summary>
    [CreateAssetMenu(fileName = "Chapter1Scenario", menuName = "Chapter 1/Scenario")]
    public class Chapter1Scenario : ScriptableObject
    {
        public string id;
        [Tooltip("Penyajian masalah di awal chapter (tahap PBL 1)")]
        [TextArea(4, 10)] public string incidentReport;
        public EntryMethod correctMethod;
        [Tooltip("Petunjuk saat metode masuk belum ditemukan")]
        [TextArea(3, 6)] public string failHint;
        [Tooltip("Penjelasan mengapa metode masuk tersebut benar, ditampilkan di ringkasan skor")]
        [TextArea(3, 6)] public string methodReason;
        [Tooltip("Setiap email bisa membawa lampiran, tautan, atau keduanya")]
        public EmailData[] emails;
        public SoftwareData[] software;
    }
}
