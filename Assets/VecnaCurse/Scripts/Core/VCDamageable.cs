using System;
using UnityEngine;

/// <summary>
/// Anything the player's weapons can hurt or break: enemies, crates, boarded doors. Weapons find this on the
/// collider they hit (or its parents) and call <see cref="TakeHit"/>. Other components react to the events.
/// </summary>
public class VCDamageable : MonoBehaviour
{
    [SerializeField] private float maxHealth = 60f;

    public float MaxHealth => maxHealth;
    public float Health { get; private set; }
    public bool Dead { get; private set; }

    /// <summary>Damage taken, hit point and hit direction.</summary>
    public event Action<float, Vector3, Vector3> Damaged;
    public event Action Died;

    void Awake() => Health = maxHealth;

    /// <summary>Back to full health and alive (used when a creature resets on respawn).</summary>
    public void Restore() { Health = maxHealth; Dead = false; }

    /// <summary>Applies one hit. Returns true if this hit destroyed or killed it.</summary>
    public bool TakeHit(float damage, Vector3 point, Vector3 direction)
    {
        if (Dead || damage <= 0f) return false;
        Health = Mathf.Max(0f, Health - damage);
        Damaged?.Invoke(damage, point, direction);
        if (Health > 0f) return false;
        Dead = true;
        Died?.Invoke();
        return true;
    }
}
