using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ExitButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject Menu; // assign the Settings Menu GameObject here
    public GameObject darkBG; // assign the Dark Background GameObject here
    public Image xLogo; // assign the child "X" Image here
    public Color normalColor = Color.white;
    public Color hoverColor = Color.black;

    public void OnPointerEnter(PointerEventData eventData)
    {
        xLogo.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        xLogo.color = normalColor;
    }


    public void OnStartClick()
    {
        Menu.SetActive(false);
        darkBG.SetActive(false);
        xLogo.color = normalColor; // Reset color when menu closed
    }
}
