using Game.Reef;
using UnityEngine;

// temblor de tinta
public class JohannaInkImpact : MonoBehaviour
{
    [SerializeField] private ScreenInkController _screenInk;
    [SerializeField] private RectTransform[] _splats;
    [SerializeField] private float _duration = 0.5f;
    [SerializeField] private float _shake = 14f;

    private Vector2[] _startPositions;
    private float _timer = 10f;

    private void Start()
    {
        _startPositions = new Vector2[_splats.Length];
        for (int i = 0; i < _splats.Length; i++)
        {
            _startPositions[i] = _splats[i].anchoredPosition;
        }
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
