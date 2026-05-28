using Telekinetic.Asteroids;
using Telekinetic.Config;
using Telekinetic.Core;
using UnityEngine;

namespace Telekinetic.Player
{
    /// <summary>
    /// The core game mechanic. Reads input through <see cref="PlayerInput"/>, ray-casts
    /// from the camera to locate a grabbable asteroid, and then drives the asteroid's
    /// Rigidbody with velocity targeting until it is thrown or released.
    /// </summary>
    [DisallowMultipleComponent]
    public class TelekineticGlove : MonoBehaviour
    {
        private enum State { Idle, Holding, Throwing }

        [Header("References")]
        [SerializeField] private PlayerInput playerInput;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private GloveSettings settings;

        [Header("Debug")]
        [SerializeField] private bool logStateChanges = true;

        private State state = State.Idle;
        private Asteroid held;
        private float energy;
        private float throwLockUntil;
        private bool hasTargetInSight;

        public float Energy => energy;
        public float EnergyMax => settings != null ? settings.energyMax : 0f;
        public bool IsHolding => state == State.Holding;
        public bool HasTargetInSight => hasTargetInSight;
        public Asteroid HeldAsteroid => held;

        private void Awake()
        {
            energy = settings != null ? settings.energyMax : 100f;
        }

        private void Start()
        {
            if (settings != null) GameEvents.RaiseEnergyChanged(energy, settings.energyMax);
        }

        private void OnEnable()
        {
            if (playerInput != null)
            {
                playerInput.GrabPressed    += OnGrabPressed;
                playerInput.ReleasePressed += OnReleasePressed;
            }
            GameEvents.OnAsteroidDestroyed += OnAsteroidDestroyed;
        }

        private void OnDisable()
        {
            if (playerInput != null)
            {
                playerInput.GrabPressed    -= OnGrabPressed;
                playerInput.ReleasePressed -= OnReleasePressed;
            }
            GameEvents.OnAsteroidDestroyed -= OnAsteroidDestroyed;
        }

        private void Update()
        {
            if (settings == null) return;

            float energyBefore = energy;

            // Energy economy.
            if (state == State.Holding)
            {
                energy -= settings.energyDrainPerSec * Time.deltaTime;
                if (energy <= 0f)
                {
                    energy = 0f;
                    ReleaseWithoutThrow("energy depleted");
                }
            }
            else
            {
                energy = Mathf.Min(energy + settings.energyRegenPerSec * Time.deltaTime, settings.energyMax);
            }

            if (!Mathf.Approximately(energyBefore, energy))
                GameEvents.RaiseEnergyChanged(energy, settings.energyMax);

            // Throw lock expires.
            if (state == State.Throwing && Time.time >= throwLockUntil)
                state = State.Idle;

            // Targeting feedback for UI / future crosshair.
            UpdateTargetFeedback();
        }

        private void FixedUpdate()
        {
            if (state != State.Holding || held == null || settings == null || cameraTransform == null)
                return;

            Vector3 targetPos = cameraTransform.position + cameraTransform.forward * settings.holdDistance;
            Vector3 diff = targetPos - held.transform.position;
            Vector3 desired = diff * settings.holdSmoothing;
            if (desired.sqrMagnitude > settings.maxPullSpeed * settings.maxPullSpeed)
                desired = desired.normalized * settings.maxPullSpeed;

            var body = held.Body;
            body.linearVelocity = desired;
            body.angularVelocity = Vector3.Lerp(
                body.angularVelocity, Vector3.zero, Time.fixedDeltaTime * settings.angularDampingPerSec);
        }

        private void UpdateTargetFeedback()
        {
            if (state != State.Idle || cameraTransform == null || settings == null)
            {
                hasTargetInSight = false;
                return;
            }

            bool hit = Physics.SphereCast(
                cameraTransform.position, settings.grabRadius,
                cameraTransform.forward, out var info,
                settings.maxGrabDistance, settings.grabbableLayers,
                QueryTriggerInteraction.Ignore);

            hasTargetInSight = hit && info.collider.GetComponentInParent<Asteroid>() != null;
        }

        private void OnGrabPressed()
        {
            if (state == State.Idle)        TryGrab();
            else if (state == State.Holding) Throw();
        }

        private void OnReleasePressed()
        {
            if (state == State.Holding) ReleaseWithoutThrow("manual release");
        }

        private void TryGrab()
        {
            if (settings == null || cameraTransform == null) return;
            if (energy < settings.energyPerThrow) return;

            if (!Physics.SphereCast(
                cameraTransform.position, settings.grabRadius,
                cameraTransform.forward, out var hit,
                settings.maxGrabDistance, settings.grabbableLayers,
                QueryTriggerInteraction.Ignore))
                return;

            var asteroid = hit.collider.GetComponentInParent<Asteroid>();
            if (asteroid == null) return;
            if (asteroid.Body.mass > settings.maxGrabMass) return;
            if (asteroid.IsGrabbed) return;

            held = asteroid;
            asteroid.OnGrabbed();
            state = State.Holding;
            GameEvents.RaiseAsteroidGrabbed(asteroid);
            if (logStateChanges) Debug.Log($"[Glove] Grabbed {asteroid.name} ({asteroid.Size}, mass={asteroid.Body.mass}). Energy={energy:F1}");
        }

        private void Throw()
        {
            if (held == null) return;

            var a = held;
            a.Body.linearVelocity = cameraTransform.forward * settings.throwForce;
            a.OnThrown();
            held = null;
            energy = Mathf.Max(0f, energy - settings.energyPerThrow);
            state = State.Throwing;
            throwLockUntil = Time.time + settings.throwLockSeconds;
            GameEvents.RaiseAsteroidThrown(a);
            if (logStateChanges) Debug.Log($"[Glove] Threw {a.name}. Energy={energy:F1}");
        }

        private void ReleaseWithoutThrow(string reason)
        {
            if (held == null)
            {
                state = State.Idle;
                return;
            }
            var a = held;
            a.OnReleased();
            held = null;
            state = State.Idle;
            GameEvents.RaiseAsteroidReleased(a);
            if (logStateChanges) Debug.Log($"[Glove] Released ({reason}). Energy={energy:F1}");
        }

        private void OnAsteroidDestroyed(Asteroid a)
        {
            if (held == a)
            {
                held = null;
                state = State.Idle;
                if (logStateChanges) Debug.Log("[Glove] Held asteroid was destroyed.");
            }
        }
    }
}
