using UnityEngine;
using UnityEngine.UI;

public class DodgingButton : MonoBehaviour
{
    public float radius = 80f;      // how far it dodges
    public float moveSpeed = 8f;    // how quickly it moves

    [Header("Optional Shared Center")]
    public RectTransform centerImage; // assign in Inspector if you want all buttons to react to one center

    private RectTransform rectTransform;
    private Vector2 originalPos;

    void Start()
    {
        rectTransform = GetComponent<RectTransform>();
        originalPos = rectTransform.anchoredPosition; // each button’s own anchor
    }

    void Update()
    {
        // Convert mouse position to local space of the parent canvas
        Vector2 localMousePos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform.parent as RectTransform,
            Input.mousePosition,
            null,
            out localMousePos
        );

        // Decide which point defines the "direction effector"
        Vector2 effectorPos = (centerImage != null)
            ? centerImage.anchoredPosition   // shared effector
            : originalPos;                   // fallback: self

        // Direction from effector to mouse
        Vector2 dir = (localMousePos - effectorPos).normalized;

        // Opposite direction, but applied around *this button’s own center*
        Vector2 targetPos = originalPos + (-dir * radius);

        // Smoothly move toward that point
        rectTransform.anchoredPosition = Vector2.Lerp(
            rectTransform.anchoredPosition,
            targetPos,
            Time.deltaTime * moveSpeed
        );
    }
}
