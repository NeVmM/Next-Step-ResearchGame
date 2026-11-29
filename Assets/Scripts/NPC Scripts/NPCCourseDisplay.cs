using UnityEngine;
using TMPro;

public class NPCNameDisplay : MonoBehaviour
{
    [Header("References")]
    public NPCDialogue npcDialogue;       // Reference to your NPCDialogue script
    public TextMeshProUGUI courseText;    // TMP text object above NPC

    void Start()
    {
        if (npcDialogue == null)
            npcDialogue = GetComponent<NPCDialogue>();

        if (courseText != null && npcDialogue != null)
        {
            courseText.text = npcDialogue.courseType;
        }
    }
}
