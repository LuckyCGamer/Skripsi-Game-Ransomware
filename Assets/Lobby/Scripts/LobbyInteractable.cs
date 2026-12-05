using UnityEngine;

// Something the player can walk up to and press E on.
public abstract class LobbyInteractable : MonoBehaviour
{
    [SerializeField] private string prompt = "Interaksi";
    [Tooltip("Where the player has to stand near, relative to this object.")]
    [SerializeField] private Vector2 pointOffset;
    [SerializeField] private float radius = 1.2f;
    [Tooltip("Where the [E] prompt appears, relative to this object.")]
    [SerializeField] private Vector2 promptOffset = new Vector2(0f, 1f);

    public string Prompt => prompt;
    public Vector2 Point => (Vector2)transform.position + pointOffset;
    public Vector3 PromptPosition => transform.position + (Vector3)promptOffset;
    public float Radius => radius;
    public virtual bool CanInteract => true;

    public void Setup(string promptText, Vector2 point, float range, Vector2 promptPos)
    {
        prompt = promptText;
        pointOffset = point;
        radius = range;
        promptOffset = promptPos;
    }

    public abstract void Interact(LobbyPlayer player);

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(Point, radius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(PromptPosition, new Vector3(0.4f, 0.2f, 0f));
    }
}
