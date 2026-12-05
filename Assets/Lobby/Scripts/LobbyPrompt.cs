using TMPro;
using UnityEngine;

// The "[E] ..." bubble that floats above whatever the player can use.
public class LobbyPrompt : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private TMP_Text label;
    [SerializeField] private string keyLabel = "[E]";

    private Camera cam;
    private string shown;

    private void Awake()
    {
        cam = Camera.main;
        Hide();
    }

    public void Show(string text, Vector3 worldPos)
    {
        if (shown != text)
        {
            shown = text;
            label.text = $"<color=#7fe0d4>{keyLabel}</color> {text}";
        }
        if (!root.activeSelf) root.SetActive(true);
        if (!cam) cam = Camera.main;
        root.transform.position = cam.WorldToScreenPoint(worldPos);
    }

    public void Hide()
    {
        if (root.activeSelf) root.SetActive(false);
    }
}
