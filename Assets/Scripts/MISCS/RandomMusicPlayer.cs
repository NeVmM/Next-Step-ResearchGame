using UnityEngine;

public class RandomMusicPlayer : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip[] musicTracks;

    private int lastTrack = -1;

    void Start()
    {
        PlayRandomSong();
    }

    void Update()
    {
        // Only keep playing if not paused
        if (!GameState.IsPaused && !audioSource.isPlaying)
        {
            PlayRandomSong();
        }
    }

    void PlayRandomSong()
    {
        if (musicTracks.Length == 0)
            return;

        int randomIndex;

        // Prevents the same song from playing twice in a row
        do
        {
            randomIndex = Random.Range(0, musicTracks.Length);
        }
        while (musicTracks.Length > 1 && randomIndex == lastTrack);

        lastTrack = randomIndex;

        audioSource.clip = musicTracks[randomIndex];
        audioSource.Play();
    }

    // Called by pause menu
    public void PauseMusic()
    {
        if (audioSource.isPlaying)
            audioSource.Pause();
    }

    public void ResumeMusic()
    {
        if (audioSource.clip != null)
            audioSource.UnPause();
    }
}