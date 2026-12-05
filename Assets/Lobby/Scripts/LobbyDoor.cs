using UnityEngine.SceneManagement;
using UnityEngine;

public class LobbyDoor : LobbyInteractable
{
    [SerializeField] private string sceneName = "StartScreen";

    public override void Interact(LobbyPlayer player)
    {
        player.Frozen = true;
        SceneFade.LoadScene(sceneName);
    }
}
