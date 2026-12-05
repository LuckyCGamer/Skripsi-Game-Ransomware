using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// The PC on the reception desk. Pressing E boots it up and opens the Chapter 1 investigation.
public class LobbyComputer : LobbyInteractable
{
    [Tooltip("18 frames: 0-1 off, 2-15 booting, 16-17 on.")]
    [SerializeField] private Sprite[] frames;
    [SerializeField] private string sceneName = "UI_chapter1_scenario";
    [SerializeField] private float holdOnDesktop = 0.8f;

    // Frame durations in seconds, from PC_frame_info.txt.
    private static readonly float[] Durations =
    {
        0.9f, 0.9f,
        0.16f, 0.12f, 0.07f, 0.22f, 0.45f, 0.16f, 0.16f, 0.16f, 0.26f, 0.15f, 0.15f, 0.15f, 0.22f, 0.25f,
        0.55f, 0.55f
    };

    private SpriteRenderer sr;
    private bool booting;
    private float idleTime;

    public override bool CanInteract => !booting;

    private void Awake() => sr = GetComponent<SpriteRenderer>();

    private void Update()
    {
        if (booting || frames == null || frames.Length < 2) return;
        idleTime += Time.deltaTime;
        sr.sprite = frames[(int)(idleTime / Durations[0]) % 2];
    }

    public override void Interact(LobbyPlayer player)
    {
        if (booting) return;
        player.Frozen = true;
        StartCoroutine(Boot());
    }

    private IEnumerator Boot()
    {
        booting = true;
        if (frames != null && frames.Length >= 18)
        {
            for (int i = 2; i <= 15; i++)
            {
                sr.sprite = frames[i];
                yield return new WaitForSeconds(Durations[i]);
            }
            float t = 0f;
            while (t < holdOnDesktop)
            {
                sr.sprite = frames[16 + (int)(t / Durations[16]) % 2];
                t += Time.deltaTime;
                yield return null;
            }
        }
        // Kamera mendekat ke komputer sambil memudar, lalu chapter terbuka dari layar yang sama.
        SceneFade.LoadScene(sceneName, 0.8f, 0.6f, Camera.main, transform.position, 0.3f);
    }
}
