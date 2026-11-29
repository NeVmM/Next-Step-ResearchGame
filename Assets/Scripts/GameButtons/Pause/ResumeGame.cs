using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ResumeButtonPause : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject pauseMenu;
    public GameObject darkBG;
    public Image resumeButton; // assign the Settings Button GameObject here
    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;



    public void OnPointerEnter(PointerEventData eventData)
    {
        resumeButton.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        resumeButton.color = normalColor;
    }


    public void Start()
    {

    }

    public void OnStartClick()
    {
        pauseMenu.SetActive(false);
        darkBG.SetActive(false);
        resumeButton.color = normalColor; // Reset color when menu opened
    }
}
