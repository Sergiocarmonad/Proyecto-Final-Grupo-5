using UnityEngine;

namespace Game.Reef
{
    /// <summary>
    /// Feeds CoralZone dirtiness and combined vertical bounds into all child coral renderers via MaterialPropertyBlock.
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

        private MaterialPropertyBlock _propertyBlock;
        private int _oilAmountId;
        private int _boundsMinYId;
        private int _boundsMaxYId;
        private float _boundsMinY;
        private float _boundsMaxY;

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
            _coralZone.CoralDirtyingStarted += HandleZoneStateEvent;
            _coralZone.Cleaned += HandleZoneStateEvent;
            ApplyOilAmount(_coralZone.IsClean ? 0f : _coralZone.Dirtiness);
        }

        private void OnDisable()
        {
            if (_coralZone == null)
            {
                return;
            }

            _coralZone.DirtinessChanged -= HandleDirtinessChanged;
            _coralZone.CoralDirtyingStarted -= HandleZoneStateEvent;
            _coralZone.Cleaned -= HandleZoneStateEvent;
        }

        private void HandleDirtinessChanged(float dirtiness)
        {
            ApplyOilAmount(_coralZone != null && _coralZone.IsClean ? 0f : dirtiness);
        }

        private void HandleZoneStateEvent(CoralZone _)
        {
            if (_coralZone == null)
            {
                return;
            }

            ApplyOilAmount(_coralZone.IsClean ? 0f : _coralZone.Dirtiness);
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
