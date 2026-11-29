using UnityEngine;

// Attach to the root of each floor (e.g. "1st Floor", "2nd Floor").
// Every zone collider nested under this object is treated as belonging
// to this floor for NPC pathfinding and floor-visibility purposes.
public class FloorZoneId : MonoBehaviour
{
    public int floorId;
}