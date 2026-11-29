using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class DialogueVolumeControl : MonoBehaviour
{
    public AudioMixer dialogueMixer;   // assign in Inspector
    public Slider volumeSlider;

    void Start()
    {
        // Load saved value if you want persistence
        float savedValue = PlayerPrefs.GetFloat("DialogueVolume", 1f); // 1 is the default value so at the start of game volume slider is sitting at 1 (max)
        volumeSlider.value = savedValue;
        SetVolume(savedValue);

        volumeSlider.onValueChanged.AddListener(SetVolume);
    }

    public void SetVolume(float value)
    {
        float dB = Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20f;
        dialogueMixer.SetFloat("PitchDialogueVolume", dB);
        PlayerPrefs.SetFloat("PitchDialogueVolume", value); // save for next session
        PlayerPrefs.Save(); // ensures persistence
    }
}
