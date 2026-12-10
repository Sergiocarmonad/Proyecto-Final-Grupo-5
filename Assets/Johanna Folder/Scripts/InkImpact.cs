using Game.Reef;
using UnityEngine;
using UnityEngine.UI;

// temblor de tinta
public class InkImpact : MonoBehaviour
{
    [SerializeField] private ScreenInkController _screenInk;
    [SerializeField] private RectTransform[] _splats;
    [SerializeField] private float _duration = 0.5f;
    [SerializeField] private float _shake = 14f;

    [Header("Oscuridad")]
    [SerializeField, Range(0f, 1f)] private float _splatDarkness = 0.95f; // manchas al 95%
    [SerializeField] private float _fullInkAt = 0.35f;                  // con un golpe de tinta ya quedan al máximo

    private Vector2[] _startPositions;
    private float _timer = 10f;
    private CanvasGroup _group;
    private Image[] _splatImages;
    private Image _vignette;
    private float _shown;

    private void Start()
    {
        _startPositions = new Vector2[_splats.Length];
        _splatImages = new Image[_splats.Length];
        for (int i = 0; i < _splats.Length; i++)
        {
            _startPositions[i] = _splats[i].anchoredPosition;
            _splatImages[i] = _splats[i].GetComponent<Image>();
        }

        if (_splats.Length > 0)
        {
            // la tinta empieza apagada, por eso se busca incluyendo objetos inactivos
            _group = _splats[0].GetComponentInParent<CanvasGroup>(true);
            Transform vignette = _splats[0].parent.Find("J_InkVignette");
            if (vignette != null) _vignette = vignette.GetComponent<Image>();
        }
    }

    // Antes las manchas se veían tan transparentes como la cantidad de tinta (un golpe = 35%).
    // Ahora con un golpe ya quedan al 95% y se van aclarando mientras se limpian con el spray.
    // El borde rojo sigue igual que antes (según la cantidad de tinta).
    private void LateUpdate()
    {
        if (_splatImages == null) return;

        _shown = Mathf.MoveTowards(_shown, _screenInk.InkLevel, Time.unscaledDeltaTime * 3f);
        if (_shown <= 0f) return;

        if (_group != null) _group.alpha = 1f;
        float splat = Perceived(_splatDarkness * Mathf.Clamp01(_shown / _fullInkAt));
        foreach (Image image in _splatImages)
        {
            if (image == null) continue;
            Color c = image.color;
            c.a = splat;
            image.color = c;
        }

        if (_vignette != null)
        {
            Color c = _vignette.color;
            c.a = _shown;
            _vignette.color = c;
        }
    }

    // El proyecto usa espacio de color lineal: ahí la transparencia de la UI se ve más clara que en Figma.
    // Esto corrige el valor para que el 95% se vea como un 95% de verdad.
    private static float Perceived(float opacity)
    {
        if (QualitySettings.activeColorSpace != ColorSpace.Linear) return opacity;
        return 1f - Mathf.Pow(1f - Mathf.Clamp01(opacity), 2.2f);
    }

    private void OnEnable()
    {
        _screenInk.InkSplashed += HandleInkSplashed;
    }

    private void OnDisable()
    {
        _screenInk.InkSplashed -= HandleInkSplashed;
    }

    private void HandleInkSplashed()
    {
        _timer = 0f;
    }

    private void Update()
    {
        if (_timer > _duration) return;

        _timer += Time.unscaledDeltaTime;
        float strength = 1f - _timer / _duration;
        if (strength < 0f) strength = 0f;

        // efecto gelatina
        float scale = 1f + Mathf.Sin(_timer * 40f) * 0.15f * strength;

        for (int i = 0; i < _splats.Length; i++)
        {
            _splats[i].anchoredPosition = _startPositions[i] + Random.insideUnitCircle * _shake * strength;
            _splats[i].localScale = new Vector3(scale, scale, 1f);
        }
    }
}
