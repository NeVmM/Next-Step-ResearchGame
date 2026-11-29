using UnityEngine;

public class UniqueNPC : NPCDialogue
{
    [Header("Unique NPC Actions")]
    public GameObject objectToActivate;
    public GameObject tutorialRoot;

    [Tooltip("Picking a choice with exactly this text opens the tutorial.")]
    public string tutorialChoiceText = "Yes please";

    [Header("Repeat Visits")]
    [Tooltip("Node to start from after the first conversation is finished.")]
    public int repeatStartNode = 3;

    bool openTutorial;
    bool hasTalkedBefore;

    // Called by DialogueManager when the dialogue starts
    public int GetStartNodeIndex()
    {
        return hasTalkedBefore ? repeatStartNode : 0;
    }

    public void OnChoicePicked(string choiceText)
    {
        if (choiceText == tutorialChoiceText)
            openTutorial = true;
    }

    public void OnDialogueComplete()
    {
        hasTalkedBefore = true;

        if (objectToActivate != null)
            objectToActivate.SetActive(true);

        if (openTutorial)
        {
            openTutorial = false;
            tutorialRoot.SetActive(true);
        }
    }
}