using UnityEngine;
using UnityEngine.InputSystem;

// Keyboard/mouse helpers shared by the lobby scripts.
public static class LobbyInput
{
    public static Vector2 Move()
    {
        var kb = Keyboard.current;
        if (kb == null || Blocked) return Vector2.zero;
        float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
        float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        var v = new Vector2(x, y);
        return v.sqrMagnitude > 1f ? v.normalized : v;
    }

    // Menu jeda, kartu pembuka, atau pemandu tutorial sedang bicara: abaikan masukan lobby.
    static bool Blocked => PauseMenu.IsOpen || ChapterIntro.Showing || TutorialGuide.BlocksInput;

    public static bool InteractPressed()
    {
        var kb = Keyboard.current;
        return kb != null && !Blocked && (kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame
                              || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
    }

    public static bool AdvancePressed()
    {
        var mouse = Mouse.current;
        return InteractPressed() || (!Blocked && mouse != null && mouse.leftButton.wasPressedThisFrame);
    }
}
