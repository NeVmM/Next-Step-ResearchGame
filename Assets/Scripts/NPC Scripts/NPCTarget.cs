using System.Collections.Generic;
using UnityEngine;

public class NPCTarget : MonoBehaviour
{
    public string course = "BSIT";          // set per NPC in the Inspector
    public SpriteRenderer highlight;        // child sprite (ring/glow), disabled by default

    public Color uninteractedColor = Color.red;
    public Color interactedColor = Color.green;

    public bool Interacted { get; private set; }

    // Registry, so you never need FindObjectsOfType with 100+ NPCs
    public static readonly List<NPCTarget> All = new List<NPCTarget>();

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        if (highlight != null) highlight.enabled = false;
    }

    public void SetHighlight(bool on)
    {
        if (highlight == null) return;
        highlight.enabled = on;
        Refresh();
    }

    public void MarkInteracted()
    {
        Interacted = true;
        Refresh();
    }

    void Refresh()
    {
        if (highlight != null)
            highlight.color = Interacted ? interactedColor : uninteractedColor;
    }
}