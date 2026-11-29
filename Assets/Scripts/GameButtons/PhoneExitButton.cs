using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PhoneExitButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject phoneUi;
    public bool phone = false;

    // TEST BOTTOM for applications
    [Header("Other Button Application (set to disable)")]
    public GameObject phoneButtonApplication_1;
    public GameObject phoneButtonApplication_2;
    public GameObject phoneButtonApplication_3;
    public GameObject phoneButtonApplication_4;
    public GameObject phoneButtonApplication_5;
    public GameObject phoneButtonApplication_6;

    [Header("Other Phone Application (set to disable)")]
    public GameObject phoneApplicationUi_1;
    public GameObject phoneApplicationUi_2;
    public GameObject phoneApplicationUi_3;
    public GameObject phoneApplicationUi_4;
    public GameObject phoneApplicationUi_5;
    public GameObject phoneApplicationUi_6;


    //public PhoneAffinityUI affinityUI;

    [Header("Mobile Buttons (set to disable)")]
    public GameObject interactButtonMobile;
    public GameObject runButtonMobile;

    // NPC Target UI
    public GameObject npcTargetList;

    // Color Hover Mouse
    public Image phoneExitButton; // assign the Exit Button GameObject here
    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;











    public void Start()
    {
        phoneUi.SetActive(false);
        //AppContents_Application1.SetActive(false);
        phoneApplicationUi_1.SetActive(false);
        phoneApplicationUi_2.SetActive(false);
        phoneApplicationUi_3.SetActive(false);
        phoneApplicationUi_4.SetActive(false);
        phoneApplicationUi_5.SetActive(false);
        phoneApplicationUi_6.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        phoneExitButton.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        phoneExitButton.color = normalColor;
    }

    public void OnStartClick_AlsoHomeScreen()
    {
        phoneUi.SetActive(true);

        //AppContents_Application1.SetActive(false);
        phoneApplicationUi_1.SetActive(false);
        phoneApplicationUi_2.SetActive(false);
        phoneApplicationUi_3.SetActive(false);
        phoneApplicationUi_4.SetActive(false);
        phoneApplicationUi_5.SetActive(false);
        phoneApplicationUi_6.SetActive(false);

        phoneButtonApplication_1.SetActive(true);
        phoneButtonApplication_2.SetActive(true);
        phoneButtonApplication_3.SetActive(true);
        phoneButtonApplication_4.SetActive(true);
        phoneButtonApplication_5.SetActive(true);
        phoneButtonApplication_6.SetActive(true);

        //Run & Interact Mobile buttons set to false
        interactButtonMobile.SetActive(false);
        runButtonMobile.SetActive(false);

        //NPC Target List set to false
        npcTargetList.SetActive(false);

        //affinityUI.RefreshUI();
        Debug.Log("Phone UI opened!");
    }

    // ========================= FOR PHONE (ON SCREEN) =========================
    public void ExitPhone() // for 3 buttons at the bottom of the phone UI (Exit, Home, Back)
    {
        phoneUi.SetActive(false);

        //AppContents_Application1.SetActive(false);
        phoneApplicationUi_1.SetActive(false);
        phoneApplicationUi_2.SetActive(false);
        phoneApplicationUi_3.SetActive(false);
        phoneApplicationUi_4.SetActive(false);
        phoneApplicationUi_5.SetActive(false);
        phoneApplicationUi_6.SetActive(false);

        phoneButtonApplication_1.SetActive(false);
        phoneButtonApplication_2.SetActive(false);
        phoneButtonApplication_3.SetActive(false);
        phoneButtonApplication_4.SetActive(false);
        phoneButtonApplication_5.SetActive(false);
        phoneButtonApplication_6.SetActive(false);

        // Re‑enable mobile buttons
        interactButtonMobile.SetActive(true);
        runButtonMobile.SetActive(true);

        //affinityUI.RefreshUI();
        Debug.Log("Exits phone");
    }

    public void GoBack()
    {
        // Case 1: If any content is open → close content and go to home screen
        if
            (phoneApplicationUi_1.activeSelf ||
            phoneApplicationUi_2.activeSelf ||
            phoneApplicationUi_3.activeSelf ||
            phoneApplicationUi_4.activeSelf ||
            phoneApplicationUi_5.activeSelf ||
            phoneApplicationUi_6.activeSelf)
        {
            // Close all content canvases
            phoneApplicationUi_1.SetActive(false);
            phoneApplicationUi_2.SetActive(false);
            phoneApplicationUi_3.SetActive(false);
            phoneApplicationUi_4.SetActive(false);
            phoneApplicationUi_5.SetActive(false);
            phoneApplicationUi_6.SetActive(false);

            // Show home screen buttons
            phoneButtonApplication_1.SetActive(true);
            phoneButtonApplication_2.SetActive(true);
            phoneButtonApplication_3.SetActive(true);
            phoneButtonApplication_4.SetActive(true);
            phoneButtonApplication_5.SetActive(true);
            phoneButtonApplication_6.SetActive(true);

            phoneUi.SetActive(true); // keep phone visible
            Debug.Log("Returned to Home Screen!");
        }
        // Case 2: If already on home screen → close the phone
        else if
            (phoneButtonApplication_1.activeSelf ||
            phoneButtonApplication_2.activeSelf ||
            phoneButtonApplication_3.activeSelf ||
            phoneButtonApplication_4.activeSelf ||
            phoneButtonApplication_5.activeSelf ||
            phoneButtonApplication_6.activeSelf) // If any home screen button is active
        {
            phoneUi.SetActive(false);

            phoneButtonApplication_1.SetActive(false);
            phoneButtonApplication_2.SetActive(false);
            phoneButtonApplication_3.SetActive(false);
            phoneButtonApplication_4.SetActive(false);
            phoneButtonApplication_5.SetActive(false);
            phoneButtonApplication_6.SetActive(false);

            // Re‑enable mobile buttons
            interactButtonMobile.SetActive(true);
            runButtonMobile.SetActive(true);

            Debug.Log("Phone closed!");
        }
    }
}

