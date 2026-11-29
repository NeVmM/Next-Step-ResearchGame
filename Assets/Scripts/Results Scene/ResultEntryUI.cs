using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ResultEntryUI : MonoBehaviour
{
    public TMP_Text courseNameText;
    public TMP_Text affinityText;
    public Image medalImage; // new field

    public Sprite goldMedal;
    public Sprite silverMedal;
    public Sprite bronzeMedal;

    //public RectTransform boxTransform; // box to scale them

    public void Setup(string courseName, float percentage, int rank)
    {
        courseNameText.text = courseName;
        affinityText.text = percentage.ToString("F0") + "%";

        // Style + medal
        if (rank == 0)
        {
            //courseNameText.fontSize = 48;
            //affinityText.fontSize = 48;
            medalImage.sprite = goldMedal;

            //boxTransform.sizeDelta = new Vector2(600, 150); // bigger
        }
        else if (rank == 1)
        {
            //courseNameText.fontSize = 36;
            //affinityText.fontSize = 36;
            medalImage.sprite = silverMedal;

            //boxTransform.sizeDelta = new Vector2(500, 120); // medium
        }
        else if (rank == 2)
        {
            //courseNameText.fontSize = 28;
            //affinityText.fontSize = 28;
            medalImage.sprite = bronzeMedal;

            //boxTransform.sizeDelta = new Vector2(400, 100); // smaller
        }
    }
}
