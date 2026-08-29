using UnityEngine;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private List<AudioClip> engineSounds = new List<AudioClip>();
    [SerializeField] private List<AudioClip> uiSounds = new List<AudioClip>();
    [SerializeField] private AudioClip backgroundMusic;

    private bool soundEnabled = true;
    private bool musicEnabled = true;

    public void Initialize()
    {
        if (musicSource == null)
            musicSource = gameObject.AddComponent<AudioSource>();
        if (sfxSource == null)
            sfxSource = gameObject.AddComponent<AudioSource>();

        // Load preferences
        soundEnabled = PlayerPrefs.GetInt("SoundEnabled", 1) == 1;
        musicEnabled = PlayerPrefs.GetInt("MusicEnabled", 1) == 1;

        PlayBackgroundMusic();
        Debug.Log("[AudioManager] Initialized");
    }

    public void PlayBackgroundMusic()
    {
        if (!musicEnabled || backgroundMusic == null) return;

        musicSource.clip = backgroundMusic;
        musicSource.loop = true;
        musicSource.volume = 0.5f;
        musicSource.Play();
    }

    public void PlaySFX(string sfxName)
    {
        if (!soundEnabled) return;

        AudioClip clip = uiSounds.Find(s => s.name == sfxName);
        if (clip != null)
            sfxSource.PlayOneShot(clip);
    }

    public void PlayEngineSound()
    {
        if (!soundEnabled || engineSounds.Count == 0) return;
        sfxSource.clip = engineSounds[0];
        sfxSource.loop = true;
        sfxSource.Play();
    }

    public void SetSoundEnabled(bool enabled)
    {
        soundEnabled = enabled;
        PlayerPrefs.SetInt("SoundEnabled", enabled ? 1 : 0);
    }

    public void SetMusicEnabled(bool enabled)
    {
        musicEnabled = enabled;
        if (enabled)
            PlayBackgroundMusic();
        else
            musicSource.Stop();
        PlayerPrefs.SetInt("MusicEnabled", enabled ? 1 : 0);
    }

    public bool IsSoundEnabled() => soundEnabled;
    public bool IsMusicEnabled() => musicEnabled;
}
