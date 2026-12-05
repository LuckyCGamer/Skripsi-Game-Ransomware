using UnityEngine;

/// <summary>Daftar buku yang tampil di rak buku, sesuai urutan.</summary>
[CreateAssetMenu(fileName = "KnowledgeLibrary", menuName = "Knowledge/Library")]
public class KnowledgeLibrary : ScriptableObject
{
    public KnowledgeBook[] books;
}
