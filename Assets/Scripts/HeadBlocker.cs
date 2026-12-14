using Unity.XR.CoreUtils;
using UnityEngine;

/// <summary>
/// Stops the player's head from going through walls and furniture when they physically walk or
/// lean in room-scale VR. When the head overlaps a solid object, the whole rig is pushed back out
/// sideways. Put this on the XR Origin.
/// Objects with a Rigidbody (grabbables, the door) and seats don't push the head.
/// </summary>
[RequireComponent(typeof(XROrigin))]
public class HeadBlocker : MonoBehaviour
{
    [SerializeField, Tooltip("How close the head may get to walls and objects, in metres.")]
    private float headRadius = 0.15f;
    [SerializeField] private LayerMask blockingLayers = ~0;

    private const int IgnoreRaycastLayer = 2;

    private readonly Collider[] hits = new Collider[16];
    private Transform head;
    private SphereCollider probe;

    private void Awake()
    {
        head = GetComponent<XROrigin>().Camera.transform;

        // Sphere used only to measure how far the head is inside something.
        var probeObject = new GameObject("Head Probe") { layer = IgnoreRaycastLayer };
        probe = probeObject.AddComponent<SphereCollider>();
        probe.isTrigger = true;
        probe.radius = headRadius;
    }

    private void OnDestroy()
    {
        if (probe != null) Destroy(probe.gameObject);
    }

    private void LateUpdate()
    {
        Vector3 headPosition = head.position;
        probe.transform.position = headPosition;

        int count = Physics.OverlapSphereNonAlloc(headPosition, headRadius, hits, blockingLayers, QueryTriggerInteraction.Ignore);
        Vector3 push = Vector3.zero;

        for (int i = 0; i < count; i++)
        {
            Collider wall = hits[i];
            if (!BlocksHead(wall)) continue;

            if (Physics.ComputePenetration(probe, headPosition, Quaternion.identity,
                    wall, wall.transform.position, wall.transform.rotation,
                    out Vector3 direction, out float distance))
            {
                push += direction * distance;
            }
        }

        // Only push sideways, so the floor and ceiling never lift or sink the player.
        push.y = 0f;
        transform.position += push;
    }

    private bool BlocksHead(Collider other)
    {
        if (other == probe || other.transform.IsChildOf(transform)) return false;
        if (other.attachedRigidbody != null) return false;
        return other.GetComponentInParent<Seat>() == null;
    }
}
