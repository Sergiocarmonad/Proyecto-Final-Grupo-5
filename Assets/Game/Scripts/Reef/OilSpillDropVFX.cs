using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game.Reef
{
    /// <summary>
    /// Plays a falling-oil particle effect above a coral zone whenever a spill starts.
    /// </summary>
    public sealed class OilSpillDropVfx : MonoBehaviour
    {
        [SerializeField] private OilSpillSpawner _spawner;
        [SerializeField] private ParticleSystem _dropPrefab;
        [SerializeField, Min(0f)] private float _heightAboveZone = 4f;
        [SerializeField, Min(0.1f)] private float _emitSeconds = 1.5f;

        private readonly Dictionary<CoralZone, ParticleSystem> _instances = new Dictionary<CoralZone, ParticleSystem>();

        private void OnEnable()
        {
            if (_spawner != null)
            {
                _spawner.OilSpillStarted += HandleSpillStarted;
            }
        }

        private void OnDisable()
        {
            if (_spawner != null)
            {
                _spawner.OilSpillStarted -= HandleSpillStarted;
            }
        }

        private void HandleSpillStarted(CoralZone zone)
        {
            if (zone == null || _dropPrefab == null)
            {
                return;
            }

            if (!_instances.TryGetValue(zone, out ParticleSystem ps) || ps == null)
            {
                ps = Instantiate(_dropPrefab, transform);
                _instances[zone] = ps;
            }

            Bounds bounds = GetZoneBounds(zone);
            ps.transform.SetPositionAndRotation(
                new Vector3(bounds.center.x, bounds.max.y + _heightAboveZone, bounds.center.z),
                Quaternion.Euler(90f, 0f, 0f)); // +Z del shape apunta hacia abajo

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.scale = new Vector3(Mathf.Max(0.5f, bounds.size.x), Mathf.Max(0.5f, bounds.size.z), 0.1f);

            ps.Clear();
            ps.Play();
            StartCoroutine(StopAfter(ps));
        }

        private IEnumerator StopAfter(ParticleSystem ps)
        {
            yield return new WaitForSeconds(_emitSeconds);
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private static Bounds GetZoneBounds(CoralZone zone)
        {
            Collider col = zone.GetComponent<Collider>();
            if (col != null)
            {
                return col.bounds;
            }

            Renderer rend = zone.GetComponentInChildren<Renderer>();
            return rend != null ? rend.bounds : new Bounds(zone.transform.position, Vector3.one * 2f);
        }
    }
}