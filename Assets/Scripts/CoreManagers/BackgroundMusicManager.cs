using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class BackgroundMusicManager : MonoBehaviour
{
    public static BackgroundMusicManager Instance;

    [SerializeField] private List<AudioClip> playlist = new List<AudioClip>();
    private AudioSource audioSource;
    private int currentTrackIndex = 0;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        audioSource.loop = true;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu")
        {
            if (!audioSource.isPlaying && playlist.Count > 0)
            {
                PlayTrack(currentTrackIndex);
            }
        }
        else
        {
            StopMusic();
        }
    }

    public void PlayTrack(int index)
    {
        if (playlist.Count == 0 || index < 0 || index >= playlist.Count) return;
        currentTrackIndex = index;
        audioSource.clip = playlist[currentTrackIndex];
        audioSource.Play();
    }

    public void NextTrack()
    {
        if (playlist.Count == 0) return;
        currentTrackIndex = (currentTrackIndex + 1) % playlist.Count;
        PlayTrack(currentTrackIndex);
    }

    public void PreviousTrack()
    {
        if (playlist.Count == 0) return;
        currentTrackIndex = (currentTrackIndex - 1 + playlist.Count) % playlist.Count;
        PlayTrack(currentTrackIndex);
    }

    public void StopMusic()
    {
        audioSource.Stop();
    }

    public void TogglePlayPause()
    {
        if (audioSource == null || playlist.Count == 0) return;

        if (audioSource.isPlaying)
        {
            audioSource.Pause();
        }
        else
        {
            audioSource.Play();
        }
    }

    public bool IsPlaying()
    {
        return audioSource.isPlaying;
    }

    public List<AudioClip> GetPlaylist()
    {
        return playlist;
    }

    public int GetCurrentTrackIndex()
    {
        return currentTrackIndex;
    }

    public float GetCurrentTime()
    {
        if (audioSource != null && audioSource.clip != null) return audioSource.time;
        return 0f;
    }

    public float GetTotalTime()
    {
        if (audioSource != null && audioSource.clip != null) return audioSource.clip.length;
        return 1f;
    }

    public void SetTime(float time)
    {
        if (audioSource != null && audioSource.clip != null)
        {
            audioSource.time = Mathf.Clamp(time, 0f, audioSource.clip.length);
        }
    }
}