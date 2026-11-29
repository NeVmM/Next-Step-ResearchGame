using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class NPCDialogue : MonoBehaviour
{
    [Header("--- DIALOGUE DATABASE (UNLIMITED) ---")]
    [Tooltip("Node 0 is ALWAYS the starting node.")]
    public List<DialogueNode> dialogueDatabase = new List<DialogueNode>();

    [Header("Course Visibility")]
    public bool showInPhoneUI = true;

    [Header("Course Info")]
    public string courseType;
    public int affinityGainForThisNpc;
    public int affinityLossForOtherNpcs;

    [Header("NPC Portrait")]
    public Sprite portraitSprite;

    [Header("Voice Settings")]
    public float basePitch = 1.0f;
    public float pitchVarianceUp = 0.1f;
    public float pitchVarianceDown = 0.2f;

    private bool playerInRange = false;

    public GameObject popUp;
    public GameObject PhoneButton;

    [Header("Course Label")]
    public TextMeshProUGUI courseText;

    [Header("Hide Phone UI")]
    public GameObject phoneUI;

    [Header("HIDE TEST FOR GUIDANCE")]
    public GameObject courseChoosePanel;

    [Header("For Mobile Buttons")]
    public static NPCDialogue currentNPC;

    [Header("Voice Settings")]
    [Range(0, 29)]
    public int clipIndex;

    private PlayerController playerController;

    [Header("Nearest NPC Settings")]
    [Tooltip("Maximum distance to consider an NPC 'near' the player for popup selection.")]
    public float maxPopupDistance = 4f;

    // PERFORMANCE: only NPCs the player is currently inside the trigger of.
    // Previously every NPC looped over EVERY NPC twice, every frame (N x N work).
    private static readonly List<NPCDialogue> inRangeNPCs = new List<NPCDialogue>();

    // The NPC whose popup is currently visible (so we only touch SetActive on change).
    private static NPCDialogue shownNPC;

    // Makes sure the nearest-NPC calculation runs only ONCE per frame, not once per NPC.
    private static int lastPopupUpdateFrame = -1;

    private Transform playerTransform;
    private NPCController npcController;
    private bool pausedForDialogue;

    private void Awake()
    {
        npcController = GetComponent<NPCController>();
    }

    private void OnDestroy()
    {
        inRangeNPCs.Remove(this);
        if (shownNPC == this) shownNPC = null;
        if (currentNPC == this) currentNPC = null;
    }

    public void Start()
    {
        popUp.SetActive(false);
        if (courseText != null)
        {
            courseText.text = courseType;
            courseText.gameObject.SetActive(false);
        }
        if (courseChoosePanel != null) courseChoosePanel.SetActive(false);

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerController = playerObj.GetComponent<PlayerController>();
            playerTransform = playerObj.transform;
        }
    }

    void Update()
    {
        if (GameState.IsPaused) return;

        bool dialogueActive = DialogueManager.Instance.IsDialogueActive();

        // Only call SetActive when the state actually changes.
        if (PhoneButton != null && PhoneButton.activeSelf == dialogueActive)
            PhoneButton.SetActive(!dialogueActive);

        if (pausedForDialogue && !dialogueActive)
        {
            ResumeMovement();
            if (playerController != null) playerController.SetPaused(false);
        }

        if (playerTransform != null)
            UpdateNearestPopup();

        if (this == currentNPC && playerInRange && (Input.GetKeyDown(KeyCode.E) || PlayerController.ConsumeInteract()))
        {
            if (playerController != null && playerController.CanInteract() && !dialogueActive)
            {
                if (phoneUI != null) phoneUI.SetActive(false);
                PauseMovement();
                playerController.SetPaused(true);
                NPCHighlight.MarkNPC(gameObject);
                DialogueManager.Instance.StartDialogue(this);
            }
        }
    }

    private void PauseMovement()
    {
        if (npcController == null || pausedForDialogue) return;
        npcController.SetPaused(true);
        pausedForDialogue = true;
    }

    private void ResumeMovement()
    {
        if (npcController == null || !pausedForDialogue) return;
        npcController.SetPaused(false);
        pausedForDialogue = false;
    }

    public void OnDialogueButtonPressed()
    {
        if (currentNPC != null && currentNPC.popUp.activeSelf && !DialogueManager.Instance.IsDialogueActive())
        {
            if (playerController != null && playerController.CanInteract())
            {
                if (currentNPC.phoneUI != null) currentNPC.phoneUI.SetActive(false);
                currentNPC.PauseMovement();
                NPCHighlight.MarkNPC(currentNPC.gameObject);
                DialogueManager.Instance.StartDialogue(currentNPC);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = true;
            currentNPC = this;
            if (!inRangeNPCs.Contains(this)) inRangeNPCs.Add(this);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = false;
            inRangeNPCs.Remove(this);
            if (currentNPC == this) currentNPC = null;
            if (shownNPC == this) shownNPC = null;
            popUp.SetActive(false);
            if (courseText != null) courseText.gameObject.SetActive(false);
        }
    }

    private void UpdateNearestPopup()
    {
        // Run once per frame no matter how many NPCs exist.
        if (lastPopupUpdateFrame == Time.frameCount) return;
        lastPopupUpdateFrame = Time.frameCount;

        NPCDialogue nearest = null;
        float nearestSqr = float.MaxValue;
        Vector3 playerPos = playerTransform.position;

        // Only the few NPCs whose trigger the player is inside.
        for (int i = inRangeNPCs.Count - 1; i >= 0; i--)
        {
            NPCDialogue npc = inRangeNPCs[i];
            if (npc == null) { inRangeNPCs.RemoveAt(i); continue; }

            float sqr = (npc.transform.position - playerPos).sqrMagnitude;
            if (sqr < nearestSqr)
            {
                nearestSqr = sqr;
                nearest = npc;
            }
        }

        float maxSqr = maxPopupDistance * maxPopupDistance;
        NPCDialogue newShown = (nearest != null && nearestSqr <= maxSqr) ? nearest : null;

        // Only touch the UI when the selected NPC actually changed.
        if (newShown != shownNPC)
        {
            if (shownNPC != null) SetPopupVisible(shownNPC, false);
            if (newShown != null) SetPopupVisible(newShown, true);
            shownNPC = newShown;
        }

        currentNPC = newShown;
    }

    private static void SetPopupVisible(NPCDialogue npc, bool visible)
    {
        if (npc.popUp != null) npc.popUp.SetActive(visible);
        if (npc.courseText != null) npc.courseText.gameObject.SetActive(visible);
    }
}