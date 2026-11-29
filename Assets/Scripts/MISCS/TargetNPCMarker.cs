using System.Collections.Generic;
using UnityEngine;

public class TargetNPCMarker : MonoBehaviour
{
    public string course = "BSIT";   // must match the string your course button sends
    public int floor = 1;            // set per NPC in the Inspector
    public bool interacted;
    public GameObject highlight;     // your existing red/green highlight

    public static readonly List<TargetNPCMarker> All = new List<TargetNPCMarker>();
    public static event System.Action OnChanged;

    void OnEnable() { All.Add(this); OnChanged?.Invoke(); }
    void OnDisable() { All.Remove(this); OnChanged?.Invoke(); }

    // call this where you already turn the highlight from red to green
    public void MarkInteracted()
    {
        if (interacted) return;
        interacted = true;
        OnChanged?.Invoke();
    }
}