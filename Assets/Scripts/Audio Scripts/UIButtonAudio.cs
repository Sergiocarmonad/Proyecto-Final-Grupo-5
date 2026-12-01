using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIButtonAudio : MonoBehaviour, IPointerEnterHandler
{
    private Button button;
    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(PlayClick);
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        AudioManager.Instance.PlayUIHover();
    }

    public void PlayClick()
    {
        AudioManager.Instance.PlayUIClick();
    }

    public void PlayStartGame()
    {
        AudioManager.Instance.PlayStartSound();
    }
}
