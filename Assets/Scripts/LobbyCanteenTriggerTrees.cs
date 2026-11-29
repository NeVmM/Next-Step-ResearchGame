using UnityEngine;

public class LobbyCanteenTriggerTrees : MonoBehaviour
{
    [Tooltip("The object to hide. Must NOT be the object this script is on.")]
    [SerializeField] private GameObject target;

    [SerializeField] private string playerTag = "Player";
    [SerializeField, Range(0f, 1f)] private float fadedAlpha = 0f;
    [SerializeField] private float fadeSpeed = 4f;

    private SpriteRenderer[] renderers;
    private float targetAlpha = 1f;
    private float currentAlpha = 1f;
    private int overlapCount;

    void Awake()
    {
        if (target == null || target == gameObject)
        {
            Debug.LogError("LobbyCanteenTriggerTrees: assign a Target that is a different object from this one.", this);
            enabled = false;
            return;
        }

        // 'true' includes inactive children, in case the target starts disabled
        renderers = target.GetComponentsInChildren<SpriteRenderer>(true);
        if (renderers.Length > 0) currentAlpha = renderers[0].color.a;
        targetAlpha = currentAlpha;
    }

    void Update()
    {
        if (Mathf.Approximately(currentAlpha, targetAlpha)) return;

        currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, fadeSpeed * Time.deltaTime);
        SetAlpha(currentAlpha);

        // Finished fading out -> hide the object completely
        if (Mathf.Approximately(currentAlpha, fadedAlpha) && targetAlpha == fadedAlpha)
            target.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) return;

        overlapCount++;
        targetAlpha = fadedAlpha;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(playerTag)) return;

        overlapCount = Mathf.Max(0, overlapCount - 1);
        if (overlapCount > 0) return;

        target.SetActive(true);   // bring it back...
        targetAlpha = 1f;         // ...and fade up to full opacity
    }

    private void SetAlpha(float a)
    {
        foreach (var sr in renderers)
        {
            Color c = sr.color;
            c.a = a;
            sr.color = c;
        }
    }
}