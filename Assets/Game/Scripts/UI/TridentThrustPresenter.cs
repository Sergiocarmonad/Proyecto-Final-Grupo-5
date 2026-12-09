using System;
using System.Collections;
using Game.Weapons;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Animates a forward lunge and return thrust on the active trident model when CollectWeapon fires.
    /// </summary>
    public sealed class TridentThrustPresenter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonWeaponView _weaponView;
        [SerializeField] private CollectWeapon _collectWeapon;
        [SerializeField] private WeaponWheelController _wheelController;

        [Header("Thrust Direction & Distances")]
        [SerializeField] private bool _alignThrustToAimRay = true;
        [SerializeField, Min(0.1f)] private float _aimConvergenceDistance = 10f;
        [SerializeField] private Vector3 _thrustLocalDirection = Vector3.forward;
        [SerializeField, Min(0f)] private float _anticipationDistance = 0.06f;
        [SerializeField, Min(0.01f)] private float _thrustDistance = 0.75f;
        [SerializeField] private float _thrustRollDegrees = -12f;

        [Header("Timings & Curves")]
        [SerializeField, Min(0f)] private float _anticipationDuration = 0.035f;
        [SerializeField, Min(0.01f)] private float _thrustDuration = 0.075f;
        [SerializeField, Min(0.01f)] private float _returnDuration = 0.16f;
        [SerializeField] private AnimationCurve _thrustCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [SerializeField] private AnimationCurve _returnCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        /// <summary>
        /// Raised when the forward thrust motion begins.
        /// </summary>
        public event Action ThrustStarted;

        /// <summary>
        /// Raised when the trident reaches maximum forward extension.
        /// </summary>
        public event Action ThrustPeakReached;

        /// <summary>
        /// Raised when the trident finishes returning to its rest pose.
        /// </summary>
        public event Action ThrustFinished;

        private Transform _tridentTransform;
        private GameObject _cachedRestModel;
        private Vector3 _restLocalPosition;
        private Quaternion _restLocalRotation = Quaternion.identity;
        private ParticleSystem _thrustParticles;
        private TrailRenderer[] _trails;
        private Coroutine _thrustCoroutine;
        private bool _isTridentActive;

        private void OnEnable()
        {
            if (_weaponView != null)
            {
                _weaponView.ActiveModelChanged += HandleActiveModelChanged;
            }

            if (_collectWeapon != null)
            {
                _collectWeapon.UseExecuted += HandleUseExecuted;
            }

            if (_wheelController != null)
            {
                _wheelController.WheelOpened += HandleWheelOpened;
            }

            SyncCurrentModel();
        }

        private void Start()
        {
            SyncCurrentModel();
        }

        private void OnDisable()
        {
            StopAndResetImmediate();

            if (_weaponView != null)
            {
                _weaponView.ActiveModelChanged -= HandleActiveModelChanged;
            }

            if (_collectWeapon != null)
            {
                _collectWeapon.UseExecuted -= HandleUseExecuted;
            }

            if (_wheelController != null)
            {
                _wheelController.WheelOpened -= HandleWheelOpened;
            }

            ClearModelCache();
        }

        private void SyncCurrentModel()
        {
            if (_weaponView == null || _collectWeapon == null)
            {
                ClearModelCache();
                return;
            }

            if (_collectWeapon.IsActive && _weaponView.CurrentModel != null)
            {
                HandleActiveModelChanged(_collectWeapon, _weaponView.CurrentModel);
            }
            else
            {
                StopAndResetImmediate();
                ClearModelCache();
            }
        }

        private void HandleActiveModelChanged(IWeapon weapon, GameObject modelInstance)
        {
            StopAndResetImmediate();

            if (!ReferenceEquals(weapon, _collectWeapon) || modelInstance == null)
            {
                ClearModelCache();
                return;
            }

            _isTridentActive = true;
            _tridentTransform = modelInstance.transform;

            if (!ReferenceEquals(_cachedRestModel, modelInstance))
            {
                _cachedRestModel = modelInstance;
                _restLocalPosition = _tridentTransform.localPosition;
                _restLocalRotation = _tridentTransform.localRotation;
            }

            Transform muzzle = _weaponView != null ? _weaponView.CurrentMuzzle : null;
            _thrustParticles = muzzle != null
                ? muzzle.GetComponentInChildren<ParticleSystem>(true)
                : null;

            if (_thrustParticles == null)
            {
                _thrustParticles = modelInstance.GetComponentInChildren<ParticleSystem>(true);
            }

            _trails = modelInstance.GetComponentsInChildren<TrailRenderer>(true);
            SetTrailsEmitting(emitting: false, clearTrails: true);
        }

        private void HandleUseExecuted(Ray aimRay)
        {
            if (!_isTridentActive || _tridentTransform == null)
            {
                return;
            }

            StopAndResetImmediate();
            _thrustCoroutine = StartCoroutine(PlayThrustRoutine(aimRay));
        }

        private void HandleWheelOpened()
        {
            StopAndResetImmediate();
        }

        private IEnumerator PlayThrustRoutine(Ray aimRay)
        {
            Vector3 localDirection = ResolveLocalThrustDirection(aimRay);
            Vector3 startPosition = _restLocalPosition;

            if (_anticipationDuration > 0f && _anticipationDistance > 0f)
            {
                Vector3 anticipationPosition = _restLocalPosition - localDirection * _anticipationDistance;
                float elapsed = 0f;

                while (elapsed < _anticipationDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / _anticipationDuration);
                    _tridentTransform.localPosition = Vector3.LerpUnclamped(startPosition, anticipationPosition, t);
                    yield return null;
                }

                startPosition = anticipationPosition;
            }

            Vector3 peakPosition = _restLocalPosition + localDirection * _thrustDistance;
            Quaternion peakRotation = _restLocalRotation * Quaternion.AngleAxis(_thrustRollDegrees, Vector3.forward);

            SetTrailsEmitting(emitting: true, clearTrails: true);
            if (_thrustParticles != null)
            {
                _thrustParticles.Play(true);
            }

            ThrustStarted?.Invoke();

            float thrustElapsed = 0f;
            while (thrustElapsed < _thrustDuration)
            {
                thrustElapsed += Time.deltaTime;
                float normalized = Mathf.Clamp01(thrustElapsed / _thrustDuration);
                float eased = _thrustCurve != null ? _thrustCurve.Evaluate(normalized) : normalized;

                _tridentTransform.localPosition = Vector3.LerpUnclamped(startPosition, peakPosition, eased);
                _tridentTransform.localRotation = Quaternion.SlerpUnclamped(_restLocalRotation, peakRotation, eased);
                yield return null;
            }

            _tridentTransform.localPosition = peakPosition;
            _tridentTransform.localRotation = peakRotation;
            SetTrailsEmitting(emitting: false, clearTrails: false);
            ThrustPeakReached?.Invoke();

            float returnElapsed = 0f;
            while (returnElapsed < _returnDuration)
            {
                returnElapsed += Time.deltaTime;
                float normalized = Mathf.Clamp01(returnElapsed / _returnDuration);
                float eased = _returnCurve != null ? _returnCurve.Evaluate(normalized) : normalized;

                _tridentTransform.localPosition = Vector3.LerpUnclamped(peakPosition, _restLocalPosition, eased);
                _tridentTransform.localRotation = Quaternion.SlerpUnclamped(peakRotation, _restLocalRotation, eased);
                yield return null;
            }

            _tridentTransform.localPosition = _restLocalPosition;
            _tridentTransform.localRotation = _restLocalRotation;
            _thrustCoroutine = null;
            ThrustFinished?.Invoke();
        }

        private Vector3 ResolveLocalThrustDirection(Ray aimRay)
        {
            if (_alignThrustToAimRay && _tridentTransform != null && _tridentTransform.parent != null && aimRay.direction.sqrMagnitude > 0.0001f)
            {
                Vector3 targetPoint = aimRay.GetPoint(_aimConvergenceDistance);
                Vector3 worldDirection = targetPoint - _tridentTransform.position;
                if (worldDirection.sqrMagnitude > 0.0001f)
                {
                    Vector3 socketDirection = _tridentTransform.parent.InverseTransformDirection(worldDirection.normalized);
                    if (socketDirection.sqrMagnitude > 0.0001f)
                    {
                        return socketDirection.normalized;
                    }
                }
            }

            Vector3 fallback = _thrustLocalDirection.sqrMagnitude > 0.0001f
                ? _thrustLocalDirection.normalized
                : Vector3.forward;

            return _restLocalRotation * fallback;
        }

        private void StopAndResetImmediate()
        {
            if (_thrustCoroutine != null)
            {
                StopCoroutine(_thrustCoroutine);
                _thrustCoroutine = null;
            }

            if (_tridentTransform != null && ReferenceEquals(_tridentTransform.gameObject, _cachedRestModel))
            {
                _tridentTransform.localPosition = _restLocalPosition;
                _tridentTransform.localRotation = _restLocalRotation;
            }

            SetTrailsEmitting(emitting: false, clearTrails: true);

            if (_thrustParticles != null)
            {
                _thrustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void SetTrailsEmitting(bool emitting, bool clearTrails)
        {
            if (_trails == null)
            {
                return;
            }

            for (int i = 0; i < _trails.Length; i++)
            {
                TrailRenderer trail = _trails[i];
                if (trail == null)
                {
                    continue;
                }

                if (clearTrails)
                {
                    trail.Clear();
                }

                trail.emitting = emitting;
            }
        }

        private void ClearModelCache()
        {
            _isTridentActive = false;
            _tridentTransform = null;
            _thrustParticles = null;
            _trails = null;
        }
    }
}
