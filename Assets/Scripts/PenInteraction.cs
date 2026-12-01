using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// The pen grabs like every other object (hold grip to carry it), plus:
/// - Pick up button (default: thumbstick / trackpad press) while a hand is on or pointing at the
///   pen, or already carrying it: the hand keeps holding the pen without needing grip.
///   Press it again to let go.
/// - Click button: the controller's Activate input (the trigger on every XR controller) clicks
///   the pen while it is held. Using XRI's Activate keeps it working with any rebinding.
/// Both buttons exist on Quest, Index, Vive, Windows MR and Pico controllers
/// (the thumbstick press is the trackpad press on controllers that have a trackpad).
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class PenInteraction : MonoBehaviour
{
    public enum PickupButton { ThumbstickPress, PrimaryButton, SecondaryButton, None }

    [Header("Pick up and keep holding")]
    [Tooltip("Pressing this with a hand on (or pointing at) the pen keeps it in that hand without holding grip. Press again to let go.\n" +
             "Thumbstick press is the trackpad press on trackpad controllers. A/B/X/Y are already used for talking, saving and ending.")]
    [SerializeField] private PickupButton pickupButton = PickupButton.ThumbstickPress;

#if ENABLE_INPUT_SYSTEM
    [Header("Keyboard (testing without a headset)")]
    [Tooltip("Same as the pickup button. The pickup button is read straight from real controllers, so it does nothing in the XR Interaction Simulator.")]
    [SerializeField] private Key pickupKey = Key.F2;
    [Tooltip("Clicks the pen while it is held, without having to pick the right simulated controller's trigger.")]
    [SerializeField] private Key clickKey = Key.F3;
#endif

    [Header("Clicking (trigger / Activate)")]
    [Tooltip("One of these plays per click; they rotate so repeats are rare.")]
    [SerializeField] private AudioClip[] clickClips;
    [SerializeField, Range(0f, 1f)] private float clickVolume = 0.5f;
    [SerializeField, Range(0f, 0.3f)] private float clickPitchJitter = 0.05f;
    [SerializeField, Range(0f, 1f)] private float hapticAmplitude = 0.15f;
    [SerializeField, Min(0f)] private float hapticDuration = 0.03f;

    private XRGrabInteractable grab;
    private ClipShuffler clicks;
    private XRBaseInteractor keptBy;
    private bool endingKeep;
    private bool leftWasPressed;
    private bool rightWasPressed;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        clicks = new ClipShuffler(clickClips);
    }

    private void OnEnable()
    {
        grab.activated.AddListener(OnActivated);
        grab.selectExited.AddListener(OnReleased);
        // Don't treat a button already held down when the scene starts as a press.
        leftWasPressed = PickupPressed(XRNode.LeftHand);
        rightWasPressed = PickupPressed(XRNode.RightHand);
    }

    private void OnDisable()
    {
        grab.activated.RemoveListener(OnActivated);
        grab.selectExited.RemoveListener(OnReleased);
        StopKeeping();
    }

    private void Update()
    {
        if (pickupButton != PickupButton.None)
        {
            CheckPickupButton(XRNode.LeftHand, InteractorHandedness.Left, ref leftWasPressed);
            CheckPickupButton(XRNode.RightHand, InteractorHandedness.Right, ref rightWasPressed);
        }
        CheckKeyboard();
    }

    private void CheckKeyboard()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (pickupKey != Key.None && keyboard[pickupKey].wasPressedThisFrame)
        {
            if (keptBy != null)
            {
                StopKeeping();
            }
            else
            {
                // Whichever hand is carrying or touching/pointing at the pen; right hand first.
                var interactor = FindInteractor(InteractorHandedness.Right) ?? FindInteractor(InteractorHandedness.Left);
                if (interactor != null) StartKeeping(interactor);
            }
        }

        if (clickKey != Key.None && keyboard[clickKey].wasPressedThisFrame && grab.isSelected)
            Click(grab.interactorsSelecting[0].handedness);
#endif
    }

    private void CheckPickupButton(XRNode node, InteractorHandedness hand, ref bool wasPressed)
    {
        bool pressed = PickupPressed(node);
        bool justPressed = pressed && !wasPressed;
        wasPressed = pressed;
        if (!justPressed) return;

        // Second press with the hand that keeps the pen: let go.
        if (keptBy != null && keptBy.handedness == hand)
        {
            StopKeeping();
            return;
        }

        var interactor = FindInteractor(hand);
        if (interactor != null) StartKeeping(interactor);
    }

    /// <summary>
    /// The hand's interactor that is already carrying the pen, or else one that is touching or
    /// pointing at it.
    /// </summary>
    private XRBaseInteractor FindInteractor(InteractorHandedness hand)
    {
        foreach (var selecting in grab.interactorsSelecting)
            if (selecting is XRBaseInteractor interactor && interactor.handedness == hand)
                return interactor;

        foreach (var hovering in grab.interactorsHovering)
            if (hovering is XRBaseInteractor interactor && interactor.handedness == hand && interactor is IXRSelectInteractor)
                return interactor;

        return null;
    }

    private void StartKeeping(XRBaseInteractor interactor)
    {
        StopKeeping();
        // A manual interaction keeps the selection regardless of the grip button until ended.
        interactor.StartManualInteraction((IXRSelectInteractable)grab);
        if (interactor.isPerformingManualInteraction)
        {
            keptBy = interactor;
            Buzz(keptBy.handedness);
        }
    }

    private void StopKeeping()
    {
        if (keptBy == null) return;
        var interactor = keptBy;
        keptBy = null;
        if (interactor.isPerformingManualInteraction)
        {
            endingKeep = true;
            interactor.EndManualInteraction();
            endingKeep = false;
        }
    }

    // The other hand grabbing the pen (or anything else) takes it out of the keeping hand;
    // end the manual interaction so that hand goes back to normal grabbing.
    private void OnReleased(SelectExitEventArgs args)
    {
        if (endingKeep || keptBy == null || !ReferenceEquals(args.interactorObject, keptBy)) return;
        StopKeeping();
    }

    private void OnActivated(ActivateEventArgs args) => Click(args.interactorObject.handedness);

    private void Click(InteractorHandedness hand)
    {
        SfxPlayer.PlayAt(clicks.Next(), transform.position, clickVolume * Random.Range(0.85f, 1f), clickPitchJitter,
            minDistance: 0.3f, maxDistance: 5f);
        Buzz(hand);
    }

    private void Buzz(InteractorHandedness hand)
    {
        if (hapticAmplitude <= 0f || hand == InteractorHandedness.None) return;
        var device = InputDevices.GetDeviceAtXRNode(hand == InteractorHandedness.Left ? XRNode.LeftHand : XRNode.RightHand);
        if (device.isValid) device.SendHapticImpulse(0, hapticAmplitude, hapticDuration);
    }

    private bool PickupPressed(XRNode node)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid) return false;

        var usage = pickupButton switch
        {
            PickupButton.PrimaryButton => UnityEngine.XR.CommonUsages.primaryButton,
            PickupButton.SecondaryButton => UnityEngine.XR.CommonUsages.secondaryButton,
            _ => UnityEngine.XR.CommonUsages.primary2DAxisClick,
        };
        return device.TryGetFeatureValue(usage, out bool pressed) && pressed;
    }
}
