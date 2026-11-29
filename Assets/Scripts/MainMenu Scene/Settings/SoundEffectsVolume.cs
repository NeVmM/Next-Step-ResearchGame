using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SoundEffectsVolume : MonoBehaviour
{
    public AudioMixer soundEffectsMixer;   // assign in Inspector
    public Slider volumeSlider;

    void Start()
    {
        // Load saved value if you want persistence
        float savedValue = PlayerPrefs.GetFloat("SoundEffectsVolume", 1f); // 1 is the default value so at the start of game volume slider is sitting at 1 (max)
        volumeSlider.value = savedValue;
        SetVolume(savedValue);

        volumeSlider.onValueChanged.AddListener(SetVolume);
    }

    public void SetVolume(float value)
    {
        float dB = Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20f;
        soundEffectsMixer.SetFloat("SoundEffectsVolume", dB);
        PlayerPrefs.SetFloat("SoundEffectsVolume", value); // save for next session
        PlayerPrefs.Save(); // ensures persistence
    }
}
