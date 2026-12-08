using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    private const string MusicVolumeKey = "MusicVolume";
    private const string SfxVolumeKey = "SfxVolume";

    [Header("Посилання")]
    public GameManager gameManager;
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Гучність")]
    [Range(0f, 1f)]
    public float musicVolume = 1f;
    [Range(0f, 1f)]
    public float sfxVolume = 1f;

    [Header("Музика матчу")]
    [Tooltip("Основна музика")]
    public AudioClip normalBattleMusic;
    [Tooltip("Динамічна музика на останню хвилину матчу")]
    public AudioClip lastMinuteMusic;
    public bool loopLastMinuteMusic = true;

    [Header("Звукові ефекти (SFX)")]
    public AudioClip batAttackSound;
    public AudioClip golemAttackSound;
    [Range(0f, 2.5f)]
    public float golemAttackVolume = 1.5f;

    public AudioClip meleeHitSound;
    [Range(0f, 1f)]
    public float meleeHitVolume = 0.5f;

    public AudioClip arrowShootSound;
    [Range(0f, 1f)]
    public float arrowShootVolume = 0.5f;

    public AudioClip fireballSound;
    public AudioClip healSound;
    public AudioClip towerDestroySound;

    [Header("Налаштування руйнування вежі")]
    [Range(1f, 2f)]
    public float towerDestroyPitch = 1.4f;

    private bool switchedToLastMinute = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, sfxVolume);
        ApplyVolumes();
    }

    void Start()
    {
        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>();
        }

        PlayNormalMusic();
    }

    void Update()
    {
        if (GameManager.IsMatchEnded) return;
        if (switchedToLastMinute || gameManager == null) return;
        if (gameManager.RemainingTime <= 60f)
        {
            SwitchToLastMinuteMusic();
        }
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
        ApplyVolumes();
    }

    public void SetSfxVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        if (musicSource != null)
        {
            musicSource.volume = musicVolume;
        }
        if (sfxSource != null)
        {
            sfxSource.volume = sfxVolume;
        }
    }

    public void PlayNormalMusic()
    {
        switchedToLastMinute = false;
        if (musicSource == null || normalBattleMusic == null) return;

        ApplyVolumes();
        musicSource.Stop();
        musicSource.clip = normalBattleMusic;
        musicSource.loop = false;
        musicSource.Play();
    }

    public void SwitchToLastMinuteMusic()
    {
        switchedToLastMinute = true;
        if (musicSource == null || lastMinuteMusic == null) return;

        ApplyVolumes();
        musicSource.Stop();
        musicSource.clip = lastMinuteMusic;
        musicSource.loop = loopLastMinuteMusic;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource != null)
        {
            musicSource.Stop();
        }
    }

    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (sfxSource == null || clip == null) return;
        Debug.Log($"[AudioManager] PlaySFX: {clip.name} (volume: {volumeScale}, sfxVolume: {sfxSource.volume})");
        sfxSource.PlayOneShot(clip, volumeScale);
    }

    public void PlayBatAttack() => PlaySFX(batAttackSound);

    public void PlayGolemAttack() => PlaySFX(golemAttackSound, golemAttackVolume);

    public void PlayMeleeHit() => PlaySFX(meleeHitSound, meleeHitVolume);

    public void PlayArrowShoot() => PlaySFX(arrowShootSound, arrowShootVolume);

    public void PlayUnitAttack(UnitData unitData, bool hasArrowPrefab, bool isBuildingOnlyUnit)
    {
        if (unitData != null && !string.IsNullOrEmpty(unitData.unitName))
        {
            string lowerName = unitData.unitName.ToLowerInvariant();

            if (batAttackSound != null && (lowerName.Contains("bat") || lowerName.Contains("drone")))
            {
                PlayBatAttack();
                return;
            }

            if (golemAttackSound != null && lowerName.Contains("golem"))
            {
                PlayGolemAttack();
                return;
            }
        }

        if (hasArrowPrefab)
        {
            PlayArrowShoot();
        }
        else if (!isBuildingOnlyUnit)
        {
            PlayMeleeHit();
        }
    }

    public void PlayFireball() => PlaySFX(fireballSound);
    public void PlayHeal() => PlaySFX(healSound);

    public void PlayTowerDestroy()
    {
        if (sfxSource == null || towerDestroySound == null) return;
        float previousPitch = sfxSource.pitch;
        sfxSource.pitch = towerDestroyPitch;
        Debug.Log($"[AudioManager] PlaySFX: {towerDestroySound.name} (pitch: {towerDestroyPitch}, sfxVolume: {sfxSource.volume})");
        sfxSource.PlayOneShot(towerDestroySound);
        sfxSource.pitch = previousPitch;
    }
}