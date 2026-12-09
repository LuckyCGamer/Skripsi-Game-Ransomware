using System.Collections;
using UnityEngine;

public class LobbyNPC : LobbyInteractable
{
    [SerializeField] private string npcName = "Resepsionis";
    [TextArea(2, 4)]
    [SerializeField] private string[] lines =
    {
        "Selamat datang di PT Maju Jaya! Kamu teknisi keamanan yang baru, kan?",
        "Tadi pagi sistem kami dimasuki peretas. Beberapa berkas mulai tidak bisa dibuka.",
        "Tolong selidiki bagaimana peretas bisa masuk. Semua email, tautan, dan daftar software ada di komputer di meja resepsionis.",
        "Dekati komputer itu, lalu tekan E untuk mulai investigasi. Semangat!"
    };
    [TextArea(2, 4)]
    [SerializeField] private string[] repeatLines =
    {
        "Komputernya ada di meja resepsionis. Tekan E di dekatnya untuk mulai investigasi."
    };
    [SerializeField] private bool greetOnStart = true;
    [SerializeField] private float greetDelay = 0.6f;

    [Header("Sprites")]
    [SerializeField] private Sprite[] idle;
    [SerializeField] private Sprite[] talk;
    [SerializeField] private Sprite[] portraitIdle;
    [SerializeField] private Sprite[] portraitTalk;
    [SerializeField] private float idleFrameTime = 0.6f;
    [SerializeField] private float talkFrameTime = 0.12f;

    [SerializeField] private LobbyDialog dialog;

    private SpriteRenderer sr;
    private bool talking;
    private bool metPlayer;
    private float animTime;

    public override bool CanInteract => !talking && !TutorialGuide.Running;

    public void SetDialog(LobbyDialog d) => dialog = d;

    private void Awake() => sr = GetComponent<SpriteRenderer>();

    private IEnumerator Start()
    {
        TutorialGuide.SetReplay(() => LobbyTutorial.Play(force: true));
        if (!greetOnStart) yield break;
        yield return new WaitForSeconds(greetDelay);
        var player = FindAnyObjectByType<LobbyPlayer>();
        if (player && !talking) Interact(player);
    }

    public override void Interact(LobbyPlayer player)
    {
        if (!dialog) return;
        talking = true;
        player.Frozen = true;
        bool firstTalk = !metPlayer;
        dialog.Show(npcName, metPlayer ? repeatLines : lines, portraitIdle, portraitTalk, () =>
        {
            talking = false;
            metPlayer = true;
            player.Frozen = false;
            // Pemain baru: setelah sapaan, resepsionis langsung memandu tutorial lobby (sekali saja).
            if (firstTalk) LobbyTutorial.Play();
        });
    }

    private void Update()
    {
        animTime += Time.deltaTime;
        bool mouthMoving = talking && dialog && dialog.IsTyping;
        var frames = mouthMoving ? talk : idle;
        float ft = mouthMoving ? talkFrameTime : idleFrameTime;
        if (sr && frames != null && frames.Length > 0)
            sr.sprite = frames[(int)(animTime / ft) % frames.Length];
    }
}
