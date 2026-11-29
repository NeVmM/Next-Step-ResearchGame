using UnityEngine;

public class RoutineManager : MonoBehaviour
{
    public static RoutineManager Instance { get; private set; }

    public NPCController.CampusRoutine currentRoutine = NPCController.CampusRoutine.MorningClasses;
    public float routineDuration = 180f;

    public float TimeRemaining { get; private set; }

    private void Awake()
    {
        Instance = this;
        TimeRemaining = routineDuration;
    }

    private void Update()
    {
        TimeRemaining -= Time.deltaTime;
        if (TimeRemaining > 0f) return;

        TimeRemaining = routineDuration;
        currentRoutine = currentRoutine == NPCController.CampusRoutine.MorningClasses ? NPCController.CampusRoutine.LunchBreak
                       : currentRoutine == NPCController.CampusRoutine.LunchBreak ? NPCController.CampusRoutine.AfternoonStudy
                       : NPCController.CampusRoutine.MorningClasses;
    }
}