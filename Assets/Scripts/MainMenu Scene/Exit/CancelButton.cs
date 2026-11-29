using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CancelButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject exitMenu;
    public GameObject darkBG;
    public Animator transitionAnimator;
    public Image cancelButton; // assign the Cancel Button GameObject here
    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;



    public void OnPointerEnter(PointerEventData eventData)
    {
        cancelButton.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        cancelButton.color = normalColor;
    }

    public void Start()
    {
        exitMenu.SetActive(false);
        darkBG.SetActive(false);
    }

    public void OnStartClick()
    {
        exitMenu.SetActive(false);
        darkBG.SetActive(false);
        cancelButton.color = normalColor; // Reset color when menu closed
    }
}