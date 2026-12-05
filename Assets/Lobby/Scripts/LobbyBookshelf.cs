using System.Collections;
using UnityEngine;

// The bookshelf in the lobby. Pressing E opens the book reader with every ransomware book.
public class LobbyBookshelf : LobbyInteractable
{
    [SerializeField] private KnowledgeLibrary library;
    [SerializeField] private BookReader reader;

    private bool open;

    public override bool CanInteract => !open && library && reader;

    public override void Interact(LobbyPlayer player)
    {
        if (!CanInteract) return;
        open = true;
        player.Frozen = true;
        reader.OpenLibrary(library, () => StartCoroutine(Unfreeze(player)));
    }

    // Wait a frame so the key that closed the reader doesn't reopen the shelf.
    private IEnumerator Unfreeze(LobbyPlayer player)
    {
        yield return null;
        open = false;
        player.Frozen = false;
    }
}
