using Game.Weapons;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Aims and drives the water spray ParticleSystem exclusively on the active WaterGun first-person model.
    /// </summary>
    public sealed class WaterGunSprayPresenter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonWeaponView _weaponView;
        [SerializeField] private CleanWeapon _cleanWeapon;
        [SerializeField] private WeaponWheelController _wheelController;

        [Header("Spray Behavior")]
        [SerializeField, Min(0.01f)] private float _sprayStopDelay = 0.2f;
        [SerializeField] private bool _aimParticlesAtTarget = true;
        [SerializeField] private bool _onlyPlayWhenHitCleanable;

        private ParticleSystem _activeParticles;
        private Transform _particleTransform;
        private bool _isWaterGunActive;
        private float _stopTimer;

        private void OnEnable()
        {
            if (_weaponView != null)
            {
                _weaponView.ActiveModelChanged += HandleActiveModelChanged;
            }

            if (_cleanWeapon != null)
            {
                _cleanWeapon.SprayFired += HandleSprayFired;
                _cleanWeapon.EmptyTriggered += HandleEmptyTriggered;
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

        private void Update()
        {
            if (_activeParticles == null || !_activeParticles.isPlaying)
            {
                return;
            }

            _stopTimer -= Time.deltaTime;
            if (_stopTimer <= 0f)
            {
                _activeParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void OnDisable()
        {
            StopSprayImmediate();

            if (_weaponView != null)
            {
                _weaponView.ActiveModelChanged -= HandleActiveModelChanged;
            }

            if (_cleanWeapon != null)
            {
                _cleanWeapon.SprayFired -= HandleSprayFired;
                _cleanWeapon.EmptyTriggered -= HandleEmptyTriggered;
            }

            if (_wheelController != null)
            {
                _wheelController.WheelOpened -= HandleWheelOpened;
            }

            ClearCachedModel();
        }

        private void SyncCurrentModel()
        {
            if (_weaponView == null || _cleanWeapon == null)
            {
                ClearCachedModel();
                return;
            }

            if (_cleanWeapon.IsActive && _weaponView.CurrentModel != null)
            {
                HandleActiveModelChanged(_cleanWeapon, _weaponView.CurrentModel);
            }
            else
            {
                ClearCachedModel();
            }
        }

        private void HandleActiveModelChanged(IWeapon weapon, GameObject modelInstance)
        {
            StopSprayImmediate();

            if (!ReferenceEquals(weapon, _cleanWeapon) || modelInstance == null)
            {
                ClearCachedModel();
                return;
            }

            _isWaterGunActive = true;
            Transform muzzle = _weaponView != null ? _weaponView.CurrentMuzzle : null;

            _activeParticles = muzzle != null
                ? muzzle.GetComponentInChildren<ParticleSystem>(true)
                : null;

            if (_activeParticles == null)
            {
                _activeParticles = modelInstance.GetComponentInChildren<ParticleSystem>(true);
            }

            _particleTransform = _activeParticles != null ? _activeParticles.transform : muzzle;
        }

        private void HandleSprayFired(Ray _, Vector3 targetPoint, bool hitCleanable)
        {
            if (!_isWaterGunActive || _activeParticles == null)
            {
                return;
            }

            if (_onlyPlayWhenHitCleanable && !hitCleanable)
            {
                return;
            }

            if (_aimParticlesAtTarget && _particleTransform != null)
            {
                Vector3 direction = targetPoint - _particleTransform.position;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    _particleTransform.rotation = Quaternion.LookRotation(direction);
                }
            }

            _stopTimer = _sprayStopDelay;
            if (!_activeParticles.isPlaying)
            {
                _activeParticles.Play(true);
            }
        }

        private void HandleEmptyTriggered()
        {
            StopSprayImmediate();
        }

        private void HandleWheelOpened()
        {
            StopSprayImmediate();
        }

        private void StopSprayImmediate()
        {
            _stopTimer = 0f;
            if (_activeParticles != null)
            {
                _activeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void ClearCachedModel()
        {
            _isWaterGunActive = false;
            _activeParticles = null;
            _particleTransform = null;
        }
    }
}
