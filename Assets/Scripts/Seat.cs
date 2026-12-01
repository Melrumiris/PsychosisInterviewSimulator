using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// <summary>
/// Makes a chair sittable: teleporting onto it (via its TeleportationAnchor) places the player
/// on the seat facing the anchor's forward. The player's body ignores the chair's colliders
/// so it isn't pushed off the seat. Plays a sitting-down sound once the player lands on it.
/// </summary>
[RequireComponent(typeof(TeleportationAnchor))]
public class Seat : MonoBehaviour
{
    [Tooltip("One of these is played each time the player sits down; they rotate so repeats are rare.")]
    [SerializeField] private AudioClip[] sitClips;
    [SerializeField, Range(0f, 1f)] private float sitVolume = 0.6f;
    [SerializeField, Range(0f, 0.3f)] private float pitchJitter = 0.06f;

    /// <summary>True from the moment a teleport onto any seat is requested until it has happened.</summary>
    public static bool IsPlayerTeleportingToSeat => pendingSeats > 0;

    private static int pendingSeats;

    // Statics survive between play sessions when domain reload is turned off.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => pendingSeats = 0;

    private TeleportationAnchor anchor;
    private TeleportationProvider provider;
    private ClipShuffler sitSounds;
    private bool sitPending;

    private void Awake()
    {
        anchor = GetComponent<TeleportationAnchor>();
        sitSounds = new ClipShuffler(sitClips);
    }

    private void OnEnable()
    {
        anchor.teleporting.AddListener(OnTeleportingHere);
    }

    private void OnDisable()
    {
        anchor.teleporting.RemoveListener(OnTeleportingHere);
        ClearPending();
    }

    private void Start()
    {
        var origin = FindAnyObjectByType<XROrigin>();
        var body = origin != null ? origin.GetComponentInChildren<CharacterController>() : null;
        if (body == null) return;

        foreach (var col in GetComponentsInChildren<Collider>())
            Physics.IgnoreCollision(body, col);
    }

    // The teleport is requested here but carried out later (after the fade), so wait for it.
    private void OnTeleportingHere(TeleportingEventArgs args)
    {
        if (sitPending) return;
        provider = anchor.teleportationProvider != null
            ? anchor.teleportationProvider
            : FindAnyObjectByType<TeleportationProvider>();
        if (provider == null) return;

        sitPending = true;
        pendingSeats++;
        provider.locomotionEnded += OnTeleportFinished;
    }

    private void OnTeleportFinished(LocomotionProvider _)
    {
        ClearPending();
        SfxPlayer.PlayAt(sitSounds.Next(), transform.position, sitVolume, pitchJitter);
    }

    private void ClearPending()
    {
        if (!sitPending) return;
        sitPending = false;
        pendingSeats--;
        if (provider != null) provider.locomotionEnded -= OnTeleportFinished;
    }
}
