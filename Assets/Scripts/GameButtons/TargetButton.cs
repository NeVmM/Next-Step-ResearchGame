using UnityEngine;

public class TargetButton : MonoBehaviour
{
    public GameObject[] objects;   // drag the NPC highlights / objects here
    bool isOn;


    void Start()
    {
        isOn = false;
        foreach (var obj in objects)
            if (obj != null) obj.SetActive(false);
    }

    // Hook this to the Button's OnClick()
    public void Toggle()
    {
        isOn = !isOn;
        foreach (var obj in objects)
            if (obj != null) obj.SetActive(isOn);
    }
}