using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("UI Sounds")]
    [SerializeField] private AudioSource uiAudioSource;
    [SerializeField] private AudioClip buttonClick;
    [SerializeField] private AudioClip buttonHover;

    private const string MUSIC_KEY = "MusicVol";
    private const string SFX_KEY = "SoundsVol";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadSettings();
    }

    public void PlayClick()
    {
        if (buttonClick != null)
            uiAudioSource.PlayOneShot(buttonClick);
    }

    public void PlayHover()
    {
        if (buttonHover != null)
            uiAudioSource.PlayOneShot(buttonHover);
    }

    public void SetMusicVolume(float volume)
    {
        SetMixerVolume("MusicVol", volume);
        PlayerPrefs.SetFloat(MUSIC_KEY, volume);
    }

    public void SetSFXVolume(float volume)
    {
        SetMixerVolume("SoundVol", volume);
        PlayerPrefs.SetFloat(SFX_KEY, volume);
    }

    private void SetMixerVolume(string parameter, float volume)
    {
        float db = volume > 0.0001f
            ? 20f * Mathf.Log10(volume)
            : -80f;

        audioMixer.SetFloat(parameter, db);
    }

    private void LoadSettings()
    {
        float music = PlayerPrefs.GetFloat(MUSIC_KEY, 0.8f);
        float sfx = PlayerPrefs.GetFloat(SFX_KEY, 0.8f);

        SetMixerVolume("MusicVol", music);
        SetMixerVolume("SoundVol", sfx);
    }

    public float GetMusicVolume()
    {
        return PlayerPrefs.GetFloat(MUSIC_KEY, 0.8f);
    }

    public float GetSFXVolume()
    {
        return PlayerPrefs.GetFloat(SFX_KEY, 0.8f);
    }

    public void SaveSettings()
    {
        PlayerPrefs.Save();
    }
}