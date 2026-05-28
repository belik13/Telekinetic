using System;
using Telekinetic.Config;
using Telekinetic.Core;
using Telekinetic.Ship;
using Unity.Cinemachine;
using UnityEngine;

namespace Telekinetic.Asteroids
{
    /// <summary>
    /// Runtime asteroid. Carries a reference to its <see cref="AsteroidConfig"/> and
    /// a release callback supplied by the pool, so it can return itself when needed.
    /// In Phase 2 it only flies — damage, fragmentation, VFX and grab hooks land in
    /// later phases.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class Asteroid : MonoBehaviour
    {
        [SerializeField] private AsteroidConfig config;

        private Rigidbody body;
        private Action<Asteroid> releaseToPool;

        public AsteroidConfig Config => config;
        public AsteroidSize Size => config != null ? config.size : AsteroidSize.Large;
        public Rigidbody Body
        {
            get
            {
                if (body == null) body = GetComponent<Rigidbody>();
                return body;
            }
        }
        public float Health { get; private set; }
        public bool IsGrabbed { get; set; }

        [Header("Collision tuning")]
        [Tooltip("Damage per asteroid-asteroid impact is impactForce * other.mass * this multiplier.")]
        [SerializeField] private float impactDamageMultiplier = 0.1f;

        [Tooltip("Seconds after spawn during which the asteroid ignores collision damage (prevents fragments from destroying themselves inside the ship).")]
        [SerializeField] private float spawnGracePeriod = 0.25f;

        private float spawnTime;
        private bool destroyed;

        private static Transform cachedPlayer;
        private float nextDistanceCheck;
        private const float DistanceCheckInterval = 0.5f;
        private const float MaxDistanceFromPlayer = 100f;

        /// <summary>True for a short period after spawn — used to avoid fragment-on-fragment chain reactions.</summary>
        public bool IsImmune => Time.time - spawnTime < spawnGracePeriod;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            ApplyConfig();
            ApplyRandomTint();
        }

        /// <summary>
        /// Push a slightly different per-instance colour into a MaterialPropertyBlock.
        /// Stays compatible with GPU instancing (Unity batches asteroids that share the
        /// same material + per-instance MPB data).
        /// </summary>
        private void ApplyRandomTint()
        {
            var renderer = GetComponent<Renderer>();
            if (renderer == null) return;
            var mpb = new MaterialPropertyBlock();
            float hue = UnityEngine.Random.Range(0.04f, 0.13f); // brown/orange band
            float sat = UnityEngine.Random.Range(0.15f, 0.45f);
            float val = UnityEngine.Random.Range(0.55f, 0.95f);
            var color = Color.HSVToRGB(hue, sat, val);
            mpb.SetColor("_BaseColor", color);
            mpb.SetColor("_Color", color);
            renderer.SetPropertyBlock(mpb);
        }

        private void ApplyConfig()
        {
            if (config == null) return;
            body.mass = config.mass;
            Health = config.health;
        }

        /// <summary>
        /// Called by the pool immediately after Get(). Sets the velocity, resets state
        /// and stores the release callback used by ReturnToPool().
        /// </summary>
        public void Launch(Vector3 velocity, Action<Asteroid> onReleaseToPool)
        {
            ApplyConfig();
            body.linearVelocity = velocity;
            body.angularVelocity = UnityEngine.Random.insideUnitSphere * 2f;
            IsGrabbed = false;
            destroyed = false;
            spawnTime = Time.time;
            releaseToPool = onReleaseToPool;
            GameEvents.RaiseAsteroidSpawned(this);
        }

        /// <summary>Called by the telekinetic glove when the asteroid is grabbed.</summary>
        public void OnGrabbed()
        {
            IsGrabbed = true;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        /// <summary>Called by the glove when the asteroid is released without throwing.</summary>
        public void OnReleased() => IsGrabbed = false;

        /// <summary>Called by the glove when the asteroid is thrown. Velocity is set by the glove.</summary>
        public void OnThrown() => IsGrabbed = false;

        /// <summary>Hand the asteroid back to its pool and notify listeners.</summary>
        public void ReturnToPool()
        {
            if (destroyed) return;
            destroyed = true;

            GameEvents.RaiseAsteroidDestroyed(this);
            if (releaseToPool != null)
            {
                var cb = releaseToPool;
                releaseToPool = null;
                cb(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (destroyed || IsGrabbed) return;
            if (Time.time < nextDistanceCheck) return;
            nextDistanceCheck = Time.time + DistanceCheckInterval;

            if (cachedPlayer == null)
            {
                var go = GameObject.FindWithTag("Player");
                if (go != null) cachedPlayer = go.transform;
                if (cachedPlayer == null) return;
            }

            float sqr = (transform.position - cachedPlayer.position).sqrMagnitude;
            if (sqr > MaxDistanceFromPlayer * MaxDistanceFromPlayer)
                ReturnToPool();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (destroyed || IsImmune) return;

            int shipLayer = LayerMask.NameToLayer("Ship");

            if (shipLayer >= 0 && collision.gameObject.layer == shipLayer)
            {
                if (IsGrabbed) return; // the glove is still holding this one — ignore
                HitShip(collision);
                return;
            }

            var other = collision.collider.GetComponentInParent<Asteroid>();
            if (other != null && other != this)
            {
                float threshold = config != null ? config.impactForceThreshold : 10f;
                float impactSpeed = collision.relativeVelocity.magnitude;
                if (impactSpeed >= threshold)
                {
                    float damage = impactSpeed * other.Body.mass * impactDamageMultiplier;
                    ApplyDamage(damage, GetContactPoint(collision));
                }
            }
        }

        /// <summary>
        /// Apply damage to the ship hull, kick the camera with an impulse and notify
        /// the VFX system, then destroy this asteroid.
        /// </summary>
        private void HitShip(Collision collision)
        {
            Vector3 contact = GetContactPoint(collision);

            var shipHealth = collision.collider.GetComponentInParent<ShipHealth>();
            if (shipHealth != null && config != null)
                shipHealth.TakeDamage(config.damageToShip);

            var impulse = collision.collider.GetComponentInParent<CinemachineImpulseSource>();
            if (impulse != null)
                impulse.GenerateImpulse(collision.relativeVelocity * 0.4f);

            GameEvents.RaiseShipHit(contact);
            DestroySelf(contact);
        }

        private void ApplyDamage(float amount, Vector3 hitPoint)
        {
            if (destroyed) return;
            Health -= amount;
            if (Health <= 0f) DestroySelf(hitPoint);
        }

        private void DestroySelf(Vector3 atPoint)
        {
            if (destroyed) return;
            GameEvents.RaiseAsteroidShattered(this);
            if (config != null && config.fragmentsOnDestroy && config.fragmentPrefab != null)
            {
                AsteroidFragmenter.Fragment(config.fragmentPrefab, atPoint, config.fragmentCount);
            }
            ReturnToPool();
        }

        private static Vector3 GetContactPoint(Collision c)
        {
            return c.contactCount > 0 ? c.GetContact(0).point : c.collider.bounds.center;
        }
    }
}
