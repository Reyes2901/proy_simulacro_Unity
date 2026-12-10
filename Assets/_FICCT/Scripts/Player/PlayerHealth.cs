using UnityEngine;
using FICCT.Core;

namespace FICCT.Player
{
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Configuracion")]
        [SerializeField] float maxHealth = 100f;

        public float Current { get; private set; }
        public float Max => maxHealth;
        public bool IsDead => Current <= 0f;

        public event System.Action<float, float> OnHealthChanged;
        bool _deathRaised;

        void Awake() => Current = maxHealth;
        void Start()  => OnHealthChanged?.Invoke(Current, maxHealth);

        public void TakeDamage(float dmg)
        {
            if (IsDead) return;
            Current = Mathf.Max(0f, Current - dmg);
            OnHealthChanged?.Invoke(Current, maxHealth);
            if (Current <= 0f && !_deathRaised)
            {
                _deathRaised = true;
                GameEvents.RaiseOnPlayerDied();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            Current = Mathf.Min(maxHealth, Current + amount);
            OnHealthChanged?.Invoke(Current, maxHealth);
        }
    }
}