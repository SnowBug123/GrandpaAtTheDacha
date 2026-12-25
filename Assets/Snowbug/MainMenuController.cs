using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;

public class MainMenuController : MonoBehaviour
{
    [Header("Menu Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button exitButton;
    [SerializeField] private Button backButton;

    [Header("Settings")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("Scene")]
    [SerializeField] private string gameSceneName = "GameScene";

    private const string MUSIC_KEY = "MusicVol";
    private const string SFX_KEY = "EffectsVol";

    private void Start()
    {
        // Подключаем кнопки
        playButton.onClick.AddListener(PlayGame);
        settingsButton.onClick.AddListener(OpenSettings);
        exitButton.onClick.AddListener(QuitGame);
        backButton.onClick.AddListener(CloseSettings);

        // Загружаем сохранённые настройки
        float music = PlayerPrefs.GetFloat(MUSIC_KEY, 0.8f);
        float sfx = PlayerPrefs.GetFloat(SFX_KEY, 0.8f);

        // Устанавливаем значения элементов интерфейса
        musicSlider.SetValueWithoutNotify(music);
        sfxSlider.SetValueWithoutNotify(sfx);

        // Применяем настройки
        SetMusicVolume(music);
        SetSFXVolume(sfx);

        // Подключаем настройки
        musicSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxSlider.onValueChanged.AddListener(SetSFXVolume);

        // Показываем главное меню
        mainPanel.SetActive(true);
        settingsPanel.SetActive(false);
    }

    // Запуск игры
    public void PlayGame()
    {
        SceneManager.LoadScene(gameSceneName);
    }

    // Открытие настроек
    public void OpenSettings()
    {
        mainPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    // Закрытие настроек
    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
        mainPanel.SetActive(true);
    }

    // Громкость музыки
    public void SetMusicVolume(float volume)
    {
        float db = volume > 0.0001f
            ? 20f * Mathf.Log10(volume)
            : -80f;

        audioMixer.SetFloat("MusicVol", db);

        PlayerPrefs.SetFloat(MUSIC_KEY, volume);
    }

    // Громкость эффектов
    public void SetSFXVolume(float volume)
    {
        float db = volume > 0.0001f
            ? 20f * Mathf.Log10(volume)
            : -80f;

        audioMixer.SetFloat("EffectsVol", db);

        PlayerPrefs.SetFloat(SFX_KEY, volume);
    }


    // Выход из игры
    public void QuitGame()
    {
        PlayerPrefs.Save();

        Application.Quit();

        Debug.Log("Game Closed");
    }
}