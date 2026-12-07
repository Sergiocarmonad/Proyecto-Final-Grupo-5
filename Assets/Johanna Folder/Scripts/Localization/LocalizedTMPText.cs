using TMPro;
using UnityEngine;

/// <summary>
/// Muestra un texto de TextMeshPro en el idioma elegido. GameLanguage lo agrega solo al cargar la escena.
/// Guarda el texto original en ingles; si otro script cambia el texto, toma el nuevo como original.
/// </summary>
[DisallowMultipleComponent]
public sealed class LocalizedTMPText : MonoBehaviour
{
    private TMP_Text _text;
    private string _source;
    private string _applied;
    private bool _fitPrepared;

    private void Awake()
    {
        _text = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        GameLanguage.Changed += Apply;
        Refresh();
    }

    private void OnDisable()
    {
        GameLanguage.Changed -= Apply;
    }

    private void LateUpdate()
    {
        if (_text != null && _text.text != _applied)
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        if (_text == null)
        {
            return;
        }

        if (_text.text != _applied)
        {
            _source = _text.text;
        }
        Apply();
    }

    private void Apply()
    {
        if (_text == null)
        {
            return;
        }

        string translated = GameLanguage.Translate(_source);
        if (translated != _source)
        {
            PrepareFit();
        }

        _applied = translated;
        if (_text.text != translated)
        {
            _text.text = translated;
        }
    }

    // En espanol los textos suelen ser mas largos: si no caben, TextMeshPro reduce un poco la letra.
    private void PrepareFit()
    {
        if (_fitPrepared || _text.enableAutoSizing)
        {
            _fitPrepared = true;
            return;
        }

        _fitPrepared = true;
        float size = _text.fontSize;
        _text.fontSizeMax = size;
        _text.fontSizeMin = size * 0.55f;
        _text.enableAutoSizing = true;
    }
}
