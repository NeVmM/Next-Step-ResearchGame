using UnityEngine;

public static class AudioPause
{
    public static void PauseAllAudio()
    {
        foreach (var source in Object.FindObjectsOfType<AudioSource>())
        {
            source.Pause();
        }
    }

    public static void ResumeAllAudio()
    {
        foreach (var source in Object.FindObjectsOfType<AudioSource>())
        {
            source.UnPause();
        }
    }
}
