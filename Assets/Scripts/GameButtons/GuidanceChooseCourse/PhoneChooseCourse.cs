using UnityEngine;

public class PhoneChooseCourse : MonoBehaviour
{
    public GameObject mainApplicationButton;
    public GameObject mainPhoneApplicationUi;   // ✅ Root phone UI
    public GameObject mainScrollViewUi;

    public GameObject chooseCoursePanel; // Reference to the Choose Course Panel

    [Header("Other Button Application (set to disable)")]
    public GameObject phoneButtonApplication_1;
    public GameObject phoneButtonApplication_2;
    public GameObject phoneButtonApplication_3;
    public GameObject phoneButtonApplication_4;
    public GameObject phoneButtonApplication_5;

    [Header("Other Phone Application (set to disable)")]
    public GameObject phoneApplicationUi_1;
    public GameObject phoneApplicationUi_2;
    public GameObject phoneApplicationUi_3;
    public GameObject phoneApplicationUi_4;
    public GameObject phoneApplicationUi_5;

    void Start()
    {
        mainScrollViewUi.SetActive(false);
        phoneApplicationUi_1.SetActive(false);
        phoneApplicationUi_2.SetActive(false);
        phoneApplicationUi_3.SetActive(false);
        phoneApplicationUi_4.SetActive(false);
        phoneApplicationUi_5.SetActive(false);
        chooseCoursePanel.SetActive(false); // Ensure hidden at start
    }

    public void OnStartClick()
    {
        Debug.Log("Button pressed, running OnStartClick!");

        mainPhoneApplicationUi.SetActive(true);
        mainScrollViewUi.SetActive(true);

        // Disable other Phone Application Buttons
        phoneButtonApplication_1.SetActive(false);
        phoneButtonApplication_2.SetActive(false);
        phoneButtonApplication_3.SetActive(false);
        phoneButtonApplication_4.SetActive(false);
        phoneButtonApplication_5.SetActive(false);

        // Disable other Phone Applications UI
        phoneApplicationUi_1.SetActive(false);
        phoneApplicationUi_2.SetActive(false);
        phoneApplicationUi_3.SetActive(false);
        phoneApplicationUi_4.SetActive(false);
        phoneApplicationUi_5.SetActive(false);

        // Show the Choose Course Panel
        chooseCoursePanel.SetActive(true);
    }

    public void CloseApplication_1()
    {
        mainPhoneApplicationUi.SetActive(false);
        mainScrollViewUi.SetActive(false);
        phoneApplicationUi_1.SetActive(false);
        phoneApplicationUi_2.SetActive(false);
        phoneApplicationUi_3.SetActive(false);
        phoneApplicationUi_4.SetActive(false);
        phoneApplicationUi_5.SetActive(false);

        chooseCoursePanel.SetActive(false);
        Debug.Log("Application UI closed!");
    }

    // ✅ New method: called when you press a button inside the ChooseCoursePanel
    /*public void OnChooseCourseConfirmed()
    {
        // Hide the panel
        chooseCoursePanel.SetActive(false);

        // Hide the phone UI too
        mainPhoneApplicationUi.SetActive(false);
        mainScrollViewUi.SetActive(false);

        Debug.Log("Course chosen → Panel and Phone UI hidden!");
    }*/
}
