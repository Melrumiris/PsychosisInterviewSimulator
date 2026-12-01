using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Gives every grabbable object in the scene a sound for when it is dropped or knocked into
/// something. Loudness follows how hard it hits; gentle touches stay silent.
/// </summary>
public class DropSounds : MonoBehaviour
{
    [SerializeField] private AudioClip[] impactClips;
    [SerializeField, Range(0f, 1f)] private float maxVolume = 0.8f;
    [SerializeField, Range(0f, 0.3f)] private float pitchJitter = 0.1f;

    [Tooltip("Impacts slower than this (m/s) make no sound.")]
    [SerializeField, Min(0f)] private float minImpactSpeed = 0.5f;
    [Tooltip("Impacts at or above this speed (m/s) play at full volume.")]
    [SerializeField, Min(0.1f)] private float fullVolumeSpeed = 4f;
    [Tooltip("Shortest time between two sounds from the same object, so bounces don't stutter.")]
    [SerializeField, Min(0f)] private float cooldown = 0.12f;
    [Tooltip("Ignore impacts this soon after the scene starts, while objects settle.")]
    [SerializeField, Min(0f)] private float startupSilence = 1f;

    private ClipShuffler impacts;

    private void Start()
    {
        impacts = new ClipShuffler(impactClips);

        foreach (var grab in FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None))
        {
            var body = grab.GetComponent<Rigidbody>();
            if (body == null) continue;
            if (!body.TryGetComponent(out ImpactSoundRelay relay))
                relay = body.gameObject.AddComponent<ImpactSoundRelay>();
            relay.Init(this, cooldown);
        }
    }

    internal void OnImpact(Collision collision)
    {
        if (Time.timeSinceLevelLoad < startupSilence) return;

        float speed = collision.relativeVelocity.magnitude;
        if (speed < minImpactSpeed) return;

        float loudness = Mathf.InverseLerp(minImpactSpeed, fullVolumeSpeed, speed);
        Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : collision.transform.position;
        float volume = Mathf.Lerp(0.15f, 1f, loudness) * maxVolume * Random.Range(0.8f, 1f);
        SfxPlayer.PlayAt(impacts.Next(), point, volume, pitchJitter);
    }
}
