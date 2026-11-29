using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class FloorTransition : MonoBehaviour
{
    public enum EdgeDirection
    {
        Up,
        Down,
        Right,
        Left
    }

    [Header("Connected Floors")]
    [Tooltip("Root GameObject of the bottom floor.")]
    public GameObject bottomFloor;

    [Tooltip("Root GameObject of the top floor.")]
    public GameObject topFloor;

    [Header("Layer Names")]
    public string playerLayerName = "Player";
    public string bottomFloorLayerName = "Floor1";
    public string topFloorLayerName = "Floor2";

    [Header("Trigger Direction")]
    [Tooltip("Direction the player walks to reach the TOP floor.")]
    public EdgeDirection topFloorDirection = EdgeDirection.Up;

    [Header("Extra Stair Sprites (optional)")]
    [Tooltip("Independent stair GameObjects to show/fade in ONLY on the bottom floor.")]
    public List<GameObject> bottomStairs = new List<GameObject>();

    [Tooltip("Independent stair GameObjects to show/fade in ONLY on the top floor.")]
    public List<GameObject> topStairs = new List<GameObject>();

    [Header("Settings")]
    public float fadeSpeed = 4f;

    private Collider2D triggerCollider;
    private Coroutine transitionRoutine;
    private GameObject player;
    private Vector2 enterPos;

    private int playerLayer;
    private int bottomFloorLayer;
    private int topFloorLayer;

    private void Awake()
    {
        triggerCollider = GetComponent<Collider2D>();

        playerLayer = LayerMask.NameToLayer(playerLayerName);
        bottomFloorLayer = LayerMask.NameToLayer(bottomFloorLayerName);
        topFloorLayer = LayerMask.NameToLayer(topFloorLayerName);

        // Only complain if this object is actually set up as a floor transition.
        // Unused instances (no floors assigned) stay silent.
        bool inUse = bottomFloor != null || topFloor != null;
        if (inUse && (playerLayer == -1 || bottomFloorLayer == -1 || topFloorLayer == -1))
        {
            Debug.LogWarning($"[{name}] One or more layers are not defined in the Tag Manager " +
                             $"(Player:'{playerLayerName}', Bottom:'{bottomFloorLayerName}', Top:'{topFloorLayerName}'). " +
                             "Collision switching is skipped for the missing layers.", this);
        }
    }

    private void Start()
    {
        if (bottomFloor != null)
        {
            bottomFloor.SetActive(true);
            SetRenderersVisibility(bottomFloor, true);
            SetAlpha(bottomFloor, 1f);
        }

        if (topFloor != null)
        {
            topFloor.SetActive(true);
            SetAlpha(topFloor, 0f);
            SetRenderersVisibility(topFloor, false);
        }

        SetActiveAll(bottomStairs, true);
        SetAlphaAll(bottomStairs, 1f);

        SetActiveAll(topStairs, false);
        SetAlphaAll(topStairs, 0f);

        // Initial collision: collide with bottom floor, ignore top floor
        SetFloorCollision(false, true);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        enterPos = other.transform.position;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        player = other.gameObject;

        Vector2 exitPos = other.transform.position;
        bool goingToTopFloor = DeterminesTopFloor(exitPos);

        // Update Physics Collision immediately
        SetFloorCollision(goingToTopFloor, !goingToTopFloor);

        if (transitionRoutine != null)
            StopCoroutine(transitionRoutine);

        transitionRoutine = StartCoroutine(TransitionRoutine(goingToTopFloor));
    }

    // Safe wrapper: skips any layer that isn't defined so Unity never throws.
    private void SetFloorCollision(bool ignoreBottom, bool ignoreTop)
    {
        if (playerLayer == -1) return;

        if (bottomFloorLayer != -1)
            Physics2D.IgnoreLayerCollision(playerLayer, bottomFloorLayer, ignoreBottom);

        if (topFloorLayer != -1)
            Physics2D.IgnoreLayerCollision(playerLayer, topFloorLayer, ignoreTop);
    }

    private bool DeterminesTopFloor(Vector2 exitPos)
    {
        switch (topFloorDirection)
        {
            case EdgeDirection.Up:
                return exitPos.y > enterPos.y;

            case EdgeDirection.Down:
                return exitPos.y < enterPos.y;

            case EdgeDirection.Right:
                return exitPos.x > enterPos.x;

            case EdgeDirection.Left:
                return exitPos.x < enterPos.x;
        }

        return false;
    }

    // =========================================================
    // NORMAL FLOOR TRANSITION
    // =========================================================

    private IEnumerator TransitionRoutine(bool goingToTopFloor)
    {
        GameObject floorToHide = goingToTopFloor ? bottomFloor : topFloor;
        GameObject floorToShow = goingToTopFloor ? topFloor : bottomFloor;

        List<GameObject> stairsToHide = goingToTopFloor ? bottomStairs : topStairs;
        List<GameObject> stairsToShow = goingToTopFloor ? topStairs : bottomStairs;

        // Prepare destination floor
        if (floorToShow != null)
        {
            floorToShow.SetActive(true);
            SetRenderersVisibility(floorToShow, true);
            SetAlpha(floorToShow, 0f);
        }

        SetActiveAll(stairsToShow, true);
        SetAlphaAll(stairsToShow, 0f);

        float progress = 0f;

        while (progress < 1f)
        {
            progress += Time.deltaTime * fadeSpeed;

            if (floorToHide != null)
                SetAlpha(floorToHide, Mathf.Lerp(1f, 0f, progress));

            if (floorToShow != null)
                SetAlpha(floorToShow, Mathf.Lerp(0f, 1f, progress));

            SetAlphaAll(stairsToHide, Mathf.Lerp(1f, 0f, progress));
            SetAlphaAll(stairsToShow, Mathf.Lerp(0f, 1f, progress));

            yield return null;
        }

        // Final state
        if (floorToHide != null)
        {
            SetAlpha(floorToHide, 0f);
            SetRenderersVisibility(floorToHide, false);
        }

        if (floorToShow != null)
        {
            SetAlpha(floorToShow, 1f);
            SetRenderersVisibility(floorToShow, true);
        }

        SetAlphaAll(stairsToHide, 0f);
        SetActiveAll(stairsToHide, false);

        SetAlphaAll(stairsToShow, 1f);
        SetActiveAll(stairsToShow, true);

        transitionRoutine = null;
    }

    // =========================================================
    // UI TELEPORT FLOOR SWITCH
    // =========================================================

    public void TeleportToFloor(bool goToTopFloor)
    {
        if (transitionRoutine != null)
        {
            StopCoroutine(transitionRoutine);
            transitionRoutine = null;
        }

        player = GameObject.FindGameObjectWithTag("Player");

        if (goToTopFloor)
        {
            // Floor 2 ON
            if (topFloor != null)
            {
                topFloor.SetActive(true);
                SetRenderersVisibility(topFloor, true);
                SetAlpha(topFloor, 1f);
            }

            // Floor 1 OFF
            if (bottomFloor != null)
            {
                SetAlpha(bottomFloor, 0f);
                SetRenderersVisibility(bottomFloor, false);
            }

            SetActiveAll(topStairs, true);
            SetAlphaAll(topStairs, 1f);

            SetAlphaAll(bottomStairs, 0f);
            SetActiveAll(bottomStairs, false);

            SetFloorCollision(true, false);
        }
        else
        {
            // Floor 1 ON
            if (bottomFloor != null)
            {
                bottomFloor.SetActive(true);
                SetRenderersVisibility(bottomFloor, true);
                SetAlpha(bottomFloor, 1f);
            }

            // Floor 2 OFF
            if (topFloor != null)
            {
                SetAlpha(topFloor, 0f);
                SetRenderersVisibility(topFloor, false);
            }

            SetActiveAll(bottomStairs, true);
            SetAlphaAll(bottomStairs, 1f);

            SetAlphaAll(topStairs, 0f);
            SetActiveAll(topStairs, false);

            SetFloorCollision(false, true);
        }
    }

    // =========================================================
    // ALPHA & VISIBILITY HELPERS
    // =========================================================

    private void SetRenderersVisibility(GameObject floor, bool isVisible)
    {
        if (floor == null) return;

        foreach (SpriteRenderer s in floor.GetComponentsInChildren<SpriteRenderer>(true))
            s.enabled = isVisible;

        foreach (TilemapRenderer t in floor.GetComponentsInChildren<TilemapRenderer>(true))
            t.enabled = isVisible;
    }

    private void SetAlpha(GameObject floor, float alpha)
    {
        if (floor == null) return;

        // Sprites
        foreach (SpriteRenderer s in floor.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Color c = s.color;
            c.a = alpha;
            s.color = c;
        }

        // Tilemaps (Fixed: Modifies Tilemap.color directly)
        foreach (Tilemap t in floor.GetComponentsInChildren<Tilemap>(true))
        {
            Color c = t.color;
            c.a = alpha;
            t.color = c;
        }
    }

    private void SetActiveAll(List<GameObject> objects, bool active)
    {
        if (objects == null) return;

        foreach (GameObject obj in objects)
        {
            if (obj == null) continue;
            obj.SetActive(active);
        }
    }

    private void SetAlphaAll(List<GameObject> objects, float alpha)
    {
        if (objects == null) return;

        foreach (GameObject obj in objects)
        {
            SetAlpha(obj, alpha);
        }
    }
}