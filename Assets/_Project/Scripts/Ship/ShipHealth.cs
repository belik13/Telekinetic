using Telekinetic.Core;
using UnityEngine;

namespace Telekinetic.Ship
{
    /// <summary>
    /// The ship's hit-point pool. Lives on the Player root; raises
    /// <see cref="GameEvents.OnShipHealthChanged"/> and <see cref="GameEvents.OnGameOver"/>
    /// when the hull is destroyed.
    /// </summary>
    [DisallowMultipleComponent]
    public class ShipHealth : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 200f;

        public float Max => maxHealth;
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;

        private void Awake()
        {
            Current = maxHealth;
        }

        private void Start()
        {
            GameEvents.RaiseShipHealthChanged(Current, maxHealth);
        }

        public void TakeDamage(float amount)
        {
            if (amount <= 0f || IsDead) return;
            Current = Mathf.Max(0f, Current - amount);
            Debug.Log($"[ShipHealth] -{amount:F0} damage → {Current:F0} / {maxHealth:F0}");
            GameEvents.RaiseShipHealthChanged(Current, maxHealth);
            if (IsDead) GameEvents.RaiseGameOver();
        }

        // Convenience for testing / cheats.
        public void ResetHealth()
        {
            Current = maxHealth;
            GameEvents.RaiseShipHealthChanged(Current, maxHealth);
        }
    }
}
