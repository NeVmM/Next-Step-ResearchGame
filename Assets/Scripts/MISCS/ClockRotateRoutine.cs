using UnityEngine;

public class ClockRotateRoutine : MonoBehaviour
{
    public GameObject ClockUI; // Reference to the ClockUI GameObject
    

    // Update is called once per frame
    void Update()
    {
        {
            // rotate z axis of the clock object, overtime, to make it look like the clock is ticking
            if (ClockUI != null)
            {
                // Rotate the clock object around the z-axis
                ClockUI.transform.Rotate(0f, 0f, 0.667f * Time.deltaTime); // Adjust the rotation speed as needed
            }
        }
    }
}
