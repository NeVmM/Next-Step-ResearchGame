using UnityEngine;


public class PhoneApplications : MonoBehaviour
{
    public GameObject mainApplicationButton;
    public GameObject mainPhoneApplicationUi;
    public GameObject mainScrollViewUi;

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





    public void Start()
    {
        mainScrollViewUi.SetActive(false);
        phoneApplicationUi_1.SetActive(false);
        phoneApplicationUi_2.SetActive(false);
        phoneApplicationUi_3.SetActive(false);
        phoneApplicationUi_4.SetActive(false);
        phoneApplicationUi_5.SetActive(false);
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
    }

    // ========================= FOR PHONE (ON SCREEN) =========================
    public void CloseApplication_1()
    {
        mainPhoneApplicationUi.SetActive(false);
        mainScrollViewUi.SetActive(false);
        phoneApplicationUi_1.SetActive(false);
        phoneApplicationUi_2.SetActive(false);
        phoneApplicationUi_3.SetActive(false);
        phoneApplicationUi_4.SetActive(false);
        phoneApplicationUi_5.SetActive(false);
        Debug.Log("Application UI closed!");
    }
}
