using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Perpindahan scene dengan layar memudar ke hitam lalu kembali terang, supaya pemain tidak merasa "berpindah tempat" tiba-tiba.
/// Opsional: kamera mendekat ke sebuah titik (mis. komputer di Lobby) sambil memudar.
/// Objeknya dibuat otomatis dan bertahan antar-scene; tidak perlu dipasang di scene mana pun.
/// </summary>
public class SceneFade : MonoBehaviour
{
    static SceneFade instance;
    Image curtain;
    bool busy;

    public static bool Busy => instance && instance.busy;

    static SceneFade Get()
    {
        if (instance) return instance;
        var go = new GameObject("SceneFade", typeof(RectTransform));
        DontDestroyOnLoad(go);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        go.AddComponent<GraphicRaycaster>(); // tirai menahan klik selama memudar

        var img = new GameObject("curtain", typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(go.transform, false);
        var r = img.rectTransform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        img.color = new Color(0.03f, 0.04f, 0.1f, 0f);
        img.enabled = false;

        instance = go.AddComponent<SceneFade>();
        instance.curtain = img;
        return instance;
    }

    /// <summary>Muat scene dengan efek memudar.</summary>
    /// <param name="zoomCamera">Kamera yang didekatkan ke <paramref name="zoomTarget"/> saat memudar (opsional, ortografis).</param>
    /// <param name="zoomFactor">Ukuran ortografis akhir dibanding awal, mis. 0.35 = mendekat hampir tiga kali.</param>
    public static void LoadScene(string sceneName, float fadeOut = 0.5f, float fadeIn = 0.6f,
                                 Camera zoomCamera = null, Vector3 zoomTarget = default, float zoomFactor = 0.35f)
    {
        var f = Get();
        if (f.busy) return;
        Sfx.Play(Sfx.Whoosh);
        f.StartCoroutine(f.Run(sceneName, fadeOut, fadeIn, zoomCamera, zoomTarget, zoomFactor));
    }

    IEnumerator Run(string sceneName, float fadeOut, float fadeIn, Camera cam, Vector3 target, float zoomFactor)
    {
        busy = true;
        curtain.enabled = true;
        Vector3 camStart = cam ? cam.transform.position : Vector3.zero;
        float sizeStart = cam ? cam.orthographicSize : 0f;
        var camEnd = new Vector3(target.x, target.y, camStart.z);

        for (float t = 0f; ; t += Time.unscaledDeltaTime)
        {
            float k = fadeOut <= 0f ? 1f : Mathf.Clamp01(t / fadeOut);
            float e = k * k * (3f - 2f * k);
            if (cam)
            {
                cam.transform.position = Vector3.Lerp(camStart, camEnd, e);
                cam.orthographicSize = Mathf.Lerp(sizeStart, sizeStart * zoomFactor, e);
            }
            SetAlpha(Mathf.Clamp01(k * 1.25f - 0.25f)); // mulai gelap sedikit setelah kamera bergerak
            if (k >= 1f) break;
            yield return null;
        }

        SceneManager.LoadScene(sceneName);
        yield return null; // tunggu scene baru selesai dimuat

        for (float t = 0f; ; t += Time.unscaledDeltaTime)
        {
            float k = fadeIn <= 0f ? 1f : Mathf.Clamp01(t / fadeIn);
            SetAlpha(1f - k);
            if (k >= 1f) break;
            yield return null;
        }
        curtain.enabled = false;
        busy = false;
    }

    void SetAlpha(float a)
    {
        var c = curtain.color; c.a = a; curtain.color = c;
    }
}
