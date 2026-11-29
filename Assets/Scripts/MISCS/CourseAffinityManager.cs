using System.Collections.Generic;
using UnityEngine;

public class CourseAffinityManager : MonoBehaviour
{
    public bool discovered;


    public static CourseAffinityManager Instance;

    [System.Serializable]
    public class Course
    {
        public string courseName;
        public int affinity;
        public bool discovered;
    }

    public List<Course> courses = new List<Course>();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // ✅ keeps this manager alive across scenes
        }
        else
        {
            Destroy(gameObject); // ✅ prevents duplicates if another scene also has one

        }
    }

    public int GetAffinity(string courseName)
    {
        Course c = courses.Find(x => x.courseName == courseName);
        return c != null ? c.affinity : 0;
    }

    public void AddAffinity(string courseName, int amount)
    {
        Course c = courses.Find(x => x.courseName == courseName);

        if (c == null)
        {
            c = new Course();
            c.courseName = courseName;
            c.affinity = 0;
            c.discovered = false;
            courses.Add(c);
        }

        if (!c.discovered)
            c.discovered = true;

        c.affinity = Mathf.Clamp(c.affinity + amount, 0, 100);

        // 🔑 Refresh the UI after updating affinity
        if (PhoneAffinityUI.Instance != null)
            PhoneAffinityUI.Instance.RefreshUI();
    }

    public void ReduceAllExcept(string courseName, int amount)
    {
        foreach (Course c in courses)
        {
            if (c.courseName != courseName)
            {
                c.affinity = Mathf.Clamp(c.affinity - amount, 0, 100);
            }
        }
        // Refresh UI after reducing affinities
        if (PhoneAffinityUI.Instance != null)
            PhoneAffinityUI.Instance.RefreshUI();
    }

    public bool HasCourse(string courseName)
    {
        return courses.Exists(x => x.courseName == courseName);
    }

    public bool IsCourseVisible(string courseName)
    {
        // false = only active objects, true = include inactive ones
        NPCDialogue[] npcs = GameObject.FindObjectsByType<NPCDialogue>(FindObjectsInactive.Exclude);
        foreach (var npc in npcs)
        {
            if (npc.courseType == courseName && npc.showInPhoneUI)
                return true;
        }
        return false;
    }

    public void ResetAll()
    {
        foreach (var c in courses)
        {
            c.affinity = 0;
            c.discovered = false;
        }
    }
}