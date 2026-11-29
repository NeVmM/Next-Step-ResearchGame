using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class MusicVolume : MonoBehaviour
{
    public AudioMixer musicMixer;   // assign in Inspector
    public Slider volumeSlider;

    void Start()
    {
        float defaultValue = 1f;

        volumeSlider.value = defaultValue;
        SetVolume(defaultValue);

        volumeSlider.onValueChanged.AddListener(SetVolume);
    }

    public void SetVolume(float value)
    {
        float dB = Mathf.Log10(Mathf.Clamp(value, 0.0001f, 1f)) * 20f;
        musicMixer.SetFloat("MusicVolume", dB);
        PlayerPrefs.SetFloat("MusicVolume", value); // save for next session
        PlayerPrefs.Save(); // ensures persistence

        Debug.Log("SFX slider: " + value + " → dB: " + dB);

    }
}
