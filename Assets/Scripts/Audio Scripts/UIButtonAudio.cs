using UnityEngine;
using UnityEngine.EventSystems;

public class UIButtonAudio : MonoBehaviour, IPointerEnterHandler
{
    [SerializeField] private AudioManager audioManager;

    public void OnPointerEnter(PointerEventData eventData)
    {
        //audioManager.PlayUIHover();
    }

    public void PlayClick()
    {
        //audioManager.PlayUIClick();
    }
}
