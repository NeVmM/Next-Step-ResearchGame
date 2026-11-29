using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class FloatingJoystick : Joystick
{
    public static int ActiveFingerId = int.MinValue;   // finger currently on the joystick

    protected override void Start()
    {
        base.Start();
        background.gameObject.SetActive(false);

        if (EventSystem.current != null)
        {
            EventSystem.current.pixelDragThreshold = 0;
        }
    }

    public override void OnPointerDown(PointerEventData eventData)
    {
        ActiveFingerId = eventData.pointerId;
        background.anchoredPosition = ScreenPointToAnchoredPosition(eventData.position);
        background.gameObject.SetActive(true);
        base.OnPointerDown(eventData);
        OnDrag(eventData);
    }

    public override void OnPointerUp(PointerEventData eventData)
    {
        ActiveFingerId = int.MinValue;
        background.gameObject.SetActive(false);
        base.OnPointerUp(eventData);
    }
}