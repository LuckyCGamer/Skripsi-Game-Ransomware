using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Musik latar setiap area (Resources/Audio/Music): satu lagu untuk setiap scene: judul, lobby,
/// Chapter 1 (investigasi), Chapter 2 (backup), Chapter 3 (serangan) dan hasil akhir. Berganti dengan crossfade saat scene berganti dan
/// mengecil saat permainan dijeda. Volume mengikuti AudioListener.volume (pengaturan game).
/// </summary>
public class Music : MonoBehaviour
{
    const string Folder = "Audio/Music";
    const float Fade = 1.5f;
    [Range(0f, 1f)] public float volume = 0.35f;

    static readonly Dictionary<string, string> Tracks = new Dictionary<string, string>
    {
        // Loop chiptune orisinal (dibuat dengan music-skill; proyek di D:\MusicSkill\projects).
        // Setiap scene memiliki lagunya sendiri.
        { "StartScreen", "music_title" }, { "Lobby", "music_lobby" },
        { "UI_chapter1_scenario", "music_office" }, { "UI_chapter2_scenario", "music_chapter2" },
        { "UI_chapter3_scenario", "music_tense" }, { "UI_final_result", "music_result" },
    };

    static Music instance;
    AudioSource[] sources;
    int current;
    string playing;
    float duck = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance) return;
        var go = new GameObject("music");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Music>();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        instance.PlayFor(SceneManager.GetActiveScene().name);
    }

    static void OnSceneLoaded(Scene s, LoadSceneMode _) { if (instance) instance.PlayFor(s.name); }

    void Awake()
    {
        sources = new AudioSource[2];
        for (int i = 0; i < 2; i++)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.volume = 0f;
            s.ignoreListenerPause = true;
            sources[i] = s;
        }
    }

    void PlayFor(string scene)
    {
        Tracks.TryGetValue(scene, out var track);
        if (track == playing) return;
        playing = track;
        current = 1 - current;
        var src = sources[current];
        src.Stop();
        src.clip = track != null ? Resources.Load<AudioClip>(Folder + "/" + track) : null;
        if (src.clip)
        {
            src.volume = 0f;
            src.time = Random.Range(0f, src.clip.length); // tiap kunjungan mulai dari titik berbeda
            src.Play();
        }
    }

    void Update()
    {
        duck = Mathf.MoveTowards(duck, PauseMenu.IsOpen ? 0.4f : 1f, Time.unscaledDeltaTime * 2f);
        float step = Time.unscaledDeltaTime / Fade;
        for (int i = 0; i < 2; i++)
        {
            var s = sources[i];
            float target = i == current && s.clip ? volume * duck : 0f;
            s.volume = Mathf.MoveTowards(s.volume, target, step * volume);
            if (i != current && s.isPlaying && s.volume <= 0f) s.Stop();
        }
    }
}
