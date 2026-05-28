using Telekinetic.Asteroids;
using UnityEngine;

namespace Telekinetic.World
{
    /// <summary>
    /// Trigger sphere centred on the ship. Any asteroid that leaves the sphere is
    /// returned to its pool, preventing strays from leaking memory or hanging in the
    /// distance forever.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class ArenaBoundary : MonoBehaviour
    {
        private void Awake()
        {
            var sc = GetComponent<SphereCollider>();
            sc.isTrigger = true;
        }

        private void OnTriggerExit(Collider other)
        {
            var a = other.GetComponentInParent<Asteroid>();
            if (a != null && !a.IsGrabbed) a.ReturnToPool();
        }
    }
}
