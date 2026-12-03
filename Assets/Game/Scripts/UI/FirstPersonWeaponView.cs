using System;
using System.Collections.Generic;
using Game.Weapons;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Instantiates first-person weapon models once under a camera socket and toggles visibility for the active weapon.
    /// </summary>
    public sealed class FirstPersonWeaponView : MonoBehaviour
    {
        [Serializable]
        private sealed class WeaponModelEntry
        {
            [SerializeField] private WeaponConfig _config;
            [SerializeField] private GameObject _modelPrefab;
            [SerializeField] private string _muzzleChildName = "Muzzle";
            [SerializeField] private Vector3 _localPosition;
            [SerializeField] private Vector3 _localEulerAngles;
            [SerializeField] private Vector3 _localScale = Vector3.one;

            public WeaponConfig Config => _config;
            public GameObject ModelPrefab => _modelPrefab;
            public string MuzzleChildName => _muzzleChildName;
            public Vector3 LocalPosition => _localPosition;
            public Vector3 LocalEulerAngles => _localEulerAngles;
            public Vector3 LocalScale => _localScale;
        }

        private sealed class ModelSlot
        {
            public WeaponConfig Config;
            public GameObject Instance;
            public Transform Muzzle;
            public Animator Animator;
        }

        [Header("References")]
        [SerializeField] private PlayerWeaponController _weaponController;
        [SerializeField] private WeaponWheelController _wheelController;
        [SerializeField] private Transform _weaponSocket;

        [Header("Models")]
        [SerializeField] private int _viewModelLayer = -1;
        [SerializeField] private List<WeaponModelEntry> _modelEntries = new List<WeaponModelEntry>();

        [Header("Optional Animator Triggers")]
        [SerializeField] private string _equipTrigger = "Equip";
        [SerializeField] private string _useTrigger = "Use";
        [SerializeField] private string _reloadTrigger = "Reload";

        private readonly List<ModelSlot> _slots = new List<ModelSlot>();
        private IWeapon _subscribedWeapon;
        private ModelSlot _activeSlot;
        private bool _modelsInitialized;
        private bool _hasSyncedWeapon;
        private bool _isWheelOpen;
        private int _equipTriggerHash;
        private int _useTriggerHash;
        private int _reloadTriggerHash;

        /// <summary>
        /// Raised when the active first-person weapon model changes, passing (weapon, modelInstance).
        /// </summary>
        public event Action<IWeapon, GameObject> ActiveModelChanged;

        /// <summary>
        /// Raised when the active muzzle transform changes (may be null if the model has no muzzle).
        /// </summary>
        public event Action<Transform> ActiveMuzzleChanged;

        public GameObject CurrentModel => _activeSlot != null ? _activeSlot.Instance : null;
        public Transform CurrentMuzzle => _activeSlot != null ? _activeSlot.Muzzle : null;

        private void Awake()
        {
            CacheTriggerHashes();
            EnsureModelsInitialized();
        }

        private void OnEnable()
        {
            EnsureModelsInitialized();

            if (_weaponController != null)
            {
                _weaponController.WeaponChanged += HandleWeaponChanged;
            }

            if (_wheelController != null)
            {
                _wheelController.WheelOpened += HandleWheelOpened;
                _wheelController.WheelClosed += HandleWheelClosed;
                _isWheelOpen = _wheelController.IsOpen;
            }
            else
            {
                _isWheelOpen = false;
            }

            SyncWithController(triggerEquipAnimation: false);
        }

        private void Start()
        {
            SyncWithController(triggerEquipAnimation: false);
        }

        private void OnDisable()
        {
            if (_weaponController != null)
            {
                _weaponController.WeaponChanged -= HandleWeaponChanged;
            }

            if (_wheelController != null)
            {
                _wheelController.WheelOpened -= HandleWheelOpened;
                _wheelController.WheelClosed -= HandleWheelClosed;
            }

            UnsubscribeFromActiveWeapon();
            UpdateActiveAnimatorMode(useUnscaledTime: false);
            _isWheelOpen = false;
            _hasSyncedWeapon = false;
        }

        private void CacheTriggerHashes()
        {
            _equipTriggerHash = HashTrigger(_equipTrigger);
            _useTriggerHash = HashTrigger(_useTrigger);
            _reloadTriggerHash = HashTrigger(_reloadTrigger);
        }

        private static int HashTrigger(string triggerName)
        {
            return string.IsNullOrWhiteSpace(triggerName) ? 0 : Animator.StringToHash(triggerName);
        }

        private void EnsureModelsInitialized()
        {
            if (_modelsInitialized)
            {
                return;
            }

            _modelsInitialized = true;
            Transform socket = _weaponSocket != null ? _weaponSocket : transform;
            bool applyLayer = _viewModelLayer >= 0 && _viewModelLayer < 32;

            for (int i = 0; i < _modelEntries.Count; i++)
            {
                WeaponModelEntry entry = _modelEntries[i];
                if (entry == null || entry.Config == null || entry.ModelPrefab == null)
                {
                    continue;
                }

                GameObject instance = Instantiate(entry.ModelPrefab, socket, false);
                Transform instanceTransform = instance.transform;
                instanceTransform.localPosition = entry.LocalPosition;
                instanceTransform.localEulerAngles = entry.LocalEulerAngles;
                instanceTransform.localScale = entry.LocalScale;

                DisableColliders(instance);
                if (applyLayer)
                {
                    SetLayerRecursively(instanceTransform, _viewModelLayer);
                }

                instance.SetActive(false);

                _slots.Add(new ModelSlot
                {
                    Config = entry.Config,
                    Instance = instance,
                    Muzzle = FindChildByName(instanceTransform, entry.MuzzleChildName),
                    Animator = instance.GetComponentInChildren<Animator>(true)
                });
            }
        }

        private void SyncWithController(bool triggerEquipAnimation)
        {
            IWeapon activeWeapon = _weaponController != null ? _weaponController.ActiveWeapon : null;
            if (_hasSyncedWeapon && ReferenceEquals(_subscribedWeapon, activeWeapon))
            {
                return;
            }

            ApplyActiveWeapon(activeWeapon, triggerEquipAnimation);
        }

        private void HandleWeaponChanged(IWeapon weapon)
        {
            ApplyActiveWeapon(weapon, triggerEquipAnimation: true);
        }

        private void HandleUseExecuted(Ray _)
        {
            FireAnimatorTrigger(_useTriggerHash);
        }

        private void HandleReloadStarted(float _)
        {
            FireAnimatorTrigger(_reloadTriggerHash);
        }

        private void HandleWheelOpened()
        {
            _isWheelOpen = true;
            UpdateActiveAnimatorMode(useUnscaledTime: true);
        }

        private void HandleWheelClosed()
        {
            _isWheelOpen = false;
            UpdateActiveAnimatorMode(useUnscaledTime: false);
        }

        private void ApplyActiveWeapon(IWeapon weapon, bool triggerEquipAnimation)
        {
            UnsubscribeFromActiveWeapon();

            _subscribedWeapon = weapon;
            _hasSyncedWeapon = true;

            if (_subscribedWeapon != null)
            {
                _subscribedWeapon.UseExecuted += HandleUseExecuted;
                _subscribedWeapon.ReloadStarted += HandleReloadStarted;
            }

            WeaponConfig targetConfig = weapon != null ? weapon.Config : null;
            ModelSlot nextSlot = FindSlotForConfig(targetConfig);
            SetActiveSlot(nextSlot);

            if (triggerEquipAnimation)
            {
                FireAnimatorTrigger(_equipTriggerHash);
            }

            ActiveModelChanged?.Invoke(weapon, CurrentModel);
            ActiveMuzzleChanged?.Invoke(CurrentMuzzle);
        }

        private void UnsubscribeFromActiveWeapon()
        {
            if (_subscribedWeapon == null)
            {
                return;
            }

            _subscribedWeapon.UseExecuted -= HandleUseExecuted;
            _subscribedWeapon.ReloadStarted -= HandleReloadStarted;
            _subscribedWeapon = null;
        }

        private ModelSlot FindSlotForConfig(WeaponConfig config)
        {
            if (config == null)
            {
                return null;
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].Config == config)
                {
                    return _slots[i];
                }
            }

            return null;
        }

        private void SetActiveSlot(ModelSlot targetSlot)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                ModelSlot slot = _slots[i];
                if (slot.Instance != null)
                {
                    slot.Instance.SetActive(slot == targetSlot);
                }
            }

            _activeSlot = targetSlot;
            UpdateActiveAnimatorMode(_isWheelOpen);
        }

        private void UpdateActiveAnimatorMode(bool useUnscaledTime)
        {
            if (_activeSlot == null || _activeSlot.Animator == null)
            {
                return;
            }

            _activeSlot.Animator.updateMode = useUnscaledTime
                ? AnimatorUpdateMode.UnscaledTime
                : AnimatorUpdateMode.Normal;
        }

        private void FireAnimatorTrigger(int triggerHash)
        {
            if (triggerHash == 0 || _activeSlot == null || _activeSlot.Animator == null)
            {
                return;
            }

            if (!_activeSlot.Animator.isActiveAndEnabled)
            {
                return;
            }

            _activeSlot.Animator.SetTrigger(triggerHash);
        }

        private static void DisableColliders(GameObject root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }
        }

        private static void SetLayerRecursively(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            for (int i = 0; i < root.childCount; i++)
            {
                SetLayerRecursively(root.GetChild(i), layer);
            }
        }

        private static Transform FindChildByName(Transform root, string targetName)
        {
            if (root == null || string.IsNullOrWhiteSpace(targetName))
            {
                return null;
            }

            if (root.name == targetName)
            {
                return root;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform match = FindChildByName(root.GetChild(i), targetName);
                if (match != null)
                {
                    return match;
                }
            }

            return null;
        }
    }
}
