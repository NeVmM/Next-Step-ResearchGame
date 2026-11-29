using UnityEngine;
using UnityEngine.EventSystems;

public class PhoneScroll : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public static bool IsHoveringPhone;

    public void OnPointerEnter(PointerEventData eventData)
    {
        IsHoveringPhone = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        IsHoveringPhone = false;
    }

    private void OnDisable()
    {
        IsHoveringPhone = false;
    }
}