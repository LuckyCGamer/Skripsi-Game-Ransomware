using UnityEngine;

// Draws sprites lower on screen in front of sprites higher up, so the player can walk
// behind the sofa and in front of the desk.
[ExecuteAlways]
[RequireComponent(typeof(SpriteRenderer))]
public class YSort : MonoBehaviour
{
    [Tooltip("Distance from the pivot to the object's feet (negative = below the pivot).")]
    [SerializeField] private float footOffset;
    [SerializeField] private int bias;
    [Tooltip("Re-sort every frame. Only needed for things that move.")]
    [SerializeField] private bool dynamicSort;

    private SpriteRenderer sr;

    public void Setup(float offset, bool dynamic)
    {
        footOffset = offset;
        dynamicSort = dynamic;
        Apply();
    }

    private void OnEnable() => Apply();

    private void LateUpdate()
    {
        if (dynamicSort || !Application.isPlaying) Apply();
    }

    public void Apply()
    {
        if (!sr) sr = GetComponent<SpriteRenderer>();
        sr.sortingOrder = Mathf.RoundToInt(-(transform.position.y + footOffset) * 100f) + bias;
    }
}
