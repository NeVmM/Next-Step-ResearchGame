using UnityEngine;

public class TreeFadeHallway : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private BoxCollider2D fadeCollider;
    [SerializeField] private GameObject player;
    [SerializeField] private SpriteRenderer objectToFade;
    [SerializeField] private PlayerSpotlight playerSpotlight; // optional, auto-found if empty

    [Header("Fade Settings")]
    [Range(0f, 1f)]
    [SerializeField] private float fadedAlpha = 0.3f;
    [SerializeField] private float fadeSpeed = 2f;

    private float originalAlpha;
    private float targetAlpha;

    private void Start()
    {
        originalAlpha = objectToFade.color.a;
        targetAlpha = originalAlpha;

        if (playerSpotlight == null && player != null)
            playerSpotlight = player.GetComponentInChildren<PlayerSpotlight>();
    }

    private void Update()
    {
        if (objectToFade == null) return;

        Color color = objectToFade.color;
        color.a = Mathf.MoveTowards(color.a, targetAlpha, fadeSpeed * Time.deltaTime);
        objectToFade.color = color;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject != player) return;

        targetAlpha = fadedAlpha;
        if (playerSpotlight != null)
            playerSpotlight.EnterFadeZone(objectToFade);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.gameObject != player) return;

        targetAlpha = originalAlpha;
        if (playerSpotlight != null)
            playerSpotlight.ExitFadeZone(objectToFade);
    }

    // If the tree gets disabled while the player is inside, release the spotlight
    private void OnDisable()
    {
        if (playerSpotlight != null)
            playerSpotlight.ExitFadeZone(objectToFade);
    }

    public bool ControlsObject(SpriteRenderer renderer)
    {
        return renderer == objectToFade;
    }
}