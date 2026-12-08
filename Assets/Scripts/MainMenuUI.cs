using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [Header("Назва сцени бою")]
    public string battleSceneName = "BattleScene";

    [Header("Панель налаштувань")]
    public GameObject settingsPanel;
    public Slider musicSlider;
    public Slider sfxSlider;

    [Header("Кнопки складності ШІ")]
    public Button easyButton;
    public Button normalButton;

    private const string MusicPrefKey = "MusicVolume";
    private const string SfxPrefKey = "SfxVolume";
    private const string DifficultyPrefKey = "AIDifficulty";

    void Start()
    {
        float savedMusic = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicPrefKey, 0.8f));
        float savedSfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxPrefKey, 0.8f));

        if (musicSlider != null)
        {
            musicSlider.minValue = 0f;
            musicSlider.maxValue = 1f;
            musicSlider.value = savedMusic;
            musicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.value = savedSfx;
            sfxSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
        }

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        UpdateDifficultyButtonsState();
    }

    public void OnPlayClicked()
    {
        PlayerPrefs.Save();
        SceneManager.LoadScene(battleSceneName);
    }

    public void OnOpenSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
        }
    }

    public void OnCloseSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }
    }

    public void SetEasyDifficulty()
    {
        PlayerPrefs.SetInt(DifficultyPrefKey, (int)AIDifficulty.Easy);
        UpdateDifficultyButtonsState();
    }

    public void SetNormalDifficulty()
    {
        PlayerPrefs.SetInt(DifficultyPrefKey, (int)AIDifficulty.Normal);
        UpdateDifficultyButtonsState();
    }

    private void OnMusicVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat(MusicPrefKey, Mathf.Clamp01(value));
    }

    private void OnSfxVolumeChanged(float value)
    {
        PlayerPrefs.SetFloat(SfxPrefKey, Mathf.Clamp01(value));
    }

    private void UpdateDifficultyButtonsState()
    {
        int current = PlayerPrefs.GetInt(DifficultyPrefKey, (int)AIDifficulty.Normal);
        if (easyButton != null) easyButton.interactable = current != (int)AIDifficulty.Easy;
        if (normalButton != null) normalButton.interactable = current != (int)AIDifficulty.Normal;
    }
}