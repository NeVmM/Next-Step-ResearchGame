using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingsButtonPause : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject settingsMenu;
    public GameObject darkBG;
    public Image settingsButton; // assign the Settings Button GameObject here
    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;



    public void OnPointerEnter(PointerEventData eventData)
    {
        settingsButton.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        settingsButton.color = normalColor;
    }


    public void Start()
    {
        settingsMenu.SetActive(false);
        darkBG.SetActive(false);
    }

    public void OnStartClick()
    {
        settingsMenu.SetActive(true);
        darkBG.SetActive(true);
        settingsButton.color = normalColor; // Reset color when menu opened
    }
}
