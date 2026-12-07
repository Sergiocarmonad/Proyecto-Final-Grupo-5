using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fila de idioma en Ajustes: botones English y Español. El idioma elegido queda resaltado.
/// </summary>
public sealed class LanguageSelector : MonoBehaviour
{
    [SerializeField] private Button _englishButton;
    [SerializeField] private Button _spanishButton;
    [SerializeField, Range(0f, 1f)] private float _unselectedAlpha = 0.6f;

    private Image _englishBubble;
    private Image _spanishBubble;
    private Sprite _englishDefault;
    private Sprite _spanishDefault;

    private void Awake()
    {
        if (_englishButton == null)
        {
            _englishButton = FindButton("Button_English");
        }
        if (_spanishButton == null)
        {
            _spanishButton = FindButton("Button_Spanish");
        }

        Setup(_englishButton, GameLanguageId.English, out _englishBubble, out _englishDefault);
        Setup(_spanishButton, GameLanguageId.Spanish, out _spanishBubble, out _spanishDefault);
    }

    private void OnEnable()
    {
        GameLanguage.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        GameLanguage.Changed -= Refresh;
    }

    private Button FindButton(string childName)
    {
        Transform child = transform.Find(childName);
        return child != null ? child.GetComponent<Button>() : null;
    }

    private static void Setup(Button button, GameLanguageId language, out Image bubble, out Sprite defaultSprite)
    {
        bubble = null;
        defaultSprite = null;
        if (button == null)
        {
            return;
        }

        button.onClick.AddListener(() => GameLanguage.Set(language));
        bubble = button.targetGraphic as Image;
        defaultSprite = bubble != null ? bubble.sprite : null;
    }

    private void Refresh()
    {
        bool spanish = GameLanguage.Current == GameLanguageId.Spanish;
        Mark(_englishButton, _englishBubble, _englishDefault, !spanish);
        Mark(_spanishButton, _spanishBubble, _spanishDefault, spanish);
    }

    private void Mark(Button button, Image bubble, Sprite defaultSprite, bool selected)
    {
        if (button == null)
        {
            return;
        }

        Sprite glow = button.spriteState.highlightedSprite;
        if (bubble != null)
        {
            bubble.sprite = selected && glow != null ? glow : defaultSprite;
        }

        CanvasGroup group = button.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = button.gameObject.AddComponent<CanvasGroup>();
        }
        group.alpha = selected ? 1f : _unselectedAlpha;
    }
}
