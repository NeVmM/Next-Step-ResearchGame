using UnityEngine;

public class ToggleObject : MonoBehaviour
{
    [Header("Target Objects")]
    public GameObject targetObjectPause;        // Pause menu
    public GameObject targetObjectDarkBG;       // Dark background overlay

    [Header("Key Settings")]
    public KeyCode toggleKey = KeyCode.Escape; // Key to toggle

    [Header("Disable Objects upon Pause")]
    public GameObject joystickButton;
    public GameObject runButton;
    public GameObject interactButton;
    public GameObject phoneButton;
    public GameObject npcTargetButton;
    public GameObject npcTargetList;



    void Start()
    {
        targetObjectPause.SetActive(false);
        targetObjectDarkBG.SetActive(false);
    }

    void Update()
    {
        if (Input.anyKeyDown)
            Debug.Log("Some key pressed", this);

        if (Input.GetKeyDown(KeyCode.Escape))
            Debug.Log("ESC detected", this);

        if (Input.GetKeyDown(toggleKey))
            TogglePause();
    }

    // for mobile tap button (map)
    public void TogglePause()
    {
        bool isActive = targetObjectPause.activeSelf;
        if (isActive)
        {
            targetObjectPause.SetActive(false);
            targetObjectDarkBG.SetActive(false);
            joystickButton.SetActive(true);
            runButton.SetActive(true);
            interactButton.SetActive(true);
            phoneButton.SetActive(true);
            npcTargetButton.SetActive(true);
            //npcTargetList.SetActive(true);

            Time.timeScale = 1f;
            GameState.IsPaused = false;
            AudioPause.ResumeAllAudio();
        }
        else
        {
            targetObjectPause.SetActive(true);
            targetObjectDarkBG.SetActive(true);
            joystickButton.SetActive(false);
            runButton.SetActive(false);
            interactButton.SetActive(false);
            phoneButton.SetActive(false);
            npcTargetButton.SetActive(false);
            npcTargetList.SetActive(false);

            Debug.Log($"Phone button: {phoneButton.name}, active: {phoneButton.activeSelf}", phoneButton);

            Time.timeScale = 0f;
            GameState.IsPaused = true;
            AudioPause.PauseAllAudio();
        }
    }
}
