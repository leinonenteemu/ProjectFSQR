using System;
using UnityEngine;

public sealed class PlayerHealth : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maximumHealth = 3f;

    public float CurrentHealth { get; private set; }
    public float MaximumHealth => maximumHealth;
    public bool IsDead { get; private set; }

    public event Action Died;

    private void Awake()
    {
        CurrentHealth = maximumHealth;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        if (CurrentHealth <= 0f)
            Die();
    }

    public void Die()
    {
        if (IsDead)
            return;

        IsDead = true;
        CurrentHealth = 0f;
        Died?.Invoke();
    }
}
