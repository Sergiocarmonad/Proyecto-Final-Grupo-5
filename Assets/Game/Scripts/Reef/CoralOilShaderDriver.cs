using UnityEngine;

namespace Game.Reef
{
    /// <summary>
    /// Feeds CoralZone dirtiness and combined vertical bounds into all child coral renderers via MaterialPropertyBlock.
    /// The visible oil amount is delayed and smoothed so it syncs with falling oil particles.
    /// </summary>
    public sealed class CoralOilShaderDriver : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CoralZone _coralZone;
        [SerializeField] private Renderer[] _targetRenderers;

        [Header("Shader Properties")]
        [SerializeField] private string _oilAmountProperty = "_OilAmount";
        [SerializeField] private string _boundsMinYProperty = "_CoralBoundsMinY";
        [SerializeField] private string _boundsMaxYProperty = "_CoralBoundsMaxY";

        [Header("Visual Timing")]
        [SerializeField, Min(0f)] private float _revealDelay = 0.7f;
        [SerializeField, Min(0.01f)] private float _riseSpeed = 0.6f;

        private MaterialPropertyBlock _propertyBlock;
        private int _oilAmountId;
        private int _boundsMinYId;
        private int _boundsMaxYId;
        private float _boundsMinY;
        private float _boundsMaxY;

        private float _targetAmount;
        private float _shownAmount;
        private float _delayTimer;

        private void Awake()
        {
            if (_coralZone == null)
            {
                _coralZone = GetComponent<CoralZone>();
            }

            if (_targetRenderers == null || _targetRenderers.Length == 0)
            {
                _targetRenderers = GetComponentsInChildren<MeshRenderer>(true);
            }

            _propertyBlock = new MaterialPropertyBlock();
            CachePropertyIds();
            CacheVerticalBounds();
        }

        private void OnEnable()
        {
            if (_coralZone == null)
            {
                return;
            }

            _coralZone.DirtinessChanged += HandleDirtinessChanged;
            _coralZone.CoralDirtyingStarted += HandleDirtyingStarted;
            _coralZone.Cleaned += HandleCleaned;

            _targetAmount = _coralZone.IsClean ? 0f : Mathf.Clamp01(_coralZone.Dirtiness);
            _shownAmount = _targetAmount;
            _delayTimer = 0f;
            ApplyOilAmount(_shownAmount);
        }

        private void OnDisable()
        {
            if (_coralZone == null)
            {
                return;
            }

            _coralZone.DirtinessChanged -= HandleDirtinessChanged;
            _coralZone.CoralDirtyingStarted -= HandleDirtyingStarted;
            _coralZone.Cleaned -= HandleCleaned;
        }

        private void Update()
        {
            if (Mathf.Approximately(_shownAmount, _targetAmount))
            {
                return;
            }

            if (_targetAmount < _shownAmount)
            {
                // Cleaning: remove the oil immediately, no smoothing.
                _shownAmount = _targetAmount;
                ApplyOilAmount(_shownAmount);
                return;
            }

            if (_delayTimer > 0f)
            {
                _delayTimer -= Time.deltaTime;
                return;
            }

            _shownAmount = Mathf.MoveTowards(_shownAmount, _targetAmount, _riseSpeed * Time.deltaTime);
            ApplyOilAmount(_shownAmount);
        }

        private void HandleDirtinessChanged(float dirtiness)
        {
            _targetAmount = _coralZone != null && _coralZone.IsClean ? 0f : Mathf.Clamp01(dirtiness);
        }

        private void HandleDirtyingStarted(CoralZone _)
        {
            // Wait for the drops to arrive before the coral starts getting dark.
            _delayTimer = _revealDelay;
            _targetAmount = _coralZone != null ? Mathf.Clamp01(_coralZone.Dirtiness) : 0f;
        }

        private void HandleCleaned(CoralZone _)
        {
            // When cleaned, the oil disappears immediately.
            _targetAmount = 0f;
            _shownAmount = 0f;
            _delayTimer = 0f;
            ApplyOilAmount(0f);
        }

        private void ApplyOilAmount(float normalizedAmount)
        {
            if (_targetRenderers == null || _propertyBlock == null)
            {
                return;
            }

            float clamped = Mathf.Clamp01(normalizedAmount);
            for (int i = 0; i < _targetRenderers.Length; i++)
            {
                Renderer target = _targetRenderers[i];
                if (target == null)
                {
                    continue;
                }

                target.GetPropertyBlock(_propertyBlock);
                if (_oilAmountId != 0)
                {
                    _propertyBlock.SetFloat(_oilAmountId, clamped);
                }

                if (_boundsMinYId != 0)
                {
                    _propertyBlock.SetFloat(_boundsMinYId, _boundsMinY);
                }

                if (_boundsMaxYId != 0)
                {
                    _propertyBlock.SetFloat(_boundsMaxYId, _boundsMaxY);
                }

                target.SetPropertyBlock(_propertyBlock);
            }
        }

        private void CachePropertyIds()
        {
            _oilAmountId = string.IsNullOrWhiteSpace(_oilAmountProperty)
                ? 0
                : Shader.PropertyToID(_oilAmountProperty);
            _boundsMinYId = string.IsNullOrWhiteSpace(_boundsMinYProperty)
                ? 0
                : Shader.PropertyToID(_boundsMinYProperty);
            _boundsMaxYId = string.IsNullOrWhiteSpace(_boundsMaxYProperty)
                ? 0
                : Shader.PropertyToID(_boundsMaxYProperty);
        }

        private void CacheVerticalBounds()
        {
            bool hasBounds = false;
            Bounds combined = default;

            if (_targetRenderers != null)
            {
                for (int i = 0; i < _targetRenderers.Length; i++)
                {
                    Renderer target = _targetRenderers[i];
                    if (target == null)
                    {
                        continue;
                    }

                    if (!hasBounds)
                    {
                        combined = target.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        combined.Encapsulate(target.bounds);
                    }
                }
            }

            if (hasBounds)
            {
                _boundsMinY = combined.min.y;
                _boundsMaxY = Mathf.Max(combined.min.y + 0.001f, combined.max.y);
            }
            else
            {
                _boundsMinY = transform.position.y;
                _boundsMaxY = transform.position.y + 1f;
            }
        }
    }
}