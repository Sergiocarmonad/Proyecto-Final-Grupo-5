using System;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Hunting weapon that casts along the aiming ray to catch ICatchable targets.
    /// </summary>
    public sealed class HuntingWeapon : WeaponBase
    {
        /// <summary>
        /// Raised when a catchable target is hit and caught, passing (hitPoint, targetObject).
        /// </summary>
        public event Action<Vector3, GameObject> HuntShotHit;

        /// <summary>
        /// Raised when a shot finds no eligible catchable target, passing the aiming ray.
        /// </summary>
        public event Action<Ray> HuntShotMissed;

        /// <summary>
        /// Raised whenever a spear shot is fired, passing (aimRay, targetPoint, hitCatchable).
        /// </summary>
        public event Action<Ray, Vector3, bool> SpearShotFired;

        protected override void ExecuteUse(Ray aimRay)
        {
            AkUnitySoundEngine.PostEvent("Harpoon_Shot", gameObject);
            float range = Config != null ? Config.Range : 30f;
            Vector3 targetPoint = aimRay.GetPoint(range);

            if (!TryCastForTarget(aimRay, out RaycastHit hit))
            {
                HuntShotMissed?.Invoke(aimRay);
                SpearShotFired?.Invoke(aimRay, targetPoint, false);
                return;
            }

            targetPoint = hit.point;
            ICatchable catchable = hit.collider.GetComponentInParent<ICatchable>();
            if (catchable == null || !catchable.CanCatch || !catchable.TryCatch())
            {
                HuntShotMissed?.Invoke(aimRay);
                SpearShotFired?.Invoke(aimRay, targetPoint, false);
                return;
            }

            AkUnitySoundEngine.PostEvent("Fish_Impact", hit.collider.gameObject);
            HuntShotHit?.Invoke(hit.point, hit.collider.gameObject);
            SpearShotFired?.Invoke(aimRay, targetPoint, true);
        }

        private bool TryCastForTarget(Ray aimRay, out RaycastHit hit)
        {
            if (Config == null)
            {
                hit = default;
                return false;
            }

            float range = Config.Range;
            float aimRadius = Config.AimRadius;
            LayerMask hitMask = Config.HitMask;

            if (aimRadius > 0f)
            {
                return Physics.SphereCast(aimRay, aimRadius, out hit, range, hitMask, QueryTriggerInteraction.Collide);
            }

            return Physics.Raycast(aimRay, out hit, range, hitMask, QueryTriggerInteraction.Collide);
        }

        // Called from WeaponBase script.
        protected override void OutOfAmmoSound()
        {
            AkUnitySoundEngine.PostEvent("Empty_Ammo", gameObject);
        }
    }
}
