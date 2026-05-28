using System.Collections.Generic;
using Telekinetic.Asteroids;
using Telekinetic.Core;
using UnityEngine;

namespace Telekinetic.VFX
{
    /// <summary>
    /// Spawns visual effects in response to <see cref="GameEvents"/>. Three effects
    /// are wired by default: a looping grab field that follows the held asteroid,
    /// a one-shot asteroid explosion at the destruction point, and a one-shot ship
    /// impact at the contact point. Effect prefabs can be ParticleSystem assets
    /// (Phase 6 default) or VFX Graph assets — the controller treats them as opaque
    /// GameObjects.
    /// </summary>
    [DisallowMultipleComponent]
    public class VFXController : MonoBehaviour
    {
        [SerializeField] private GameObject grabFieldPrefab;
        [SerializeField] private GameObject asteroidExplosionPrefab;
        [SerializeField] private GameObject shipImpactPrefab;

        [Header("Lifetime")]
        [Tooltip("Seconds after spawn before one-shot effects are destroyed.")]
        [SerializeField] private float oneShotLifetime = 2f;

        private readonly Dictionary<Asteroid, GameObject> grabFields = new();

        private void OnEnable()
        {
            GameEvents.OnAsteroidGrabbed   += HandleGrabbed;
            GameEvents.OnAsteroidReleased  += HandleReleased;
            GameEvents.OnAsteroidThrown    += HandleReleased;
            GameEvents.OnAsteroidDestroyed += HandleDestroyed;
            GameEvents.OnAsteroidShattered += HandleShattered;
            GameEvents.OnShipHit           += HandleShipHit;
        }

        private void OnDisable()
        {
            GameEvents.OnAsteroidGrabbed   -= HandleGrabbed;
            GameEvents.OnAsteroidReleased  -= HandleReleased;
            GameEvents.OnAsteroidThrown    -= HandleReleased;
            GameEvents.OnAsteroidDestroyed -= HandleDestroyed;
            GameEvents.OnAsteroidShattered -= HandleShattered;
            GameEvents.OnShipHit           -= HandleShipHit;
        }

        private void HandleGrabbed(Asteroid a)
        {
            if (a == null || grabFieldPrefab == null) return;
            // If for some reason a field already exists, clean it up first.
            DetachGrabField(a);
            var fx = Instantiate(grabFieldPrefab, a.transform);
            fx.transform.localPosition = Vector3.zero;
            fx.transform.localRotation = Quaternion.identity;
            grabFields[a] = fx;
        }

        private void HandleReleased(Asteroid a) => DetachGrabField(a);

        private void HandleDestroyed(Asteroid a) => DetachGrabField(a);

        private void HandleShattered(Asteroid a)
        {
            if (a == null || asteroidExplosionPrefab == null) return;
            float scale = a.Size switch
            {
                AsteroidSize.Large  => 1.4f,
                AsteroidSize.Medium => 1.0f,
                AsteroidSize.Small  => 0.7f,
                _ => 1f
            };
            SpawnOneShot(asteroidExplosionPrefab, a.transform.position, Quaternion.identity, scale);
        }

        private void HandleShipHit(Vector3 position)
        {
            if (shipImpactPrefab == null) return;
            SpawnOneShot(shipImpactPrefab, position, Quaternion.identity, 1f);
        }

        private void DetachGrabField(Asteroid a)
        {
            if (a == null) return;
            if (grabFields.TryGetValue(a, out var fx))
            {
                if (fx != null)
                {
                    fx.transform.SetParent(null);
                    Destroy(fx, 0.5f); // let trailing particles finish
                }
                grabFields.Remove(a);
            }
        }

        private void SpawnOneShot(GameObject prefab, Vector3 position, Quaternion rotation, float scale)
        {
            var go = Instantiate(prefab, position, rotation);
            go.transform.localScale = Vector3.one * scale;
            Destroy(go, oneShotLifetime);
        }
    }
}
