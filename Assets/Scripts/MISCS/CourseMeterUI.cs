using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CourseMeterUI : MonoBehaviour
{
    public TMP_Text courseNameText;
    public TMP_Text affinityText;
    public Slider affinitySlider;

    public void Setup(string courseName, int affinity)
    {
        courseNameText.text = courseName;

        affinityText.text = affinity + "/100";

        affinitySlider.maxValue = 100;
        affinitySlider.value = affinity;
    }
}