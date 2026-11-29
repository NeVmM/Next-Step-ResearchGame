using System.Collections.Generic;
using UnityEngine;

public class NPCHighlightSpawner : MonoBehaviour
{
    [Header("Highlight look")]
    public Sprite ringSprite;                                   // any circle/ring sprite
    public Vector3 localPosition = new Vector3(0f, -0.4f, 0f);  // under the NPC's feet
    public Vector3 localScale = Vector3.one;

    [Header("Behavior")]
    public bool onlyOneCourseAtATime = true;

    // course name -> highlight objects
    readonly Dictionary<string, List<GameObject>> byCourse = new Dictionary<string, List<GameObject>>();
    readonly HashSet<string> activeCourses = new HashSet<string>();

    void Start()
    {
        var npcs = FindObjectsByType<NPCDialogue>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (var npc in npcs)
        {
            var npcSprite = npc.GetComponentInChildren<SpriteRenderer>();

            var go = new GameObject("Highlight");
            go.transform.SetParent(npc.transform, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ringSprite;
            if (npcSprite != null)
            {
                sr.sortingLayerID = npcSprite.sortingLayerID;
                sr.sortingOrder = npcSprite.sortingOrder - 1;   // just under the NPC
            }

            go.AddComponent<NPCHighlight>();
            go.SetActive(false);

            string course = npc.courseType;
            if (!byCourse.TryGetValue(course, out var list))
                byCourse[course] = list = new List<GameObject>();
            list.Add(go);
        }
    }

    // Hook to each course button's OnClick, and type the course name in the string field
    public void ToggleCourse(string course)
    {
        bool turnOn = !activeCourses.Contains(course);

        if (turnOn && onlyOneCourseAtATime)
            foreach (var c in new List<string>(activeCourses))
                SetCourse(c, false);

        SetCourse(course, turnOn);
    }

    void SetCourse(string course, bool on)
    {
        if (on) activeCourses.Add(course); else activeCourses.Remove(course);

        if (byCourse.TryGetValue(course, out var list))
            foreach (var go in list)
                if (go != null) go.SetActive(on);
    }
}