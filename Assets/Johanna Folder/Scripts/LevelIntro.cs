using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// pantalla de inicio de nivel: qué hay de nuevo, qué hacer y cuánto dura.
// Sale al empezar cada nivel (después de Level Complete y después del tutorial), con el juego quieto.
// El nivel arranca cuando se presiona "Let's go!" (o Enter / Espacio), con una transición de burbujas en medio.
public class LevelIntro : MonoBehaviour
{
    [Header("Textos por nivel (en inglés; se traducen solos)")]
    [SerializeField] private string[] _headlines =
    {
        "Trash is falling!",
        "Oil is falling on the corals!",
        "Lionfish are coming!",
        "The octopus is coming!"
    };
    [SerializeField] private string[] _descriptions =
    {
        "Collect it before it hits the reef.",
        "Clean them with the Spray before they get too dirty.",
        "They hurt the coral. Catch them with the Harpoon.",
        "Hit it 3 times with the Harpoon and spray away its ink."
    };
    [SerializeField] private Sprite[] _icons;
    [SerializeField] private Sprite[] _platesEnglish; // placas "LEVEL N" en Matcha
    [SerializeField] private Sprite[] _platesSpanish; // placas "NIVEL N"

    [Header("UI")]
    [SerializeField] private RectTransform _plateGroup;
    [SerializeField] private RectTransform _cardGroup;
    [SerializeField] private RectTransform _goGroup;
    [SerializeField] private Image _plate;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _headline;
    [SerializeField] private TMP_Text _description;
    [SerializeField] private RectTransform _clock;
    [SerializeField] private TMP_Text _time;
    [SerializeField] private Button _goButton;
    [SerializeField] private Button _goIcon;

    [Header("Transición")]
    [Tooltip("Burbuja de Eli; si queda vacío el nivel arranca sin transición")]
    [SerializeField] private Sprite _bubble;

    // medidas de la tarjeta (coordenadas de Figma, 1920x1080)
    const float CardTop = 400f, CardHeight = 360f, Gap = 14f, TimeGap = 8f, TimeHeight = 44f;

    private Action _onGo;
    private bool _waiting;
    private BubbleTransition _transition;
    private CanvasGroup _fade;

    private void Awake()
    {
        if (_goButton != null) _goButton.onClick.AddListener(Go);
        if (_goIcon != null) _goIcon.onClick.AddListener(Go);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (_waiting && keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
        {
            Go();
        }
    }

    public void Play(int level, float seconds, Action onGo)
    {
        _onGo = onGo;
        _waiting = false;
        int i = Mathf.Max(0, level - 1);

        bool spanish = GameLanguage.Current == GameLanguageId.Spanish;
        Sprite plate = Pick(spanish ? _platesSpanish : _platesEnglish, i);
        if (plate == null) plate = Pick(_platesEnglish, i);
        if (_plate != null) _plate.sprite = plate;
        if (_icon != null) _icon.sprite = Pick(_icons, i);

        SetText(_headline, Pick(_headlines, i));
        SetText(_description, Pick(_descriptions, i));
        SetText(_time, "Protect the reef for " + FormatTime(seconds));
        if (_goButton != null)
        {
            Transform label = _goButton.transform.Find("Label");
            if (label != null) SetText(label.GetComponent<TMP_Text>(), "Let's go!");
        }

        // la transición se prepara desde ya para que no se trabe al darle continuar
        if (_bubble != null && _transition == null) _transition = BubbleTransition.Create(_bubble);
        if (_fade == null) _fade = GetComponent<CanvasGroup>();
        if (_fade == null) _fade = gameObject.AddComponent<CanvasGroup>();
        _fade.alpha = 1f;
        _fade.blocksRaycasts = true;

        gameObject.SetActive(true);
        Layout();
        StopAllCoroutines();
        StartCoroutine(Animate());
    }

    private void Go()
    {
        if (!_waiting) return;
        _waiting = false;
        Action go = _onGo;
        _onGo = null;
        // la pantalla sigue a la vista mientras suben las burbujas, se desvanece cuando la pared va por la mitad
        // y termina de irse cuando las ultimas van casi arriba; ahi arranca el nivel
        if (_transition != null)
        {
            _transition.Play(null);
            StartCoroutine(FadeThenGo(_transition.CoverTime, _transition.Duration, go));
        }
        else go?.Invoke();
    }

    private IEnumerator FadeThenGo(float cover, float duration, Action go)
    {
        if (_fade != null) _fade.blocksRaycasts = false;
        float from = cover - 0.1f;
        float to = Mathf.Max(from + 0.2f, duration * 0.82f);
        float time = 0f;
        while (time < to)
        {
            time += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            float t = Mathf.Clamp01((time - from) / (to - from));
            if (_fade != null) _fade.alpha = 1f - t * t * (3f - 2f * t);
            yield return null;
        }
        if (_fade != null) _fade.alpha = 0f;
        go?.Invoke();
    }

    // el bloque de texto queda centrado en la tarjeta, crezca a una o dos líneas
    private void Layout()
    {
        float headline = Preferred(_headline);
        float description = Preferred(_description);
        float total = headline + Gap + description + TimeGap + TimeHeight;
        float y = CardTop + (CardHeight - total) * 0.5f;

        SetTop(_headline, y, headline);
        y += headline + Gap;
        SetTop(_description, y, description);
        y += description + TimeGap;
        SetTop(_clock, y, TimeHeight);
        SetTop(_time, y, TimeHeight);
    }

    private IEnumerator Animate()
    {
        CanvasGroup plate = Group(_plateGroup), card = Group(_cardGroup), go = Group(_goGroup);
        SetAlpha(plate, 0f); SetAlpha(card, 0f); SetAlpha(go, 0f);
        if (go != null) go.interactable = false;

        float time = 0f;
        while (time < 1.1f)
        {
            time += Time.unscaledDeltaTime;

            // la placa cae desde arriba con un rebote
            float p = Mathf.Clamp01(time / 0.5f);
            Offset(_plateGroup, 260f * (1f - BackOut(p)));
            SetAlpha(plate, Mathf.Clamp01(p * 3f));

            // la tarjeta sube un poco mientras aparece
            float c = Mathf.Clamp01((time - 0.25f) / 0.4f);
            Offset(_cardGroup, -60f * (1f - EaseOut(c)));
            SetAlpha(card, c);

            // y al final el botón
            float g = Mathf.Clamp01((time - 0.7f) / 0.3f);
            SetAlpha(go, g);
            yield return null;
        }

        Offset(_plateGroup, 0f);
        Offset(_cardGroup, 0f);
        SetAlpha(plate, 1f); SetAlpha(card, 1f); SetAlpha(go, 1f);
        if (go != null) go.interactable = true;
        _waiting = true;
    }

    // ------------------------------------------------------------------ ayudas
    private static T Pick<T>(T[] items, int index) where T : class
    {
        if (items == null || items.Length == 0) return null;
        return items[Mathf.Clamp(index, 0, items.Length - 1)];
    }

    private static void SetText(TMP_Text text, string english)
    {
        if (text != null) text.text = GameLanguage.Translate(english);
    }

    private static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.RoundToInt(seconds));
        return (total / 60) + ":" + (total % 60).ToString("00");
    }

    private static float Preferred(TMP_Text text)
    {
        if (text == null) return 0f;
        return text.GetPreferredValues(text.text, text.rectTransform.sizeDelta.x, 0f).y;
    }

    private static void SetTop(TMP_Text text, float top, float height)
    {
        if (text != null) SetTop(text.rectTransform, top, height);
    }

    private static void SetTop(RectTransform rt, float top, float height)
    {
        if (rt == null) return;
        rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -top);
        rt.sizeDelta = new Vector2(rt.sizeDelta.x, height);
    }

    private static CanvasGroup Group(RectTransform rt)
    {
        return rt != null ? rt.GetComponent<CanvasGroup>() : null;
    }

    private static void SetAlpha(CanvasGroup group, float alpha)
    {
        if (group != null) group.alpha = alpha;
    }

    private static void Offset(RectTransform rt, float y)
    {
        if (rt != null) rt.anchoredPosition = new Vector2(0f, y);
    }

    private static float EaseOut(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }

    private static float BackOut(float t)
    {
        const float s = 1.7f;
        t -= 1f;
        return t * t * ((s + 1f) * t + s) + 1f;
    }
}
