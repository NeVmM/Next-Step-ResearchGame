using UnityEngine;

public class ShowPhone : MonoBehaviour
{
    public PhoneExitButton phoneExitButton; // reference to your PhoneExitButton script
    private bool isPhoneOpen = false;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            if (!isPhoneOpen)
            {
                // ✅ Open phone same as UI button
                phoneExitButton.OnStartClick_AlsoHomeScreen();
                isPhoneOpen = true;
            }
            else
            {
                // ✅ Close phone same as Exit button
                phoneExitButton.ExitPhone();
                isPhoneOpen = false;
            }
        }
    }
}
