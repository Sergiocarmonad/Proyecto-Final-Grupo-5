using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cambia una placa de titulo (texto dibujado en la imagen) por su version en espanol.
/// GameLanguage lo agrega solo al cargar la escena.
/// </summary>
[DisallowMultipleComponent]
public sealed class LocalizedSprite : MonoBehaviour
{
    private Image _image;
    private Sprite _english;
    private Sprite _spanish;

    private void Awake()
    {
        _image = GetComponent<Image>();
        _english = _image != null ? _image.sprite : null;
        _spanish = GameLanguage.LoadSpanishSprite(_english);
    }

    private void OnEnable()
    {
        GameLanguage.Changed += Apply;
        Apply();
    }

    private void OnDisable()
    {
        GameLanguage.Changed -= Apply;
    }

    private void Apply()
    {
        if (_image == null || _english == null)
        {
            return;
        }

        bool spanish = GameLanguage.Current == GameLanguageId.Spanish && _spanish != null;
        _image.sprite = spanish ? _spanish : _english;
    }
}
