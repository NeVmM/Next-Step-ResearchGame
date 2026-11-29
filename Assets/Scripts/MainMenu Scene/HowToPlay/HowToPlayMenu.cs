using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HowToPlayButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject howtoplayMenu;
    public GameObject darkBG;
    public Image howtoplayButton; // assign the Settings Button GameObject here
    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;



    public void OnPointerEnter(PointerEventData eventData)
    {
        howtoplayButton.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        howtoplayButton.color = normalColor;
    }


    public void Start()
    {
        howtoplayMenu.SetActive(false);
        darkBG.SetActive(false);
    }

    public void OnStartClick()
    {
        howtoplayMenu.SetActive(true);
        darkBG.SetActive(true);
        howtoplayButton.color = normalColor; // Reset color when menu opened
    }
}
