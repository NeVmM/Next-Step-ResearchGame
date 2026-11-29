using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;

using UnityEngine;
using static CourseAffinityManager;

public class ResultsManager : MonoBehaviour
{
    public Transform contentParent;
    public GameObject resultEntryPrefab;

    public TMP_Text[] mottoTexts; // Optional: assign 3 text fields if you still use them
    public CourseMottoDatabase mottoDatabase;

    // Stores the courses that were actually shown in the results
    private List<CourseAffinityManager.Course> displayedCourses = new List<CourseAffinityManager.Course>();

    private int currentMottoIndex = 0;


    void Start()
    {
        ShowTopResults();
    }


    void ShowTopResults()
    {
        displayedCourses = CourseAffinityManager.Instance.courses
            .Where(c => c.discovered)
            .OrderByDescending(c => c.affinity)
            .Take(3)
            .ToList();

        foreach (Transform child in contentParent)
            Destroy(child.gameObject);

        float maxAffinity = 100f;

        for (int i = 0; i < displayedCourses.Count; i++)
        {
            var entryObj = Instantiate(resultEntryPrefab, contentParent);
            var entryUI = entryObj.GetComponent<ResultEntryUI>();

            float percentage = (displayedCourses[i].affinity / maxAffinity) * 100f;

            entryUI.Setup(
                displayedCourses[i].courseName,
                percentage,
                i
            );

            // If you still want to show mottos directly on the results screen
            if (i < mottoTexts.Length)
            {
                mottoTexts[i].text =
                    mottoDatabase.GetMotto(displayedCourses[i].courseName, i);
            }
        }
    }


    // Called by TouchOverlayController to get the next motto
    public string GetNextMotto()
    {
        if (currentMottoIndex >= displayedCourses.Count)
            return "";

        string courseName = displayedCourses[currentMottoIndex].courseName;

        string motto = mottoDatabase.GetMotto(
            courseName,
            currentMottoIndex
        );

        currentMottoIndex++;

        return motto;
    }

    // NEW: gives TouchOverlayController the course info behind the motto
    // that was just returned by GetNextMotto()
    public bool GetCurrentCourseInfo(out string courseName, out float percentage, out int rank)
    {
        int idx = currentMottoIndex - 1; // GetNextMotto() already incremented it

        if (idx < 0 || idx >= displayedCourses.Count)
        {
            courseName = "";
            percentage = 0f;
            rank = -1;
            return false;
        }

        courseName = displayedCourses[idx].courseName;
        percentage = (displayedCourses[idx].affinity / 100f) * 100f;
        rank = idx; // 0 = gold, 1 = silver, 2 = bronze

        return true;
    }


    // How many courses were actually displayed
    public int GetDisplayedCourseCount()
    {
        return displayedCourses.Count;
    }


    // Reset motto sequence if needed
    public void ResetMottoSequence()
    {
        currentMottoIndex = 0;
    }
}