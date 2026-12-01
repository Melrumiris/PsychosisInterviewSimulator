using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

/// <summary>
/// Fades the player's view to black while a teleport happens, then back in at the destination.
/// The teleport is held back (via <see cref="TeleportationProvider.delayTime"/>) until the screen
/// is fully black, so the player never sees the jump itself.
/// </summary>
public class TeleportFader : MonoBehaviour
{
    [SerializeField, Tooltip("Teleportation provider to listen to. Found automatically if left empty.")]
    private TeleportationProvider teleportationProvider;

    [SerializeField, Tooltip("Camera the fade is drawn in front of. Uses Camera.main if left empty.")]
    private Camera targetCamera;

    [SerializeField, Min(0f)] private float fadeOutDuration = 0.4f;
    [SerializeField, Min(0f)] private float fadeInDuration = 0.4f;
    [SerializeField] private Color fadeColor = Color.black;

    private CanvasGroup fadeGroup;
    private Coroutine fadeRoutine;

    private void Awake()
    {
        if (teleportationProvider == null)
            teleportationProvider = FindAnyObjectByType<TeleportationProvider>();
        if (targetCamera == null)
            targetCamera = Camera.main;

        if (teleportationProvider == null || targetCamera == null)
        {
            Debug.LogError($"{nameof(TeleportFader)} needs a TeleportationProvider and a camera.", this);
            enabled = false;
            return;
        }

        // Teleport only once the screen is fully black.
        teleportationProvider.delayTime = fadeOutDuration;
        fadeGroup = CreateFadeOverlay();
    }

    private void OnEnable()
    {
        if (teleportationProvider == null) return;
        teleportationProvider.locomotionStateChanged += OnLocomotionStateChanged;
        teleportationProvider.locomotionEnded += OnTeleportFinished;
    }

    private void OnDisable()
    {
        if (teleportationProvider == null) return;
        teleportationProvider.locomotionStateChanged -= OnLocomotionStateChanged;
        teleportationProvider.locomotionEnded -= OnTeleportFinished;
    }

    // Preparing is the delay window before the provider moves the player.
    private void OnLocomotionStateChanged(LocomotionProvider _, LocomotionState state)
    {
        if (state == LocomotionState.Preparing)
            FadeTo(1f, fadeOutDuration);
    }

    // Raised after the move has been applied, so the player is already at the destination.
    private void OnTeleportFinished(LocomotionProvider _) => FadeTo(0f, fadeInDuration);

    private void FadeTo(float targetAlpha, float duration)
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Fade(targetAlpha, duration));
    }

    private IEnumerator Fade(float targetAlpha, float duration)
    {
        float startAlpha = fadeGroup.alpha;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            fadeGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t / duration);
            yield return null;
        }
        fadeGroup.alpha = targetAlpha;
        fadeRoutine = null;
    }

    /// <summary>
    /// Builds a full-view colored panel rendered just past the camera's near plane.
    /// Screen Space - Camera is used because Screen Space - Overlay canvases don't render in VR.
    /// </summary>
    private CanvasGroup CreateFadeOverlay()
    {
        var overlay = new GameObject("TeleportFadeOverlay", typeof(Canvas), typeof(CanvasGroup));
        overlay.transform.SetParent(transform, false);

        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = targetCamera;
        canvas.planeDistance = targetCamera.nearClipPlane + 0.01f;
        canvas.sortingOrder = short.MaxValue;

        var panel = new GameObject("Panel", typeof(Image));
        panel.transform.SetParent(overlay.transform, false);
        var rect = (RectTransform)panel.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = panel.GetComponent<Image>();
        image.color = fadeColor;
        image.raycastTarget = false;

        var group = overlay.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        return group;
    }
}
