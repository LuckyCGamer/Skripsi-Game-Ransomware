using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu (Gambar 3.6 / 3.11): Mulai, Pengaturan, Keluar.
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string startSceneName = "Lobby";

    [Header("Screens")]
    [SerializeField] private CanvasGroup menuGroup;
    [SerializeField] private GameObject settingsRoot;
    [SerializeField] private Selectable firstMenuItem;
    [SerializeField] private Selectable firstSettingsItem;

    [Header("Settings controls")]
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text volumeValue;
    [SerializeField] private Toggle fullscreenToggle;

    private bool SettingsOpen => settingsRoot && settingsRoot.activeSelf;

    private void Start()
    {
        if (settingsRoot) settingsRoot.SetActive(false);
        Select(firstMenuItem);
    }

    private void Update()
    {
        // Never leave the screen with nothing selected, or keyboard players get stuck.
        var es = EventSystem.current;
        if (es && (!es.currentSelectedGameObject || !es.currentSelectedGameObject.activeInHierarchy))
            Select(SettingsOpen ? firstSettingsItem : firstMenuItem);

        var kb = Keyboard.current;
        if (SettingsOpen && kb != null && kb.escapeKey.wasPressedThisFrame) CancelSettings();
    }

    public void StartGame()
    {
        GameSession.Reset();
        SceneFade.LoadScene(startSceneName);
    }

    public void OpenSettings()
    {
        volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
        fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
        ShowVolume(GameSettings.Volume);
        SetMenuInteractable(false);
        settingsRoot.SetActive(true);
        Select(firstSettingsItem);
    }

    public void OnVolumeChanged(float value)
    {
        ShowVolume(value);
        AudioListener.volume = value; // preview; reverted on cancel
    }

    public void SaveSettings()
    {
        GameSettings.Save(volumeSlider.value, fullscreenToggle.isOn);
        CloseSettings();
    }

    public void CancelSettings()
    {
        GameSettings.Apply();
        CloseSettings();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void CloseSettings()
    {
        settingsRoot.SetActive(false);
        SetMenuInteractable(true);
        Select(firstMenuItem);
    }

    private void ShowVolume(float v)
    {
        if (volumeValue) volumeValue.text = Mathf.RoundToInt(v * 100f) + "%";
    }

    private void SetMenuInteractable(bool on)
    {
        if (!menuGroup) return;
        menuGroup.interactable = on;
        menuGroup.blocksRaycasts = on;
    }

    private static void Select(Selectable s)
    {
        if (s && EventSystem.current) EventSystem.current.SetSelectedGameObject(s.gameObject);
    }
}
