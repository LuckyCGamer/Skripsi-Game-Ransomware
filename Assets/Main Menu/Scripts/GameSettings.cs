using UnityEngine;

// Sound and display settings, saved in PlayerPrefs and applied when the game starts.
public static class GameSettings
{
    private const string VolumeKey = "settings_volume";
    private const string FullscreenKey = "settings_fullscreen";

    public static float Volume => PlayerPrefs.GetFloat(VolumeKey, 1f);
    public static bool Fullscreen => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Apply()
    {
        AudioListener.volume = Volume;
        if (!Application.isEditor) Screen.fullScreen = Fullscreen;
    }

    public static void Save(float volume, bool fullscreen)
    {
        PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(volume));
        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
        PlayerPrefs.Save();
        Apply();
    }
}
