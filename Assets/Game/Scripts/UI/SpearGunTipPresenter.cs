using System.Collections.Generic;
using Game.Weapons;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Animates world-space spear tip projectiles on HuntingWeapon shots and hides the chamber tip when out of ammo or reloading.
    /// </summary>
    public sealed class SpearGunTipPresenter : MonoBehaviour
    {
        private sealed class FlyingProjectile
        {
            public GameObject Root;
            public Transform Transform;
            public TrailRenderer[] Trails;
            public Vector3 TargetPoint;
            public float RemainingLifetime;
        }

        [Header("References")]
        [SerializeField] private FirstPersonWeaponView _weaponView;
        [SerializeField] private HuntingWeapon _huntingWeapon;
        [SerializeField] private Transform _projectileContainer;

        [Header("Tip Lookup & Optional Prefab")]
        [SerializeField] private string _tipChildName = "spitze";
        [SerializeField] private bool _matchPartialChildName = true;
        [SerializeField] private GameObject _projectileTipPrefab;
        [SerializeField] private bool _useMuzzleAsOrigin;

        [Header("Flight & Chamber Timing")]
        [SerializeField, Min(1)] private int _poolSize = 6;
        [SerializeField, Min(0.1f)] private float _projectileSpeed = 35f;
        [SerializeField, Min(0.01f)] private float _arrivalDistance = 0.25f;
        [SerializeField, Min(0.05f)] private float _maxFlightLifetime = 2f;
        [SerializeField, Min(0f)] private float _chamberHideDuration = 0.2f;
        [SerializeField] private Vector3 _projectileRotationOffset;

        private readonly Stack<FlyingProjectile> _projectilePool = new Stack<FlyingProjectile>();
        private readonly List<FlyingProjectile> _activeProjectiles = new List<FlyingProjectile>();
        private readonly List<FlyingProjectile> _allCreatedProjectiles = new List<FlyingProjectile>();

        private Transform _chamberTipTransform;
        private bool _isSpearGunActive;
        private bool _poolInitialized;
        private float _chamberHideTimer;

        private void OnEnable()
        {
            if (_weaponView != null)
            {
                _weaponView.ActiveModelChanged += HandleActiveModelChanged;
            }

            if (_huntingWeapon != null)
            {
                _huntingWeapon.SpearShotFired += HandleSpearShotFired;
                _huntingWeapon.AmmoChanged += HandleAmmoChanged;
                _huntingWeapon.ReloadStarted += HandleReloadStarted;
                _huntingWeapon.ReloadFinished += HandleReloadFinished;
            }

            SyncCurrentModel();
        }

        private void Start()
        {
            SyncCurrentModel();
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            UpdateActiveProjectiles(deltaTime);

            if (_chamberHideTimer > 0f)
            {
                _chamberHideTimer = Mathf.Max(0f, _chamberHideTimer - deltaTime);
                if (_chamberHideTimer <= 0f)
                {
                    RefreshChamberTipVisibility();
                }
            }
        }

        private void OnDisable()
        {
            if (_weaponView != null)
            {
                _weaponView.ActiveModelChanged -= HandleActiveModelChanged;
            }

            if (_huntingWeapon != null)
            {
                _huntingWeapon.SpearShotFired -= HandleSpearShotFired;
                _huntingWeapon.AmmoChanged -= HandleAmmoChanged;
                _huntingWeapon.ReloadStarted -= HandleReloadStarted;
                _huntingWeapon.ReloadFinished -= HandleReloadFinished;
            }

            ReturnAllActiveProjectilesToPool();
            _chamberHideTimer = 0f;
            _isSpearGunActive = false;
            _chamberTipTransform = null;
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _allCreatedProjectiles.Count; i++)
            {
                FlyingProjectile projectile = _allCreatedProjectiles[i];
                if (projectile != null && projectile.Root != null)
                {
                    Destroy(projectile.Root);
                }
            }

            _allCreatedProjectiles.Clear();
            _projectilePool.Clear();
            _activeProjectiles.Clear();
        }

        private void SyncCurrentModel()
        {
            if (_weaponView == null || _huntingWeapon == null)
            {
                _isSpearGunActive = false;
                _chamberTipTransform = null;
                return;
            }

            if (_huntingWeapon.IsActive && _weaponView.CurrentModel != null)
            {
                HandleActiveModelChanged(_huntingWeapon, _weaponView.CurrentModel);
            }
            else
            {
                _isSpearGunActive = false;
                _chamberTipTransform = null;
            }
        }

        private void HandleActiveModelChanged(IWeapon weapon, GameObject modelInstance)
        {
            if (!ReferenceEquals(weapon, _huntingWeapon) || modelInstance == null)
            {
                _isSpearGunActive = false;
                _chamberTipTransform = null;
                _chamberHideTimer = 0f;
                return;
            }

            _isSpearGunActive = true;
            _chamberTipTransform = FindTipChild(modelInstance.transform, _tipChildName, _matchPartialChildName);
            EnsureProjectilePoolInitialized(_chamberTipTransform);
            RefreshChamberTipVisibility();
        }

        private void HandleSpearShotFired(Ray _, Vector3 targetPoint, bool __)
        {
            if (!_isSpearGunActive)
            {
                return;
            }

            LaunchProjectile(targetPoint);

            if (_chamberHideDuration > 0f)
            {
                _chamberHideTimer = _chamberHideDuration;
            }

            RefreshChamberTipVisibility();
        }

        private void HandleAmmoChanged(int currentAmmo, int _)
        {
            if (currentAmmo <= 0)
            {
                _chamberHideTimer = 0f;
            }

            RefreshChamberTipVisibility();
        }

        private void HandleReloadStarted(float _)
        {
            _chamberHideTimer = 0f;
            RefreshChamberTipVisibility();
        }

        private void HandleReloadFinished()
        {
            _chamberHideTimer = 0f;
            RefreshChamberTipVisibility();
        }

        private void RefreshChamberTipVisibility()
        {
            if (_chamberTipTransform == null || _huntingWeapon == null)
            {
                return;
            }

            bool hasAmmo = !_huntingWeapon.UsesAmmo || _huntingWeapon.CurrentAmmo > 0;
            bool shouldShow = _isSpearGunActive && hasAmmo && !_huntingWeapon.IsReloading && _chamberHideTimer <= 0f;

            if (_chamberTipTransform.gameObject.activeSelf != shouldShow)
            {
                _chamberTipTransform.gameObject.SetActive(shouldShow);
            }
        }

        private void EnsureProjectilePoolInitialized(Transform tipTemplate)
        {
            if (_poolInitialized)
            {
                return;
            }

            GameObject sourcePrefab = _projectileTipPrefab != null
                ? _projectileTipPrefab
                : (tipTemplate != null ? tipTemplate.gameObject : null);

            if (sourcePrefab == null)
            {
                return;
            }

            _poolInitialized = true;
            Vector3 templateWorldScale = tipTemplate != null ? tipTemplate.lossyScale : Vector3.one;

            for (int i = 0; i < _poolSize; i++)
            {
                GameObject instance = Instantiate(sourcePrefab, _projectileContainer);
                instance.SetActive(false);
                DisableColliders(instance);

                if (_projectileTipPrefab == null)
                {
                    instance.transform.localScale = templateWorldScale;
                }

                FlyingProjectile projectile = new FlyingProjectile
                {
                    Root = instance,
                    Transform = instance.transform,
                    Trails = instance.GetComponentsInChildren<TrailRenderer>(true)
                };

                _projectilePool.Push(projectile);
                _allCreatedProjectiles.Add(projectile);
            }
        }

        private void LaunchProjectile(Vector3 targetPoint)
        {
            if (_projectilePool.Count == 0)
            {
                return;
            }

            FlyingProjectile projectile = _projectilePool.Pop();
            if (projectile == null || projectile.Root == null)
            {
                return;
            }

            Vector3 spawnPosition = ResolveSpawnPosition();
            Vector3 direction = targetPoint - spawnPosition;
            Quaternion lookRotation = direction.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(direction)
                : (_chamberTipTransform != null ? _chamberTipTransform.rotation : transform.rotation);

            projectile.Transform.SetPositionAndRotation(
                spawnPosition,
                lookRotation * Quaternion.Euler(_projectileRotationOffset));
            projectile.TargetPoint = targetPoint;
            projectile.RemainingLifetime = _maxFlightLifetime;
            projectile.Root.SetActive(true);
            ClearTrails(projectile.Trails);
            _activeProjectiles.Add(projectile);
        }

        private Vector3 ResolveSpawnPosition()
        {
            if (_useMuzzleAsOrigin && _weaponView != null && _weaponView.CurrentMuzzle != null)
            {
                return _weaponView.CurrentMuzzle.position;
            }

            if (_chamberTipTransform != null)
            {
                return _chamberTipTransform.position;
            }

            if (_weaponView != null && _weaponView.CurrentMuzzle != null)
            {
                return _weaponView.CurrentMuzzle.position;
            }

            return transform.position;
        }

        private void UpdateActiveProjectiles(float deltaTime)
        {
            if (_activeProjectiles.Count == 0)
            {
                return;
            }

            float arrivalDistanceSqr = _arrivalDistance * _arrivalDistance;
            float step = _projectileSpeed * deltaTime;

            for (int i = _activeProjectiles.Count - 1; i >= 0; i--)
            {
                FlyingProjectile projectile = _activeProjectiles[i];
                if (projectile == null || projectile.Root == null)
                {
                    _activeProjectiles.RemoveAt(i);
                    continue;
                }

                projectile.Transform.position = Vector3.MoveTowards(
                    projectile.Transform.position,
                    projectile.TargetPoint,
                    step);
                projectile.RemainingLifetime -= deltaTime;

                float remainingSqr = (projectile.Transform.position - projectile.TargetPoint).sqrMagnitude;
                if (remainingSqr <= arrivalDistanceSqr || projectile.RemainingLifetime <= 0f)
                {
                    ReturnProjectileToPool(i);
                }
            }
        }

        private void ReturnProjectileToPool(int activeIndex)
        {
            FlyingProjectile projectile = _activeProjectiles[activeIndex];
            _activeProjectiles.RemoveAt(activeIndex);

            if (projectile != null && projectile.Root != null)
            {
                ClearTrails(projectile.Trails);
                projectile.Root.SetActive(false);
                _projectilePool.Push(projectile);
            }
        }

        private static void ClearTrails(TrailRenderer[] trails)
        {
            if (trails == null)
            {
                return;
            }

            for (int i = 0; i < trails.Length; i++)
            {
                if (trails[i] != null)
                {
                    trails[i].Clear();
                }
            }
        }

        private void ReturnAllActiveProjectilesToPool()
        {
            for (int i = _activeProjectiles.Count - 1; i >= 0; i--)
            {
                ReturnProjectileToPool(i);
            }
        }

        private static Transform FindTipChild(Transform root, string targetName, bool allowPartialMatch)
        {
            if (root == null || string.IsNullOrWhiteSpace(targetName))
            {
                return null;
            }

            if (IsNameMatch(root.name, targetName, allowPartialMatch))
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform match = FindTipChild(root.GetChild(i), targetName, allowPartialMatch);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }

        private static bool IsNameMatch(string candidate, string pattern, bool allowPartialMatch)
        {
            if (string.Equals(candidate, pattern, System.StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return allowPartialMatch && candidate.IndexOf(pattern, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void DisableColliders(GameObject root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }
        }
    }
}
