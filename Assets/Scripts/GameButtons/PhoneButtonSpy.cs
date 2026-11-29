using UnityEngine;

public class PhoneButtonSpy : MonoBehaviour
{
    void OnEnable()
    {
        Debug.Log("PHONE BUTTON ENABLED\n" + System.Environment.StackTrace, this);
    }
}