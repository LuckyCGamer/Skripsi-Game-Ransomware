using UnityEngine;

/// <summary>
/// Latar ruangan kantor di belakang layar komputer chapter. Saat scene dimulai, latar sedikit menjauh (zoom out)
/// seolah pemain baru duduk di depan komputer yang sama dengan di Lobby.
/// </summary>
public class RoomBackdrop : MonoBehaviour
{
    [Tooltip("Skala awal saat scene dimulai")]
    public float startScale = 1.25f;
    public float seconds = 0.9f;

    float t;

    void OnEnable()
    {
        t = 0f;
        transform.localScale = Vector3.one * startScale;
    }

    void Update()
    {
        if (t >= seconds) return;
        t += Time.unscaledDeltaTime;
        float k = Mathf.Clamp01(t / seconds);
        float e = 1f - (1f - k) * (1f - k) * (1f - k);
        transform.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, e);
    }
}
