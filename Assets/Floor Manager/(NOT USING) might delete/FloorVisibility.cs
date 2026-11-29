using UnityEngine;

public class FloorVisibility : MonoBehaviour
{
    public bool IsVisible { get; private set; } = true;

    private Renderer[] renderers;
    private Collider2D[] physicsColliders;

    private void Awake()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        physicsColliders = GetComponentsInChildren<Collider2D>(true);
    }

    public void SetFloorVisible(bool visible)
    {
        IsVisible = visible;

        // 1. Toggle Visuals (Sprites & Tilemaps)
        foreach (Renderer r in renderers)
        {
            if (r != null) r.enabled = visible;
        }

        // 2. Toggle Player Obstacles, while preserving NPC Zones
        foreach (Collider2D col in physicsColliders)
        {
            if (col == null) continue;

            // Trigger zones and Stair Zone Connectors stay active for NPC pathfinding
            bool isNPCZone = col.isTrigger ||
                             //col.GetComponent<StairZoneConnector>() != null ||
                             col.gameObject.name.ToLower().Contains("zone");

            if (!isNPCZone)
            {
                col.enabled = visible;
            }
        }
    }
}