using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// <summary>
/// Soft footsteps on the wooden floor. Follows the player's head across the floor, so steps play
/// both when they walk around for real and when they move with the thumbstick. Swaying or
/// leaning in place stays silent because steps need a sustained walking speed. Teleporting
/// plays a couple of steps, as if the player walked there, except when teleporting onto a
/// seat (the seat plays its own sound). No steps play while seated.
/// </summary>
public class FootstepAudio : MonoBehaviour
{
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField, Range(0f, 1f)] private float volume = 0.25f;
    [Tooltip("Each step is played up to this fraction quieter, so steps don't all hit the same level.")]
    [SerializeField, Range(0f, 0.6f)] private float volumeVariation = 0.3f;
    [SerializeField, Range(0f, 0.3f)] private float pitchJitter = 0.1f;

    [Header("Walking")]
    [Tooltip("Distance the head travels across the floor between two steps, in meters.")]
    [SerializeField, Min(0.1f)] private float strideLength = 0.65f;
    [Tooltip("Head speed across the floor (m/s) below which the player counts as standing still.")]
    [SerializeField, Min(0f)] private float minWalkSpeed = 0.35f;
    [Tooltip("How quickly the measured walking speed follows the head. Lower ignores more sway.")]
    [SerializeField, Min(0.1f)] private float speedSmoothing = 6f;

    [Header("Teleport")]
    [SerializeField, Min(0)] private int stepsPerTeleport = 2;
    [SerializeField, Min(0.05f)] private float teleportStepInterval = 0.28f;

    [Tooltip("Found automatically if left empty.")]
    [SerializeField] private XROrigin origin;
    [Tooltip("Found automatically if left empty.")]
    [SerializeField] private TeleportationProvider teleportationProvider;

    // Moves larger than this in one frame are teleports or snaps, not walking.
    private const float MaxWalkStepPerFrame = 0.5f;
    // Moving the rig this far (thumbstick) after sitting down counts as getting up.
    private const float StandUpDistance = 0.3f;

    private AudioSource source;
    private ClipShuffler steps;
    private Transform head;
    private Vector3 lastHeadPosition;
    private Vector3 lastRigPosition;
    private float smoothedSpeed;
    private float distanceSinceStep;
    private bool walking;
    private bool seated;
    private bool teleportGoesToSeat;
    private float rigMovedWhileSeated;
    private Coroutine teleportSteps;

    private void Awake()
    {
        if (origin == null) origin = FindAnyObjectByType<XROrigin>();
        if (teleportationProvider == null) teleportationProvider = FindAnyObjectByType<TeleportationProvider>();
        if (origin != null && origin.Camera != null) head = origin.Camera.transform;

        steps = new ClipShuffler(footstepClips);
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // At the player's own feet.
    }

    private void OnEnable()
    {
        ResetTracking();
        if (teleportationProvider == null) return;
        teleportationProvider.locomotionStateChanged += OnTeleportStateChanged;
        teleportationProvider.locomotionEnded += OnTeleportFinished;
    }

    private void OnDisable()
    {
        if (teleportationProvider == null) return;
        teleportationProvider.locomotionStateChanged -= OnTeleportStateChanged;
        teleportationProvider.locomotionEnded -= OnTeleportFinished;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (head == null || dt <= 0f) return;

        Vector3 headDelta = Flat(head.position - lastHeadPosition);
        Vector3 rigDelta = Flat(origin.Origin.transform.position - lastRigPosition);
        lastHeadPosition = head.position;
        lastRigPosition = origin.Origin.transform.position;

        float moved = headDelta.magnitude;
        if (moved > MaxWalkStepPerFrame || teleportSteps != null || IsTeleporting())
        {
            StopWalking();
            return;
        }

        if (seated)
        {
            // Looking around or leaning while seated isn't walking; driving away with the stick is.
            rigMovedWhileSeated += rigDelta.magnitude;
            if (rigMovedWhileSeated < StandUpDistance)
            {
                StopWalking();
                return;
            }
            seated = false;
        }

        smoothedSpeed = Mathf.Lerp(smoothedSpeed, moved / dt, 1f - Mathf.Exp(-speedSmoothing * dt));
        if (smoothedSpeed < minWalkSpeed)
        {
            // Keep the smoothed speed: it has to build up across frames to detect walking.
            walking = false;
            distanceSinceStep = 0f;
            return;
        }

        if (!walking)
        {
            // The first step lands shortly after starting to move, not a full stride later.
            walking = true;
            distanceSinceStep = strideLength * 0.6f;
        }

        distanceSinceStep += moved;
        if (distanceSinceStep >= strideLength)
        {
            distanceSinceStep -= strideLength;
            PlayStep();
        }
    }

    private void OnTeleportStateChanged(LocomotionProvider _, LocomotionState state)
    {
        if (state != LocomotionState.Preparing) return;

        // The seat registers itself when the teleport is requested, which is before this state.
        teleportGoesToSeat = Seat.IsPlayerTeleportingToSeat;
        if (teleportGoesToSeat || stepsPerTeleport == 0) return;

        if (teleportSteps != null) StopCoroutine(teleportSteps);
        teleportSteps = StartCoroutine(PlayTeleportSteps());
    }

    private void OnTeleportFinished(LocomotionProvider _)
    {
        seated = teleportGoesToSeat;
        rigMovedWhileSeated = 0f;
        ResetTracking();
    }

    private IEnumerator PlayTeleportSteps()
    {
        for (int i = 0; i < stepsPerTeleport; i++)
        {
            PlayStep();
            yield return new WaitForSeconds(teleportStepInterval);
        }
        teleportSteps = null;
    }

    private bool IsTeleporting() =>
        teleportationProvider != null && teleportationProvider.locomotionState.IsActive();

    private void StopWalking()
    {
        walking = false;
        smoothedSpeed = 0f;
        distanceSinceStep = 0f;
    }

    private void ResetTracking()
    {
        StopWalking();
        if (head != null) lastHeadPosition = head.position;
        if (origin != null) lastRigPosition = origin.Origin.transform.position;
    }

    private void PlayStep()
    {
        var clip = steps.Next();
        if (clip == null) return;
        source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        source.PlayOneShot(clip, volume * (1f - Random.Range(0f, volumeVariation)));
    }

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
