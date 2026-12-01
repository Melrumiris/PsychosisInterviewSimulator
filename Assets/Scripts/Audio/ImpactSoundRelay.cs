using UnityEngine;

/// <summary>
/// Added at runtime by <see cref="DropSounds"/> to each grabbable object; forwards its
/// collisions so the object can play an impact sound.
/// </summary>
[DisallowMultipleComponent]
public class ImpactSoundRelay : MonoBehaviour
{
    private DropSounds owner;
    private float cooldown;
    private float nextAllowedTime;

    public void Init(DropSounds dropSounds, float soundCooldown)
    {
        owner = dropSounds;
        cooldown = soundCooldown;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (owner == null || Time.time < nextAllowedTime) return;
        nextAllowedTime = Time.time + cooldown;
        owner.OnImpact(collision);
    }
}
