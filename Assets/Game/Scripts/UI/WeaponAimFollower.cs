using Game.Flow;
using Game.Player;
using Game.Weapons;
using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Presentation helper that smoothly rotates the first-person weapon socket toward the cursor aim ray.
    /// </summary>
    public sealed class WeaponAimFollower : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CursorAimRayProvider _aimProvider;
        [SerializeField] private Transform _socket;
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private WeaponWheelController _wheel;
        [SerializeField] private LevelFlowController _levelFlow;

        [Header("Aim Following")]
        [SerializeField, Min(0.1f)] private float _aimDistance = 10f;
        [SerializeField, Range(0f, 89f)] private float _maxAngle = 30f;
        [SerializeField, Min(0f)] private float _smoothSpeed = 14f;

        private void Awake()
        {
            CacheReferences();
        }

        private void OnEnable()
        {
            CacheReferences();
        }

        private void OnDisable()
        {
            if (_socket != null)
            {
                _socket.localRotation = Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            if (_socket == null || Time.timeScale <= 0f)
            {
                return;
            }

            Quaternion targetRotation = ComputeTargetLocalRotation();
            float t = Mathf.Clamp01(Time.unscaledDeltaTime * _smoothSpeed);
            _socket.localRotation = Quaternion.Slerp(_socket.localRotation, targetRotation, t);
        }

        private void CacheReferences()
        {
            if (_socket == null)
            {
                _socket = transform;
            }

            if (_cameraTransform == null && _socket != null)
            {
                _cameraTransform = _socket.parent;
            }
        }

        private Quaternion ComputeTargetLocalRotation()
        {
            if (!CanFollowAim())
            {
                return Quaternion.identity;
            }

            if (!_aimProvider.TryGetAimRay(out Ray aimRay))
            {
                return Quaternion.identity;
            }

            Vector3 targetPoint = aimRay.GetPoint(_aimDistance);
            Vector3 worldDirection = targetPoint - _socket.position;
            if (worldDirection.sqrMagnitude <= 0.0001f)
            {
                return Quaternion.identity;
            }

            Vector3 localDirection = _cameraTransform.InverseTransformDirection(worldDirection.normalized);
            if (localDirection.sqrMagnitude <= 0.0001f)
            {
                return Quaternion.identity;
            }

            Quaternion desiredRotation = Quaternion.LookRotation(localDirection, Vector3.up);
            return Quaternion.RotateTowards(Quaternion.identity, desiredRotation, _maxAngle);
        }

        private bool CanFollowAim()
        {
            if (_aimProvider == null || _cameraTransform == null)
            {
                return false;
            }

            if (_wheel != null && _wheel.IsOpen)
            {
                return false;
            }

            if (_levelFlow != null && !_levelFlow.IsRunning)
            {
                return false;
            }

            return true;
        }
    }
}
