using Game.Reef;
using UnityEngine;

namespace Game.Weapons
{
    /// <summary>
    /// Cleaning weapon that sprays along the aiming ray and consumes tank ammo only when cleaning a dirty coral zone or screen ink.
    /// </summary>
    public sealed class CleanWeapon : WeaponBase
    {
        [SerializeField, Min(0.001f)] private float _cleanAmountPerUse = 0.05f;
        [SerializeField] private ScreenInkController _screenInk;
        [SerializeField, Min(0.001f)] private float _inkCleanAmountPerUse = 0.25f;

        private bool _didCleanOnLastUse;

        protected override bool ShouldConsumeAmmoAfterUse => _didCleanOnLastUse;

        protected override void ExecuteUse(Ray aimRay)
        {
            _didCleanOnLastUse = false;
            _lastUseTime = Time.time;
            
            if (Physics.Raycast(aimRay, out RaycastHit hit, Config.Range, Config.HitMask, QueryTriggerInteraction.Collide))
            {
                CoralZone coralZone = hit.collider.GetComponentInParent<CoralZone>();
                if (coralZone != null && !coralZone.IsClean)
                {
                    StartSpraySound();
                    _didCleanOnLastUse = coralZone.ApplyCleaning(_cleanAmountPerUse);
                    return;
                }
            }

            if (_screenInk != null && _screenInk.HasInk)
            {
                StartSpraySound();
                _didCleanOnLastUse = _screenInk.CleanInk(_inkCleanAmountPerUse);
            }
        }

        private float nextEmptyAmmoTime = 0f;
        // Called from WeaponBase.
        protected override void OutOfAmmoSound()
        {
            if (Time.time < nextEmptyAmmoTime)
                return;
            nextEmptyAmmoTime = Time.time + 0.5f;
            AkUnitySoundEngine.PostEvent("Empty_Ammo", gameObject);
        }

        private bool _isSpraySoundPlaying;
        private float _lastUseTime;
        // Handles a delay higher than cooldown to stop sound
        private float _soundStopDelay = 0.35f;

        public void StartSpraySound()
        {
            // If it is playing, return
            if (_isSpraySoundPlaying)
                return;
            // If it is not playing, change boolean and play event
            _isSpraySoundPlaying = true;
            AkUnitySoundEngine.PostEvent("Play_Spray", gameObject);
        }

        public void StopSpraySound()
        {
            // If it is not already playing, return
            if (!_isSpraySoundPlaying)
                return;
            // // If it is playing, change boolean and stop event
            _isSpraySoundPlaying = false;
            AkUnitySoundEngine.PostEvent("Stop_Spray", gameObject);
        }

        // Update method to handle the delay since the last time the weapon was used in order to stop the sound.
        protected override void Update()
        {
            base.Update();
            if (!_isSpraySoundPlaying)
                return;
            if (_isSpraySoundPlaying && Time.time - _lastUseTime > _soundStopDelay)
            {
                StopSpraySound();
            }
        }
    }
}
