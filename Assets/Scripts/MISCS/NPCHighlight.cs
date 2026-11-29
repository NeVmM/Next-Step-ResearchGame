using UnityEngine;

public class NPCHighlight : MonoBehaviour
{
    public Color uninteractedColor = Color.red;
    public Color interactedColor = Color.green;

    SpriteRenderer sr;
    bool interacted;

    SpriteRenderer SR
    {
        get
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            return sr;
        }
    }

    void OnEnable() { Refresh(); }

    public void MarkInteracted()
    {
        interacted = true;
        Refresh();
    }

    void Refresh()
    {
        SR.color = interacted ? interactedColor : uninteractedColor;
    }

    // One-liner you can call from anywhere, finds the highlight automatically
    public static void MarkNPC(GameObject npc)
    {
        var h = npc.GetComponentInChildren<NPCHighlight>(true); // true = include inactive
        if (h != null) h.MarkInteracted();

        // also update the course/floor counter
        var marker = npc.GetComponent<TargetNPCMarker>();
        if (marker != null) marker.MarkInteracted();
    }
}