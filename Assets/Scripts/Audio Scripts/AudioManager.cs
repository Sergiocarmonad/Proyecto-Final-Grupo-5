using Game.Reef;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private GameObject gameplayAudio;
    [SerializeField] private GameObject menuAudio;
    [SerializeField] private GameObject gameplayMusic;
    private ReefHealth reefHealth;
    public static AudioManager Instance { get; private set; }


    private void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void StartGameplayAudio()
    {
        StopMenuMusic();
        gameplayAudio.SetActive(true);
        menuAudio.SetActive(false);
    }

    public void StartMenuAudio()
    {
        StopGameplayMusic();
        gameplayAudio.SetActive(false);
        menuAudio.SetActive(true);
    }

    public void PlayUIHover()
    {
        AkUnitySoundEngine.PostEvent("Button_Hover", gameObject);
    }

    public void PlayUIClick()
    {
        AkUnitySoundEngine.PostEvent("Button_Click", gameObject);
    }

    public void PlayStartSound()
    {
        AkUnitySoundEngine.PostEvent("Start_Sound", gameObject);
    }

    public void PlayMenuMusic()
    {
        AkUnitySoundEngine.PostEvent("Main_Menu_Music", gameObject);
    }

    public void StopMenuMusic()
    {
        AkUnitySoundEngine.PostEvent("Stop_Menu_Music", gameObject);
    }

    public void SetMusicVolume(float value)
    {
        AkUnitySoundEngine.SetRTPCValue("MusicVolume", value);
    }

    public void SetSFXVolume(float value)
    {
        AkUnitySoundEngine.SetRTPCValue("SFXVolume", value);
    }

    public void StopSpraySFX()
    {
        AkUnitySoundEngine.PostEvent("Stop_Spray", gameObject);
    }

    public void PlayGameplayMusic()
    {
        AkUnitySoundEngine.PostEvent("Play_Gameplay_Music", gameObject);
    }

    public void SetNormalMusicState()
    {
        AkUnitySoundEngine.SetState("Music_State", "Normal_Music");
    }

    public void PlayOctopusMusicLoop()
    {
        AkUnitySoundEngine.SetState("Music_State", "Octopus_Music");
    }

    public void StopGameplayMusic()
    {
        AkUnitySoundEngine.PostEvent("Stop_Gameplay_Music", gameObject);
    }

    public void RefreshHealthReference()
    {
        reefHealth = FindFirstObjectByType<ReefHealth>();

        if (reefHealth != null)
        {
            reefHealth.HealthChanged -= UpdateHealthAudio;
            reefHealth.HealthChanged += UpdateHealthAudio;

            UpdateHealthAudio(
                reefHealth.CurrentHealth,
                reefHealth.MaxHealth
            );
        }
    }

    private void UpdateHealthAudio(float currentHealth, float maxHealth)
    {
        float healthPercentage = maxHealth > 0f
            ? (currentHealth / maxHealth) * 100f
            : 0f;

        AkUnitySoundEngine.SetRTPCValue("HealthPercentage", healthPercentage);
    }

    public void PlayHeartbeat()
    {
        AkUnitySoundEngine.PostEvent("Play_Heartbeat", gameObject);
    }

    public void StopHeartbeat()
    {
        AkUnitySoundEngine.PostEvent("Stop_Heartbeat", gameObject);
    }


}
