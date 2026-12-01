using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Door that is moved by its handle. Put this on the hinge pivot (the door panel extends along
/// the pivot's local +X when closed). When released it keeps swinging with the speed it was
/// moving at, slows down from friction, and latches shut only if it swings into the frame.
/// </summary>
public class HingedDoor : MonoBehaviour
{
    [SerializeField] private XRBaseInteractable handle;
    [SerializeField] private float minAngle = 0f;
    [SerializeField] private float maxAngle = 100f;

    [Header("Inertia")]
    [Tooltip("How quickly a released door slows down, in degrees per second squared.")]
    [SerializeField] private float friction = 90f;
    [Tooltip("Fastest the door can swing after being let go, in degrees per second.")]
    [SerializeField] private float maxSpeed = 360f;
    [Tooltip("Fraction of speed kept when the door hits the fully-open stop.")]
    [Range(0f, 1f)] [SerializeField] private float stopBounce = 0.2f;
    [Tooltip("A door swinging shut latches once it gets this close to the frame.")]
    [SerializeField] private float latchAngle = 3f;

    [Header("Sound")]
    [Tooltip("Played when the door is pulled out of its latch.")]
    [SerializeField] private AudioClip[] openClips;
    [Tooltip("Played when the door latches shut; louder the faster it swings in.")]
    [SerializeField] private AudioClip[] closeClips;
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.8f;
    [Tooltip("Closing speed (degrees per second) that plays the close sound at full volume.")]
    [SerializeField, Min(1f)] private float fullVolumeCloseSpeed = 180f;
    [SerializeField, Range(0f, 0.3f)] private float soundPitchJitter = 0.06f;

    [Header("Creak while swinging")]
    [Tooltip("Mild hinge/wood creaks played while the door swings, away from the frame.")]
    [SerializeField] private AudioClip[] creakClips;
    [SerializeField, Range(0f, 1f)] private float creakVolume = 0.25f;
    [Tooltip("Swing speed (degrees per second) needed before the door creaks.")]
    [SerializeField, Min(0f)] private float minCreakSpeed = 12f;
    [Tooltip("Swing speed (degrees per second) at which creaks reach full creak volume.")]
    [SerializeField, Min(1f)] private float fullCreakSpeed = 120f;
    [Tooltip("No creaks this close to the frame, where the open/close sounds play instead.")]
    [SerializeField, Min(0f)] private float creakFreeAngle = 8f;
    [Tooltip("Random pause between one creak ending and the next starting, in seconds.")]
    [SerializeField] private Vector2 creakGap = new Vector2(0.05f, 0.5f);

    // The door counts as opened once it is this far past the frame, so a hand jittering
    // at the frame doesn't retrigger the open/close sounds.
    private const float OpenSoundAngle = 1.5f;
    // Distance within which door sounds play at full volume; they fade gently beyond it so
    // the door stays clearly audible from across the room.
    private const float SoundMinDistance = 2f;

    private Quaternion closedRotation;
    private IXRSelectInteractor holder;
    private float grabOffset;
    private bool isShut = true;
    private ClipShuffler openSounds;
    private ClipShuffler closeSounds;
    private ClipShuffler creakSounds;
    private float nextCreakTime;

    public float Angle { get; private set; }
    public float Velocity { get; private set; }
    public bool IsHeld => holder != null;
    public bool IsLatched => Angle == 0f && Velocity == 0f;

    private void Awake()
    {
        closedRotation = transform.localRotation;
        openSounds = new ClipShuffler(openClips);
        closeSounds = new ClipShuffler(closeClips);
        creakSounds = new ClipShuffler(creakClips);
    }

    private void OnEnable()
    {
        if (handle == null) return;
        handle.selectEntered.AddListener(OnGrab);
        handle.selectExited.AddListener(OnRelease);
    }

    private void OnDisable()
    {
        if (handle == null) return;
        handle.selectEntered.RemoveListener(OnGrab);
        handle.selectExited.RemoveListener(OnRelease);
    }

    private void OnGrab(SelectEnterEventArgs args)
    {
        holder = args.interactorObject;
        grabOffset = Angle - AngleTowards(HolderPosition());
        Velocity = 0f;
    }

    private void OnRelease(SelectExitEventArgs args)
    {
        if (args.interactorObject != holder) return;
        holder = null;
        // Velocity keeps whatever the hand was doing; Update carries the swing on from here.
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // Closing speed as the door approaches the frame, before a latch zeroes it.
        float closingSpeed = Mathf.Max(0f, -Velocity);
        Swing(dt);
        UpdateLatchSounds(closingSpeed);
        UpdateCreak();
    }

    private void Swing(float dt)
    {
        if (holder != null)
        {
            float previous = Angle;
            SetAngle(AngleTowards(HolderPosition()) + grabOffset);
            // Smoothed so a single jittery frame doesn't decide the throw speed.
            float measured = Mathf.Clamp((Angle - previous) / dt, -maxSpeed, maxSpeed);
            Velocity = Mathf.Lerp(Velocity, measured, 0.5f);
            return;
        }

        if (Velocity == 0f) return;

        float next = Angle + Velocity * dt;
        Velocity = Mathf.MoveTowards(Velocity, 0f, friction * dt);

        if (Velocity <= 0f && next <= minAngle + latchAngle)
        {
            // Swung into the frame: latch shut.
            Velocity = 0f;
            SetAngle(minAngle);
        }
        else if (next >= maxAngle)
        {
            Velocity = -Mathf.Abs(Velocity) * stopBounce;
            SetAngle(maxAngle);
        }
        else
        {
            SetAngle(next);
        }
    }

    private void UpdateLatchSounds(float closingSpeed)
    {
        if (isShut && Angle > minAngle + OpenSoundAngle)
        {
            isShut = false;
            SfxPlayer.PlayAt(openSounds.Next(), HandlePosition(), soundVolume * Random.Range(0.85f, 1f), soundPitchJitter, SoundMinDistance);
            // Let the open sound breathe before the hinge starts creaking.
            nextCreakTime = Time.time + 0.4f;
        }
        else if (!isShut && Angle <= minAngle)
        {
            isShut = true;
            float loudness = Mathf.Lerp(0.6f, 1f, closingSpeed / fullVolumeCloseSpeed);
            SfxPlayer.PlayAt(closeSounds.Next(), HandlePosition(), soundVolume * loudness * Random.Range(0.85f, 1f), soundPitchJitter, SoundMinDistance);
        }
    }

    // Mild creaks while the door swings mid-way, back to back with small random pauses.
    private void UpdateCreak()
    {
        if (creakSounds.IsEmpty || Time.time < nextCreakTime) return;

        float speed = Mathf.Abs(Velocity);
        if (speed < minCreakSpeed || Angle < minAngle + creakFreeAngle) return;

        float strength = Mathf.InverseLerp(minCreakSpeed, fullCreakSpeed, speed);
        var clip = creakSounds.Next();
        // Slow swings creak a little lower and softer than fast ones.
        float pitch = Mathf.Lerp(0.9f, 1.08f, strength) + Random.Range(-0.06f, 0.06f);
        float volume = creakVolume * Mathf.Lerp(0.35f, 1f, strength) * Random.Range(0.75f, 1f);
        SfxPlayer.PlayAtPitch(clip, transform.position, volume, pitch, SoundMinDistance);

        nextCreakTime = Time.time + clip.length / pitch + Random.Range(creakGap.x, creakGap.y);
    }

    private Vector3 HandlePosition() => handle != null ? handle.transform.position : transform.position;

    private Vector3 HolderPosition() => holder.GetAttachTransform(handle).position;

    /// <summary>Angle around the hinge, measured from the closed position, pointing at a world position.</summary>
    public float AngleTowards(Vector3 worldPoint)
    {
        Vector3 local = transform.parent != null ? transform.parent.InverseTransformPoint(worldPoint) : worldPoint;
        Vector3 offset = local - transform.localPosition;
        offset.y = 0f;
        return Vector3.SignedAngle(closedRotation * Vector3.right, offset, Vector3.up);
    }

    public void SetAngle(float angle)
    {
        Angle = Mathf.Clamp(angle, minAngle, maxAngle);
        transform.localRotation = Quaternion.AngleAxis(Angle, Vector3.up) * closedRotation;
    }
}
