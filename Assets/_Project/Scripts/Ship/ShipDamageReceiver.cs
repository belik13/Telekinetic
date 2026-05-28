using Telekinetic.Asteroids;
using Telekinetic.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace Telekinetic.Ship
{
    /// <summary>
    /// Lives on the part of the ship that has a collider (the hull mesh).
    /// Translates physical asteroid impacts into damage on the parent
    /// <see cref="ShipHealth"/> and raises an OnShipHit event for VFX / audio.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShipDamageReceiver : MonoBehaviour
    {
        [SerializeField] private ShipHealth shipHealth;
        [SerializeField] private CinemachineImpulseSource impulseSource;
        [SerializeField] private float impulseScale = 0.4f;

        private void Reset()
        {
            shipHealth = GetComponentInParent<ShipHealth>();
            impulseSource = GetComponent<CinemachineImpulseSource>();
        }

        private void Awake()
        {
            if (shipHealth == null) shipHealth = GetComponentInParent<ShipHealth>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (shipHealth == null) return;

            var a = collision.collider.GetComponentInParent<Asteroid>();
            if (a == null) return;
            if (a.IsGrabbed) return;     // currently held — does not bash the ship
            if (a.IsImmune) return;      // freshly spawned fragment — grace period
            if (a.Config == null) return;

            shipHealth.TakeDamage(a.Config.damageToShip);
            Vector3 contact = collision.contactCount > 0
                ? collision.GetContact(0).point
                : transform.position;
            GameEvents.RaiseShipHit(contact);

            if (impulseSource != null)
            {
                Vector3 dir = collision.relativeVelocity * impulseScale;
                impulseSource.GenerateImpulse(dir);
            }
        }
    }
}
