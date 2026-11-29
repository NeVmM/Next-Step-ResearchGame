using System.Collections.Generic;
using UnityEngine;

public class PhoneAffinityUI : MonoBehaviour
{
    public Transform contentParent;
    public CourseMeterUI courseMeterPrefab;

    int index = 0;

    private Dictionary<string, CourseMeterUI> spawnedMeters =
        new Dictionary<string, CourseMeterUI>();

    public static PhoneAffinityUI Instance;

    void Awake()
    {
        Instance = this;
    }

    public void Start()
    {
        RefreshUI();
    }

    void OnEnable()
    {
        //RefreshUI();
    }

    public void RefreshUI()
    {
        foreach (var course in CourseAffinityManager.Instance.courses)
        {
            // ✅ Only show if discovered AND NPC checkbox is ON
            if ((!course.discovered || !CourseAffinityManager.Instance.IsCourseVisible(course.courseName))
                && !spawnedMeters.ContainsKey(course.courseName))
                continue;

            if (spawnedMeters.ContainsKey(course.courseName))
            {
                // ✅ Call Setup with 2 arguments
                spawnedMeters[course.courseName]
                    .Setup(course.courseName, course.affinity);
            }
            else
            {
                CourseMeterUI meter =
                    Instantiate(courseMeterPrefab, contentParent);

                // ✅ Call Setup with 2 arguments
                meter.Setup(course.courseName, course.affinity);

                spawnedMeters.Add(course.courseName, meter);
            }
        }
    }
}
