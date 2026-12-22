using UnityEngine;
using UnityEngine.UI;

public class VolumeControl : MonoBehaviour
{
    [Header("Завдання 1 та 2: Загальна гучність і Reset")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private AudioSource masterAudioSource;
    [SerializeField] private Button resetButton;

    [Header("Завдання 3 (Опціонально): Music і SFX")]
    [SerializeField] private Slider musicSlider;
    [SerializeField] private AudioSource musicAudioSource;

    [SerializeField] private Slider sfxSlider;
    [SerializeField] private AudioSource sfxAudioSource;

    private const string MasterVolumeKey = "MasterVolume";
    private const string MusicVolumeKey = "MusicVolume";
    private const string SfxVolumeKey = "SfxVolume";

    private const float DefaultVolume = 1f;

    private void Awake()
    {
        // Завантажуємо збережені значення (або 1f, якщо запускаємо вперше)
        float savedMaster = PlayerPrefs.GetFloat(MasterVolumeKey, DefaultVolume);
        float savedMusic = PlayerPrefs.GetFloat(MusicVolumeKey, DefaultVolume);
        float savedSfx = PlayerPrefs.GetFloat(SfxVolumeKey, DefaultVolume);

        // Застосовуємо гучність до AudioSource та синхронізуємо Slider
        ApplyMasterVolume(savedMaster);
        if (masterSlider != null)
        {
            masterSlider.minValue = 0f;
            masterSlider.maxValue = 1f;
            masterSlider.value = savedMaster;
            masterSlider.onValueChanged.AddListener(SetMasterVolume);
        }

        ApplyMusicVolume(savedMusic);
        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.value = savedMusic;
            musicSlider.onValueChanged.AddListener(SetMusicVolume);
        }

        ApplySfxVolume(savedSfx);
        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.value = savedSfx;
            sfxSlider.onValueChanged.AddListener(SetSfxVolume);
        }

        // Підключаємо кнопку Reset
        if (resetButton != null)
        {
            resetButton.onClick.AddListener(ResetVolume);
        }
    }

    public void SetMasterVolume(float value)
    {
        ApplyMasterVolume(value);
        PlayerPrefs.SetFloat(MasterVolumeKey, value);
        PlayerPrefs.Save();
    }

    public void SetMusicVolume(float value)
    {
        ApplyMusicVolume(value);
        PlayerPrefs.SetFloat(MusicVolumeKey, value);
        PlayerPrefs.Save();
    }

    public void SetSfxVolume(float value)
    {
        ApplySfxVolume(value);
        PlayerPrefs.SetFloat(SfxVolumeKey, value);
        PlayerPrefs.Save();
    }

    public void ResetVolume()
    {
        SetMasterVolume(DefaultVolume);

        if (masterSlider != null)
        {
            masterSlider.value = DefaultVolume;
        }
    }

    private void ApplyMasterVolume(float value)
    {
        float clamped = Mathf.Clamp01(value);
        if (masterAudioSource != null)
        {
            masterAudioSource.volume = clamped;
        }
    }

    private void ApplyMusicVolume(float value)
    {
        float clamped = Mathf.Clamp01(value);
        if (musicAudioSource != null)
        {
            musicAudioSource.volume = clamped;
        }
    }

    private void ApplySfxVolume(float value)
    {
        float clamped = Mathf.Clamp01(value);
        if (sfxAudioSource != null)
        {
            sfxAudioSource.volume = clamped;
        }
    }

    private void OnDestroy()
    {
        if (masterSlider != null)
            masterSlider.onValueChanged.RemoveListener(SetMasterVolume);

        if (musicSlider != null)
            musicSlider.onValueChanged.RemoveListener(SetMusicVolume);

        if (sfxSlider != null)
            sfxSlider.onValueChanged.RemoveListener(SetSfxVolume);

        if (resetButton != null)
            resetButton.onClick.RemoveListener(ResetVolume);
    }
}