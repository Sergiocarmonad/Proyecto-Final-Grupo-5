using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Cómic de inicio: las viñetas de Eli que cuentan la historia antes de "How To Play".
// Sale al darle Play en el título. Se avanza con "Next", clic, Enter o Espacio; "Skip" o Escape lo saltan.
// El arrecife vivo del título sigue detrás, con la viñeta de los menús.
public class ComicIntro : MonoBehaviour
{
    [Header("Viñetas y textos (en inglés; se traducen solos)")]
    [SerializeField] private Sprite[] _panels;
    [SerializeField] private string[] _captions =
    {
        "In the Colombian Caribbean lives an old diver who has protected the reef all his life.",
        "One morning, the phone rang with bad news.",
        "The reef is getting sick: trash, oil and invasive lionfish are destroying it.",
        "And the pollution woke up a giant octopus from the deep.",
        "If the reef runs out of life, it will be lost forever."
    };
    [Tooltip("Globos de cada viñeta (pueden quedar vacíos). Mismo orden que las viñetas.")]
    [SerializeField] private GameObject[] _bubbles;

    [Header("UI")]
    [SerializeField] private RectTransform _panelGroup;
    [SerializeField] private Image _panel;
    [SerializeField] private TMP_Text _caption;
    [SerializeField] private Image[] _dots;
    [SerializeField] private Button _nextButton;
    [SerializeField] private Button _nextIcon;
    [SerializeField] private Button _skipButton;
    [SerializeField] private Button _panelClick;

    [Header("Puntos de avance")]
    [SerializeField] private Color _dotOn = new Color(1f, 0.886f, 0.478f, 1f);
    [SerializeField] private Color _dotOff = new Color(0.62f, 0.76f, 0.95f, 1f);
    [SerializeField] private float _dotSizeOn = 28f;
    [SerializeField] private float _dotSizeOff = 20f;

    const float FadeTime = 0.22f;

    private Action _onDone;
    private int _index;
    private bool _busy;
    private bool _open;
    private CanvasGroup _panelFade;
    private CanvasGroup _screenFade;
    private readonly Dictionary<TMP_Text, string> _english = new Dictionary<TMP_Text, string>();

    public int Count => _panels != null ? _panels.Length : 0;

    private void Awake()
    {
        if (_nextButton != null) _nextButton.onClick.AddListener(Next);
        if (_nextIcon != null) _nextIcon.onClick.AddListener(Next);
        if (_panelClick != null) _panelClick.onClick.AddListener(Next);
        if (_skipButton != null) _skipButton.onClick.AddListener(Finish);
    }

    private void Update()
    {
        if (!_open || _busy) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.escapeKey.wasPressedThisFrame) Finish();
        else if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame) Next();
    }

    public void Play(Action onDone)
    {
        _onDone = onDone;
        _index = 0;
        _busy = false;
        _open = true;

        if (_panelFade == null && _panelGroup != null) _panelFade = Fader(_panelGroup.gameObject);
        if (_screenFade == null) _screenFade = Fader(gameObject);
        _screenFade.alpha = 1f;
        _screenFade.blocksRaycasts = true;

        gameObject.SetActive(true);
        TranslateFixedTexts();
        ShowPanel(0);
        StopAllCoroutines();
        StartCoroutine(FadePanel(0f, 1f));
    }

    private void Next()
    {
        if (!_open || _busy) return;
        if (_index >= Count - 1) { Finish(); return; }
        StartCoroutine(GoTo(_index + 1));
    }

    private void Finish()
    {
        if (!_open) return;
        _open = false;
        StopAllCoroutines();
        StartCoroutine(Close());
    }

    private IEnumerator GoTo(int index)
    {
        _busy = true;
        yield return FadePanel(1f, 0f);
        ShowPanel(index);
        yield return FadePanel(0f, 1f);
        _busy = false;
    }

    private IEnumerator Close()
    {
        _busy = true;
        if (_screenFade != null) _screenFade.blocksRaycasts = false;
        float time = 0f;
        while (time < FadeTime)
        {
            time += Time.unscaledDeltaTime;
            if (_screenFade != null) _screenFade.alpha = 1f - Mathf.Clamp01(time / FadeTime);
            yield return null;
        }
        _busy = false;
        gameObject.SetActive(false);
        Action done = _onDone;
        _onDone = null;
        done?.Invoke();
    }

    private void ShowPanel(int index)
    {
        _index = Mathf.Clamp(index, 0, Mathf.Max(0, Count - 1));
        if (_panel != null && Count > 0) _panel.sprite = _panels[_index];

        if (_caption != null)
        {
            string english = _captions != null && _index < _captions.Length ? _captions[_index] : "";
            _caption.text = GameLanguage.Translate(english);
        }

        if (_bubbles != null)
        {
            for (int i = 0; i < _bubbles.Length; i++)
                if (_bubbles[i] != null) _bubbles[i].SetActive(i == _index);
        }

        if (_dots != null)
        {
            for (int i = 0; i < _dots.Length; i++)
            {
                if (_dots[i] == null) continue;
                bool on = i == _index;
                _dots[i].color = on ? _dotOn : _dotOff;
                float size = on ? _dotSizeOn : _dotSizeOff;
                _dots[i].rectTransform.sizeDelta = new Vector2(size, size);
            }
        }

        // en la última viñeta el botón dice "Let's dive!"
        if (_nextButton != null)
        {
            Transform label = _nextButton.transform.Find("Label");
            if (label != null)
                label.GetComponent<TMP_Text>().text = GameLanguage.Translate(_index >= Count - 1 ? "Let's dive!" : "Next");
        }
    }

    // la viñeta aparece subiendo un poco, como la tarjeta del inicio de nivel
    private IEnumerator FadePanel(float from, float to)
    {
        float time = 0f;
        while (time < FadeTime)
        {
            time += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(time / FadeTime);
            float a = Mathf.Lerp(from, to, t * t * (3f - 2f * t));
            if (_panelFade != null) _panelFade.alpha = a;
            if (_panelGroup != null) _panelGroup.anchoredPosition = new Vector2(0f, -24f * (1f - a));
            yield return null;
        }
        if (_panelFade != null) _panelFade.alpha = to;
        if (_panelGroup != null) _panelGroup.anchoredPosition = new Vector2(0f, -24f * (1f - to));
    }

    // globos y "Skip": se guarda el texto en inglés la primera vez y se traduce al idioma elegido
    private void TranslateFixedTexts()
    {
        foreach (TMP_Text text in GetComponentsInChildren<TMP_Text>(true))
        {
            if (text == _caption || text.name.StartsWith("J_Stroke_")) continue;
            if (_nextButton != null && text.transform.IsChildOf(_nextButton.transform)) continue;
            if (!_english.ContainsKey(text)) _english[text] = text.text;
            text.text = GameLanguage.Translate(_english[text]);
        }
    }

    private static CanvasGroup Fader(GameObject go)
    {
        CanvasGroup group = go.GetComponent<CanvasGroup>();
        if (group == null) group = go.AddComponent<CanvasGroup>();
        return group;
    }
}
