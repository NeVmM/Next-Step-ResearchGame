using UnityEngine;
using TMPro;

public class RoutineUI : MonoBehaviour
{
    public TMP_Text routineText;   // the only thing you assign

    private NPCController npc;
    private NPCController.CampusRoutine lastRoutine;
    private bool initialized;

    private void Update()
    {
        // Find an NPC automatically (also retries if none exist yet)
        if (npc == null)
        {
            npc = FindFirstObjectByType<NPCController>();
            initialized = false;
            if (npc == null) return;
        }

        if (!initialized || npc.currentRoutine != lastRoutine)
        {
            initialized = true;
            lastRoutine = npc.currentRoutine;
            routineText.text = GetLabel(lastRoutine);
        }
    }

    private string GetLabel(NPCController.CampusRoutine r)
    {
        switch (r)
        {
            case NPCController.CampusRoutine.MorningClasses: return "Class";
            case NPCController.CampusRoutine.LunchBreak: return "Lunch";
            case NPCController.CampusRoutine.AfternoonStudy: return "Class";
            //case NPCController.CampusRoutine.FreeRoam: return "Free Time";
            default: return r.ToString();
        }
    }
}