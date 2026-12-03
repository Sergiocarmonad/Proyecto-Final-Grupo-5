using System;
using System.Collections.Generic;
using Game.Flow;
using Game.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Presentation view that tracks the mouse cursor with a custom crosshair and manages cursor visibility.
    /// </summary>
    public sealed class CrosshairHudView : MonoBehaviour
    {
        [Serializable]
        private sealed class WeaponCrosshairTint
        {
            [SerializeField] private WeaponConfig _config;
            [SerializeField] private Color _color = Color.white;

            public WeaponConfig Config => _config;
            public Color Color => _color;
        }

        [Header("References")]
        [SerializeField] private RectTransform _crosshair;
        [SerializeField] private Canvas _canvas;
        [SerializeField] private PlayerWeaponController _weaponController;
        [SerializeField] private LevelFlowController _levelFlowController;
        [SerializeField] private GameObject[] _blockingScreens;

        [Header("Optional Weapon Tint")]
        [SerializeField] private Image _crosshairImage;
        [SerializeField] private Color _defaultColor = Color.white;
        [SerializeField] private List<WeaponCrosshairTint> _weaponTints = new List<WeaponCrosshairTint>();

        private RectTransform _canvasRect;

        private void Awake()
        {
            if (_canvas == null)
            {
                _canvas = GetComponentInParent<Canvas>();
            }

            if (_canvas != null)
            {
                _canvasRect = _canvas.transform as RectTransform;
            }

            if (_crosshairImage == null && _crosshair != null)
            {
                _crosshairImage = _crosshair.GetComponent<Image>();
            }
        }

        private void OnEnable()
        {
            if (_levelFlowController != null)
            {
                _levelFlowController.LevelStarted += HandleLevelStarted;
                _levelFlowController.LevelWon += HandleLevelEnded;
                _levelFlowController.LevelLost += HandleLevelEnded;
            }

            if (_weaponController != null)
            {
                _weaponController.WeaponChanged += HandleWeaponChanged;
                ApplyWeaponTint(_weaponController.ActiveWeapon);
            }
            else
            {
                ApplyTintColor(_defaultColor);
            }

            bool shouldShow = ShouldShowCrosshair();
            ApplyVisibility(shouldShow);
            if (shouldShow)
            {
                UpdateCrosshairPosition();
            }
        }

        private void OnDisable()
        {
            if (_levelFlowController != null)
            {
                _levelFlowController.LevelStarted -= HandleLevelStarted;
                _levelFlowController.LevelWon -= HandleLevelEnded;
                _levelFlowController.LevelLost -= HandleLevelEnded;
            }

            if (_weaponController != null)
            {
                _weaponController.WeaponChanged -= HandleWeaponChanged;
            }

            ApplyVisibility(false);
        }

        private void Update()
        {
            bool shouldShow = ShouldShowCrosshair();
            ApplyVisibility(shouldShow);

            if (!shouldShow)
            {
                return;
            }

            UpdateCrosshairPosition();
        }

        private void LateUpdate()
        {
            ApplyVisibility(ShouldShowCrosshair());
        }

        private void HandleLevelStarted(LevelConfig _)
        {
            bool shouldShow = ShouldShowCrosshair();
            ApplyVisibility(shouldShow);
            if (shouldShow)
            {
                UpdateCrosshairPosition();
            }
        }

        private void HandleLevelEnded(LevelConfig _)
        {
            ApplyVisibility(false);
        }

        private void HandleWeaponChanged(IWeapon weapon)
        {
            ApplyWeaponTint(weapon);
        }

        private bool ShouldShowCrosshair()
        {
            if (Time.timeScale <= 0f)
            {
                return false;
            }

            if (_levelFlowController != null && !_levelFlowController.IsRunning)
            {
                return false;
            }

            if (_blockingScreens != null)
            {
                for (int i = 0; i < _blockingScreens.Length; i++)
                {
                    GameObject screen = _blockingScreens[i];
                    if (screen != null && screen.activeInHierarchy)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private void ApplyVisibility(bool visible)
        {
            if (_crosshair != null && _crosshair.gameObject.activeSelf != visible)
            {
                _crosshair.gameObject.SetActive(visible);
            }

            Cursor.visible = !visible;
        }

        private void UpdateCrosshairPosition()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || _crosshair == null || _canvasRect == null)
            {
                return;
            }

            Vector2 screenPosition = mouse.position.ReadValue();
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPosition, null, out Vector2 localPoint))
            {
                _crosshair.position = _canvasRect.TransformPoint(localPoint);
            }
        }

        private void ApplyWeaponTint(IWeapon weapon)
        {
            WeaponConfig config = weapon != null ? weapon.Config : null;
            if (config != null)
            {
                for (int i = 0; i < _weaponTints.Count; i++)
                {
                    WeaponCrosshairTint entry = _weaponTints[i];
                    if (entry != null && entry.Config == config)
                    {
                        ApplyTintColor(entry.Color);
                        return;
                    }
                }
            }

            ApplyTintColor(_defaultColor);
        }

        private void ApplyTintColor(Color color)
        {
            if (_crosshairImage != null)
            {
                _crosshairImage.color = color;
            }
        }
    }
}
