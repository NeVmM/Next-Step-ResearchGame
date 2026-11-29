using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class AutoButtonSound : MonoBehaviour
{
    public AudioClip[] clickSounds;
    public int soundIndex = 0;
    [Range(0f, 1f)] public float volume = 1f;

    AudioSource source;

    void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.ignoreListenerPause = true; // keeps playing while AudioListener.pause is true
    }

    void Start()
    {
        GetComponent<Button>().onClick.AddListener(PlayClick);
    }

    void PlayClick()
    {
        if (soundIndex < 0 || soundIndex >= clickSounds.Length) return;
        source.PlayOneShot(clickSounds[soundIndex], volume);
    }
}