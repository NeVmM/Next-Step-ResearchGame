using UnityEngine;

[System.Serializable]
public class CourseMotto
{
    public string courseName;
    [TextArea] public string top1Text;
    [TextArea] public string top2Text;
    [TextArea] public string top3Text;
}

public class CourseMottoDatabase : MonoBehaviour
{
    public CourseMotto[] mottos;

    public string GetMotto(string courseName, int rank)
    {
        foreach (var entry in mottos)
        {
            if (entry.courseName == courseName)
            {
                switch (rank)
                {
                    case 0: return entry.top1Text;
                    case 1: return entry.top2Text;
                    case 2: return entry.top3Text;
                }
            }
        }
        return courseName + " has no motto defined.";
    }
}
