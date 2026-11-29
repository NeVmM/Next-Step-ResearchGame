using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;
    public AudioMixer mixer;

    [Header("UI")]
    public GameObject dialoguePanel;
    public TMP_Text dialogueText;
    public Transform choicesContainer;
    public Button choiceButtonPrefab;
    public GameObject darkBGonDialogue;
    public Image npcPortrait;
    public Image playerPortrait;
    public GameObject npcTargetButton;
    public GameObject npcTargetScreen;
    public GameObject MapButton;

    private Queue<DialogueLine> dialogueLines = new Queue<DialogueLine>();
    private DialogueChoice[] currentChoices;

    private bool dialogueActive = false;
    private NPCDialogue currentNPC;

    [SerializeField] private float typeSpeed = 0.035f;
    [SerializeField] private float autoAdvanceDelay = 1.5f;

    private Coroutine typingCoroutine;
    private bool isTyping;
    private string currentLine;
    // Tracks the DialogueLine object currently on screen, so that once the
    // player advances past it we can check whether it wants to exit the
    // dialogue or jump straight to another node instead of continuing the
    // normal queue.
    private DialogueLine currentLineData;
    private bool dialogueCancelled = false;
    private bool waitingForChoices = false;

    [Header("Audio")]
    public AudioSource voiceSource;
    public AudioSource musicSource;
    public AudioClip[] gibberishClips;

    [Header("Player Voice")]
    [Tooltip("Index into gibberishClips used for the PLAYER's lines, regardless of which NPC they're talking to.")]
    public int playerClipIndex = 0;
    public float playerBasePitch = 1f;
    public float playerPitchVarianceUp = 0.1f;
    public float playerPitchVarianceDown = 0.1f;

    [Header("Joystick")]
    public Joystick joystick;

    [Header("Mobile Buttons")]
    public GameObject interactMobileButton;
    public GameObject runMobileButton;

    [Header("Overlay Skip Button")]
    public GameObject skipOverlay;

    void Awake() { Instance = this; }

    void Start()
    {
        dialoguePanel.SetActive(false);
        darkBGonDialogue.SetActive(false);
        npcPortrait.gameObject.SetActive(false);
        playerPortrait.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!dialogueActive) return;
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (isTyping) SkipTyping();
            else DisplayNextLine();
        }
    }

    public void OnSkipOverlayPressed()
    {
        if (!dialogueActive) return;
        if (isTyping) SkipTyping();
        else DisplayNextLine();
    }

    private void SkipTyping()
    {
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        dialogueText.text = currentLine;
        isTyping = false;
        voiceSource.Stop();
    }

    public bool IsDialogueActive() => dialogueActive;

    public void StartDialogue(NPCDialogue npc)
    {
        currentNPC = npc;
        dialogueCancelled = false;
        dialogueActive = true;

        interactMobileButton.SetActive(false);
        runMobileButton.SetActive(false);
        dialoguePanel.SetActive(true);
        darkBGonDialogue.SetActive(true);
        npcPortrait.gameObject.SetActive(true);
        playerPortrait.gameObject.SetActive(true);
        joystick.gameObject.SetActive(false);
        npcTargetButton.SetActive(false);
        npcTargetScreen.SetActive(false);
        MapButton.SetActive(false);

        if (npc.portraitSprite != null) npcPortrait.sprite = npc.portraitSprite;
        if (musicSource != null) musicSource.volume = 0.25f;

        // Start at Node 0
        int startNode = 0;
        if (npc is UniqueNPC unique) startNode = unique.GetStartNodeIndex();
        StartNode(startNode);
    }

    private int currentNodeIndex = -1;
    void StartNode(int nodeIndex)
    {
        currentNodeIndex = nodeIndex;
        if (currentNPC == null || nodeIndex < 0 || nodeIndex >= currentNPC.dialogueDatabase.Count)
        {
            EndDialogue();
            return;
        }

        DialogueNode node = currentNPC.dialogueDatabase[nodeIndex];
        waitingForChoices = false;
        if (dialogueCancelled) return;

        StopAllCoroutines();
        isTyping = false;
        currentLineData = null;
        ClearChoices();
        dialogueLines.Clear();

        foreach (DialogueLine line in node.dialogueLines)
        {
            dialogueLines.Enqueue(line);
        }

        currentChoices = node.choices;
        StartCoroutine(StartNodeDelayed());
    }

    IEnumerator StartNodeDelayed()
    {
        yield return null;
        if (!dialogueCancelled) DisplayNextLine();
    }

    public void DisplayNextLine()
    {
        if (dialogueCancelled || choicesContainer.childCount > 0) return;

        // If the line that was just fully shown asked to exit or jump to a
        // specific node, honor that instead of continuing the normal queue.
        if (currentLineData != null)
        {
            DialogueLine finishedLine = currentLineData;
            currentLineData = null;

            if (finishedLine.exitDialogue)
            {
                EndDialogue();
                return;
            }
            // NOTE: guarded by the explicit overrideNextNode bool now, not
            // just "nextNodeIndex >= 0". Unity's Inspector "+" button on a
            // list does NOT run field initializers (e.g. "= -1"), so a
            // freshly added DialogueLine's nextNodeIndex silently starts at
            // the C# default of 0, not -1. That used to be misread as "jump
            // to node 0". A bool defaults to false either way, so this is
            // safe regardless of how the object was constructed.
            if (finishedLine.overrideNextNode)
            {
                StartNode(finishedLine.nextNodeIndex);
                return;
            }
        }

        if (dialogueLines.Count == 0)
        {
            if (currentChoices != null && currentChoices.Length > 0)
            {
                if (!waitingForChoices)
                {
                    waitingForChoices = true;
                    if (skipOverlay != null) skipOverlay.SetActive(false);
                    StartCoroutine(AutoShowChoices());
                }
                return;
            }

            // Only fall through to the next node in the list if this node
            // explicitly opts in. Previously this always advanced to
            // currentNodeIndex + 1 whenever a node had no choices, which
            // silently chained unrelated nodes together just because of
            // their order in the Inspector list (e.g. "greetings A"
            // flowing straight into "greetings B"). Now a node with no
            // choices ends the dialogue unless you explicitly tick
            // "Continue To Next Node".
            DialogueNode finishedNode = currentNPC.dialogueDatabase[currentNodeIndex];
            int nextIndex = currentNodeIndex + 1;
            if (finishedNode.continueToNextNode && nextIndex < currentNPC.dialogueDatabase.Count)
            {
                StartNode(nextIndex);
                return;
            }

            EndDialogue();
            return;
        }

        DialogueLine line = dialogueLines.Dequeue();
        currentLineData = line;
        currentLine = line.text;

        // Portrait Dimming Logic
        playerPortrait.color = line.isPlayer ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);
        npcPortrait.color = !line.isPlayer ? Color.white : new Color(0.5f, 0.5f, 0.5f, 1f);

        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeLine(line.text));
    }

    IEnumerator TypeLine(string line)
    {
        isTyping = true;
        dialogueText.text = "";
        if (skipOverlay != null) skipOverlay.SetActive(true);

        // Snapshot which speaker this line belongs to once, up front.
        // currentLineData is the DialogueLine we just dequeued in
        // DisplayNextLine(), so this coroutine always types the line that
        // matches this flag - it won't drift even if currentLineData
        // changes later.
        bool isPlayerLine = currentLineData != null && currentLineData.isPlayer;

        for (int i = 0; i < line.Length; i++)
        {
            if (dialogueCancelled) yield break;
            dialogueText.text += line[i];

            if (char.IsLetter(line[i]) && i % 3 == 0)
            {
                // Player lines always use the DialogueManager's own fixed
                // voice settings, independent of whichever NPC the player
                // happens to be talking to. NPC lines keep using that
                // NPC's own clipIndex/pitch, so each NPC stays independent
                // from every other NPC too.
                int clipIdx = isPlayerLine ? playerClipIndex : currentNPC.clipIndex;

                if (clipIdx < gibberishClips.Length)
                {
                    float basePitch = isPlayerLine ? playerBasePitch : currentNPC.basePitch;
                    float downVar = isPlayerLine ? playerPitchVarianceDown : currentNPC.pitchVarianceDown;
                    float upVar = isPlayerLine ? playerPitchVarianceUp : currentNPC.pitchVarianceUp;

                    voiceSource.pitch = Random.Range(basePitch - downVar, basePitch + upVar);
                    voiceSource.PlayOneShot(gibberishClips[clipIdx]);
                }
            }
            yield return new WaitForSeconds(typeSpeed);
        }
        isTyping = false;
    }

    IEnumerator AutoShowChoices()
    {
        yield return new WaitForSeconds(autoAdvanceDelay);
        if (!dialogueCancelled) ShowChoices();
    }

    void ShowChoices()
    {
        waitingForChoices = false;
        if (skipOverlay != null) skipOverlay.SetActive(false);

        playerPortrait.color = Color.white;
        npcPortrait.color = new Color(0.5f, 0.5f, 0.5f, 1f);

        foreach (DialogueChoice choice in currentChoices)
        {
            Button btn = Instantiate(choiceButtonPrefab, choicesContainer);
            btn.GetComponentInChildren<TMP_Text>().text = choice.choiceText;

            // Capture choice to avoid closure issues
            DialogueChoice thisChoice = choice;
            btn.onClick.AddListener(() => {
                if (dialogueCancelled) return;
                ClearChoices();

                if (thisChoice.affinityDelta != 0 && !(currentNPC is UniqueNPC))
                    CourseAffinityManager.Instance.AddAffinity(currentNPC.courseType, thisChoice.affinityDelta);

                // Tell the unique NPC which choice was picked (used to open the tutorial)
                if (currentNPC is UniqueNPC unique)
                    unique.OnChoicePicked(thisChoice.choiceText);

                if (thisChoice.exitDialogue) EndDialogue();
                else StartNode(thisChoice.nextNodeIndex);
            });
        }
    }

    void ClearChoices()
    {
        foreach (Transform child in choicesContainer) Destroy(child.gameObject);
    }

    void EndDialogue()
    {
        dialogueActive = false;
        dialogueCancelled = true;
        currentLineData = null;
        if (skipOverlay != null) skipOverlay.SetActive(false);
        interactMobileButton.SetActive(true);
        runMobileButton.SetActive(true);
        dialoguePanel.SetActive(false);
        darkBGonDialogue.SetActive(false);
        npcPortrait.gameObject.SetActive(false);
        playerPortrait.gameObject.SetActive(false);
        joystick.gameObject.SetActive(true);
        npcTargetButton.SetActive(true);
        //npcTargetScreen.SetActive(true);
        MapButton.SetActive(true);

        if (musicSource != null) musicSource.volume = 1.0f;

        // after
        if (currentNPC != null)
        {
            if (!(currentNPC is UniqueNPC))
            {
                CourseAffinityManager.Instance.AddAffinity(currentNPC.courseType, currentNPC.affinityGainForThisNpc);
                CourseAffinityManager.Instance.ReduceAllExcept(currentNPC.courseType, currentNPC.affinityLossForOtherNpcs);
            }
            if (currentNPC is UniqueNPC uniqueNpc) uniqueNpc.OnDialogueComplete();
        }
        currentNPC = null;
    }
}

// =================================== MODIFIED CLASSES FOR INDEX-BASED SYSTEM ===================================
[System.Serializable]
public class DialogueLine
{
    [TextArea(2, 5)] public string text;
    public bool isPlayer;

    // Per-line branching: if exitDialogue is true, the conversation ends as
    // soon as this line finishes and the player advances past it.
    //
    // Otherwise, if overrideNextNode is true, the player is sent straight to
    // nextNodeIndex instead of continuing to the next line in this node's
    // queue. Leave overrideNextNode unchecked (the default) for "no
    // override - just continue normally".
    //
    // IMPORTANT: this is a bool rather than an "int nextNodeIndex = -1"
    // sentinel on purpose. Unity's Inspector list "+" button constructs new
    // elements through its serializer, not "new DialogueLine()", so C#
    // field initializers like "= -1" never actually run on Inspector-added
    // entries - nextNodeIndex would silently come in as 0 (a valid node!)
    // instead of -1. A bool's serialized default (false) is safe either way.
    public bool exitDialogue;
    public bool overrideNextNode;
    public int nextNodeIndex;
}

[System.Serializable]
public class DialogueNode
{
    public string nodeName; // Label for your own sanity in the list
    public DialogueLine[] dialogueLines;
    public DialogueChoice[] choices;

    [Tooltip("If this node has no choices, should dialogue automatically continue into the NEXT node in the list above once its lines finish? Leave unchecked for standalone nodes (e.g. a one-off greeting) so they end the conversation instead of silently chaining into whatever node happens to be next in the list.")]
    public bool continueToNextNode;
}

[System.Serializable]
public class DialogueChoice
{
    public string choiceText;
    [Tooltip("The index number of the node in the NPC's Dialogue Database list.")]
    public int nextNodeIndex;
    public bool exitDialogue;

    [Header("Affinity Impact")]
    public int affinityDelta;
}