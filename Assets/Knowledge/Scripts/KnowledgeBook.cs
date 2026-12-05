using UnityEngine;

/// <summary>Satu buku edukasi tentang ransomware (dibaca di rak buku lobby atau lewat tombol panduan).</summary>
[CreateAssetMenu(fileName = "Book", menuName = "Knowledge/Book")]
public class KnowledgeBook : ScriptableObject
{
    public string title;
    public string subtitle;
    [Tooltip("Warna sampul di rak buku")]
    public Color coverColor = new Color(0.2f, 0.35f, 0.6f);
    [Tooltip("Satu elemen = satu halaman. Rich text TMP boleh dipakai, misalnya <b>tebal</b>.")]
    [TextArea(6, 16)] public string[] pages;
}
