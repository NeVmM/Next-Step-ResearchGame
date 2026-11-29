using UnityEngine;
using UnityEngine.Tilemaps;

// Runs AFTER every FloorTransition.Start() so it has the final say.
[DefaultExecutionOrder(100)]
public class FloorInitializer : MonoBehaviour
{
    [Tooltip("Floor roots in order: Floor1, Floor2, Floor3, Floor4...")]
    public GameObject[] floors;

    [Tooltip("Layer names in the same order as the floors above.")]
    public string[] floorLayerNames = { "Floor1", "Floor2", "Floor3", "Floor4" };

    public string playerLayerName = "Player";
    public int startFloor = 0; // 0 = Floor1

    void Start()
    {
        int playerLayer = LayerMask.NameToLayer(playerLayerName);

        for (int i = 0; i < floors.Length; i++)
        {
            bool isStart = (i == startFloor);

            if (floors[i] != null)
            {
                floors[i].SetActive(true);
                SetVisible(floors[i], isStart);
            }

            int layer = LayerMask.NameToLayer(floorLayerNames[i]);
            if (layer != -1)
                Physics2D.IgnoreLayerCollision(playerLayer, layer, !isStart);
        }
    }

    void SetVisible(GameObject floor, bool visible)
    {
        foreach (var s in floor.GetComponentsInChildren<SpriteRenderer>(true))
        {
            s.enabled = visible;
            var c = s.color; c.a = visible ? 1f : 0f; s.color = c;
        }
        foreach (var r in floor.GetComponentsInChildren<TilemapRenderer>(true))
            r.enabled = visible;
        foreach (var t in floor.GetComponentsInChildren<Tilemap>(true))
        {
            var c = t.color; c.a = visible ? 1f : 0f; t.color = c;
        }
    }
}