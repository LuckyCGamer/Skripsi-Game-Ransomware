using UnityEngine;

// Sound and display settings, saved in PlayerPrefs and applied when the game starts.
public static class GameSettings
{
    private const string VolumeKey = "settings_volume";
    private const string FullscreenKey = "settings_fullscreen";

    /// <summary>Keras suara saat pengaturan 100% (1 = sekeras berkas aslinya). 0,25 = 12 dB lebih pelan.</summary>
    private const float MaxLoudness = 0.25f;

    public static float Volume => PlayerPrefs.GetFloat(VolumeKey, 1f);
    public static bool Fullscreen => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Apply()
    {
        Preview(Volume);
        if (!Application.isEditor) Screen.fullScreen = Fullscreen;
    }

    /// <summary>Terapkan volume pengaturan (0-1) tanpa menyimpannya.</summary>
    public static void Preview(float volume) => AudioListener.volume = Mathf.Clamp01(volume) * MaxLoudness;

    public static void Save(float volume, bool fullscreen)
    {
        PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(volume));
        PlayerPrefs.SetInt(FullscreenKey, fullscreen ? 1 : 0);
        PlayerPrefs.Save();
        Apply();
    }
}
