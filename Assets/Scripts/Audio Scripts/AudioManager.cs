using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private GameObject gameplayAudio;
    [SerializeField] private GameObject menuAudio;

    public void StartGameplayAudio()
    {
        gameplayAudio.SetActive(true);
        menuAudio.SetActive(false);
    }

    public void StartMenuAudio()
    {
        gameplayAudio.SetActive(false);
        menuAudio.SetActive(true);
    }
}
