using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Efek suara antarmuka. Klip dimuat dari Resources/Audio/SFX (nama_01.wav ... nama_04.wav, satu suara
/// dengan beberapa variasi). Setiap pemutaran memilih variasi acak tanpa mengulang yang terakhir,
/// supaya suara yang sering terdengar tidak monoton. Volume mengikuti AudioListener.volume (pengaturan game).
///
/// Pemakaian: <c>Sfx.Play(Sfx.Click);</c>
/// </summary>
public class Sfx : MonoBehaviour
{
    // Nama suara (sesuai nama berkas tanpa _01).
    public const string Hover = "hover", Click = "click", Tab = "tab";
    public const string PopupOpen = "popup_open", PopupClose = "popup_close";
    public const string Correct = "correct", Wrong = "wrong", Alarm = "alarm";
    public const string ActivityStart = "activity_start", ActivityDone = "activity_done", ActivityCancel = "activity_cancel";
    public const string Star = "star", ScoreTick = "score_tick", Coin = "coin", Whoosh = "whoosh";
    public const string DialogBlip = "dialog_blip", ChapterClear = "chapter_clear", ChapterFail = "chapter_fail";

    const string Folder = "Audio/SFX";
    const int Voices = 10;

    // Jarak minimum antar pemutaran suara yang sama, agar tidak menumpuk (mis. hover cepat, tick skor).
    static readonly Dictionary<string, float> MinGap = new Dictionary<string, float>
    {
        { Hover, 0.06f }, { ScoreTick, 0.05f }, { DialogBlip, 0.05f }, { Click, 0.03f }, { Tab, 0.05f },
        { PopupOpen, 0.1f }, { Alarm, 0.6f }, { Wrong, 0.15f },
    };

    static Sfx instance;
    readonly Dictionary<string, AudioClip[]> clips = new Dictionary<string, AudioClip[]>();
    readonly Dictionary<string, int> lastVariant = new Dictionary<string, int>();
    readonly Dictionary<string, float> lastTime = new Dictionary<string, float>();
    AudioSource[] sources;
    int nextSource;

    /// <summary>Mainkan suara. pitch &gt; 1 lebih tinggi (mis. bintang kedua dan ketiga).</summary>
    public static void Play(string id, float volume = 1f, float pitch = 1f)
    {
        if (!Application.isPlaying) return;
        if (!instance) Boot();
        instance.PlayInternal(id, volume, pitch);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance) return;
        var go = new GameObject("sfx");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Sfx>();
    }

    void Awake()
    {
        sources = new AudioSource[Voices];
        for (int i = 0; i < Voices; i++)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f; // suara antarmuka: 2D
            sources[i] = s;
        }

        // Kelompokkan berkas nama_01, nama_02, ... menjadi satu suara.
        var groups = new Dictionary<string, List<AudioClip>>();
        foreach (var clip in Resources.LoadAll<AudioClip>(Folder))
        {
            int cut = clip.name.LastIndexOf('_');
            string id = cut > 0 && int.TryParse(clip.name.Substring(cut + 1), out _) ? clip.name.Substring(0, cut) : clip.name;
            if (!groups.TryGetValue(id, out var list)) groups[id] = list = new List<AudioClip>();
            list.Add(clip);
        }
        foreach (var g in groups)
        {
            g.Value.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            clips[g.Key] = g.Value.ToArray();
        }

        SceneManager.sceneLoaded += (_, __) => EnsureListener();
        EnsureListener();
    }

    // Tanpa AudioListener tidak ada suara yang terdengar; beberapa scene (mis. Lobby) belum punya.
    static void EnsureListener()
    {
        if (FindAnyObjectByType<AudioListener>()) return;
        var cam = Camera.main;
        (cam ? cam.gameObject : instance.gameObject).AddComponent<AudioListener>();
    }

    void PlayInternal(string id, float volume, float pitch)
    {
        if (!clips.TryGetValue(id, out var set) || set.Length == 0)
        {
            Debug.LogWarning($"Sfx: suara \"{id}\" tidak ditemukan di Resources/{Folder}");
            return;
        }
        float now = Time.unscaledTime;
        if (MinGap.TryGetValue(id, out float gap) && lastTime.TryGetValue(id, out float t) && now - t < gap) return;
        lastTime[id] = now;

        // Variasi acak tanpa mengulang variasi sebelumnya.
        int last = lastVariant.TryGetValue(id, out int l) ? l : -1;
        int v = Random.Range(0, set.Length);
        if (set.Length > 1 && v == last) v = (v + 1 + Random.Range(0, set.Length - 1)) % set.Length;
        lastVariant[id] = v;

        var src = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Length;
        src.pitch = pitch;
        src.clip = set[v];
        src.volume = Mathf.Clamp01(volume);
        src.Play();
    }
}
