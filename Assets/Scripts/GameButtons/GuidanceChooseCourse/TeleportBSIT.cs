using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class TeleportBSIT : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("UI")]
    public GameObject guidanceChoosePanel;
    public GameObject darkBG;
    public Image chooseButton;

    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;

    [Header("Phone UI")]
    public GameObject phoneUi;

    [Header("Teleport Target")]
    public Transform teleportTarget;

    public enum DestinationFloor
    {
        Floor1 = 0,
        Floor2 = 1,
        Floor3 = 2,
        Floor4 = 3
    }

    [Header("Destination")]
    public DestinationFloor destinationFloor = DestinationFloor.Floor1;

    [Header("Floors Setup (Recommended)")]
    [Tooltip("Drag your floor root GameObjects here in order:\nElement 0 = Floor 1\nElement 1 = Floor 2\nElement 2 = Floor 3\nElement 3 = Floor 4")]
    public List<GameObject> allFloors = new List<GameObject>();

    [Header("Stairs Management")]
    [Tooltip("Independent stair GameObjects to SHOW back upon teleporting.")]
    public List<GameObject> showStairsBack = new List<GameObject>();

    [Tooltip("Independent stair GameObjects to HIDE upon teleporting.")]
    public List<GameObject> stairsToHide = new List<GameObject>();

    [Header("Mobile Buttons")]
    public GameObject interactButtonMobile;
    public GameObject runButtonMobile;

    [Header("Layer Names (must match FloorTransition / FloorInitializer)")]
    public string playerLayerName = "Player";
    public string[] floorLayerNames = { "Floor1", "Floor2", "Floor3", "Floor4" };

    private bool floorsChecked;

    // NOTE: Awake() was removed. Floor auto-detection used to run on EVERY
    // TeleportBSIT in the scene at startup, which spammed the console.
    // It now runs only once, only on the button that is actually clicked.

    /// <summary>
    /// Runs the tag auto-detect only if floors weren't assigned in the Inspector,
    /// and only once per button.
    /// </summary>
    private void EnsureFloors()
    {
        if (floorsChecked) return;
        floorsChecked = true;

        if (allFloors == null || allFloors.Count == 0)
        {
            AutoDetectFloorsByTag();
        }
    }

    /// <summary>
    /// Safely auto-detects floor GameObjects by tag without crashing if a tag doesn't exist yet.
    /// </summary>
    private void AutoDetectFloorsByTag()
    {
        allFloors = new List<GameObject> { null, null, null, null };
        string[] floorNames = Enum.GetNames(typeof(DestinationFloor));

        GameObject[] rootObjects = SceneManager.GetActiveScene().GetRootGameObjects();

        for (int i = 0; i < floorNames.Length; i++)
        {
            string tagName = floorNames[i];

            foreach (GameObject root in rootObjects)
            {
                Transform[] allChildren = root.GetComponentsInChildren<Transform>(true);
                foreach (Transform child in allChildren)
                {
                    try
                    {
                        if (child.CompareTag(tagName))
                        {
                            allFloors[i] = child.gameObject;
                            break;
                        }
                    }
                    catch
                    {
                        // Tag isn't defined in Unity Tag Manager yet, safely ignore
                        break;
                    }
                }

                if (allFloors[i] != null) break;
            }
        }
    }

    // =========================================================
    // POINTER
    // =========================================================

    public void OnPointerEnter(PointerEventData eventData)
    {
        chooseButton.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        chooseButton.color = normalColor;
    }

    // =========================================================
    // TELEPORT
    // =========================================================

    public void OnStartClick()
    {
        // 0. Make sure floors are set up (runs once, only on the clicked button)
        EnsureFloors();

        // 1. Close UI
        if (guidanceChoosePanel != null) guidanceChoosePanel.SetActive(false);
        if (darkBG != null) darkBG.SetActive(false);

        chooseButton.color = normalColor;

        // 2. Stop any active staircase transition routines in the scene
        FloorTransition[] activeTransitions = FindObjectsByType<FloorTransition>(FindObjectsSortMode.None);
        foreach (FloorTransition ft in activeTransitions)
        {
            ft.StopAllCoroutines();
        }

        // 3. Move Players
        if (teleportTarget != null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            GameObject miniMapPlayer = GameObject.FindGameObjectWithTag("MiniMapPlayer");

            if (player != null && miniMapPlayer != null)
            {
                // Main Player
                Rigidbody2D rbPlayer = player.GetComponent<Rigidbody2D>();
                if (rbPlayer != null)
                {
                    rbPlayer.linearVelocity = Vector2.zero;
                    rbPlayer.position = teleportTarget.position;
                }
                player.transform.position = teleportTarget.position;

                // MiniMap Player
                Rigidbody2D rbMiniMap = miniMapPlayer.GetComponent<Rigidbody2D>();
                if (rbMiniMap != null)
                {
                    rbMiniMap.linearVelocity = Vector2.zero;
                    rbMiniMap.position = teleportTarget.position;
                }
                miniMapPlayer.transform.position = teleportTarget.position;

                // =============================================
                // SWITCH FLOORS INSTANTLY
                // =============================================
                SwitchToFloor((int)destinationFloor);

                // Apply stairs overrides
                ApplyStairOverrides();
            }
            else
            {
                Debug.LogError("Player or MiniMapPlayer not found!");
            }
        }
        else
        {
            Debug.LogWarning($"[{name}] No teleportTarget assigned!");
        }

        // 4. Close Phone UI & Enable Mobile Controls
        if (phoneUi != null) phoneUi.SetActive(false);
        if (interactButtonMobile != null) interactButtonMobile.SetActive(true);
        if (runButtonMobile != null) runButtonMobile.SetActive(true);
    }

    // =========================================================
    // FLOOR SWITCHING
    // =========================================================

    private void SwitchToFloor(int targetFloorIndex)
    {
        int playerLayer = LayerMask.NameToLayer(playerLayerName);

        for (int i = 0; i < allFloors.Count; i++)
        {
            GameObject floorObj = allFloors[i];
            bool isTargetFloor = (i == targetFloorIndex);

            // =============================================
            // PLAYER <-> FLOOR COLLISION (layer based, same system as FloorTransition)
            // =============================================
            if (playerLayer != -1 && floorLayerNames != null && i < floorLayerNames.Length)
            {
                int floorLayer = LayerMask.NameToLayer(floorLayerNames[i]);
                if (floorLayer != -1)
                    Physics2D.IgnoreLayerCollision(playerLayer, floorLayer, !isTargetFloor);
            }

            if (floorObj == null)
            {
                if (isTargetFloor)
                {
                    Debug.LogWarning(
                        $"[{name}] Target floor (Index {i} - {destinationFloor}) " +
                        "is not assigned in the All Floors list!"
                    );
                }

                continue;
            }

            // =============================================
            // VISIBILITY
            // =============================================
            if (isTargetFloor)
            {
                floorObj.SetActive(true);
                SetRenderersVisibility(floorObj, true);
                SetAlpha(floorObj, 1f);
            }
            else
            {
                SetAlpha(floorObj, 0f);
                SetRenderersVisibility(floorObj, false);
            }
        }
    }

    // =========================================================
    // VISIBILITY & ALPHA HELPERS
    // =========================================================

    private void SetRenderersVisibility(GameObject target, bool isVisible)
    {
        if (target == null) return;

        foreach (SpriteRenderer s in target.GetComponentsInChildren<SpriteRenderer>(true))
            s.enabled = isVisible;

        foreach (TilemapRenderer t in target.GetComponentsInChildren<TilemapRenderer>(true))
            t.enabled = isVisible;
    }

    private void SetAlpha(GameObject target, float alpha)
    {
        if (target == null) return;

        foreach (SpriteRenderer s in target.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (alpha > 0f) s.enabled = true;
            Color c = s.color;
            c.a = alpha;
            s.color = c;
        }

        foreach (Tilemap t in target.GetComponentsInChildren<Tilemap>(true))
        {
            Color c = t.color;
            c.a = alpha;
            t.color = c;
        }

        foreach (TilemapRenderer tr in target.GetComponentsInChildren<TilemapRenderer>(true))
        {
            if (alpha > 0f) tr.enabled = true;
        }
    }

    // =========================================================
    // STAIRS OVERRIDES
    // =========================================================

    private void ApplyStairOverrides()
    {
        if (stairsToHide != null)
        {
            foreach (GameObject stair in stairsToHide)
            {
                if (stair == null) continue;
                SetAlpha(stair, 0f);
                stair.SetActive(false);
            }
        }

        if (showStairsBack != null)
        {
            foreach (GameObject stair in showStairsBack)
            {
                if (stair == null) continue;
                stair.SetActive(true);
                SetAlpha(stair, 1f);
            }
        }
    }
}