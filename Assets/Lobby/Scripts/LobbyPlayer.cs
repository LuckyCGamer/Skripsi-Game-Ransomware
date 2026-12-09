using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(SpriteRenderer))]
public class LobbyPlayer : MonoBehaviour
{
    [SerializeField] private float speed = 3.6f;
    [SerializeField] private float frameTime = 0.15f;
    [Header("3 frames each: step, stand, step")]
    [SerializeField] private Sprite[] walkDown;
    [SerializeField] private Sprite[] walkLeft;
    [SerializeField] private Sprite[] walkRight;
    [SerializeField] private Sprite[] walkUp;
    [SerializeField] private LobbyPrompt prompt;

    private static readonly int[] Cycle = { 0, 1, 2, 1 };

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Sprite[] facing;
    private Vector2 move;
    private float animTime;
    private LobbyInteractable[] interactables;
    private LobbyInteractable current;

    // Set while a dialog or the computer is busy.
    public bool Frozen { get; set; }

    public void SetPrompt(LobbyPrompt p) => prompt = p;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        facing = walkDown;
    }

    private void Start()
    {
        interactables = FindObjectsByType<LobbyInteractable>();
    }

    public void Face(Vector2 dir)
    {
        if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y)) facing = dir.x < 0 ? walkLeft : walkRight;
        else facing = dir.y > 0 ? walkUp : walkDown;
        if (facing != null && facing.Length > 1) sr.sprite = facing[1];
    }

    private void Update()
    {
        move = Frozen ? Vector2.zero : LobbyInput.Move();

        if (move != Vector2.zero)
        {
            Face(move);
            animTime += Time.deltaTime;
            sr.sprite = facing[Cycle[(int)(animTime / frameTime) % Cycle.Length]];
        }
        else
        {
            animTime = 0f;
            sr.sprite = facing[1];
        }

        current = Frozen ? null : Nearest();
        if (prompt)
        {
            if (current) prompt.Show(current.Prompt, current.PromptPosition);
            else prompt.Hide();
        }

        if (current && LobbyInput.InteractPressed())
        {
            Face(current.Point - (Vector2)transform.position);
            current.Interact(this);
        }
    }

    private void FixedUpdate()
    {
        rb.linearVelocity = move * speed;
    }

    private LobbyInteractable Nearest()
    {
        LobbyInteractable best = null;
        float bestDist = float.MaxValue;
        Vector2 feet = transform.position;
        foreach (var it in interactables)
        {
            if (!it || !it.isActiveAndEnabled || !it.CanInteract || !LobbyTutorial.Allows(it)) continue;
            float d = Vector2.Distance(feet, it.Point);
            if (d <= it.Radius && d < bestDist) { best = it; bestDist = d; }
        }
        return best;
    }
}
