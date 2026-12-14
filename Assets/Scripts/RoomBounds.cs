using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Keeps grabbable objects inside the room. If one ends up outside the room box while nobody is
/// holding it (thrown out the door, or let go of through a wall or window), it is put back where
/// it last was inside the room. The box is centred on this transform.
/// </summary>
public class RoomBounds : MonoBehaviour
{
    [SerializeField, Tooltip("Inside size of the room, in metres.")]
    private Vector3 size = new Vector3(5f, 2.8f, 6f);

    private XRGrabInteractable[] grabbables;
    private Pose[] lastInside;

    private void Start()
    {
        grabbables = FindObjectsByType<XRGrabInteractable>(FindObjectsSortMode.None);
        lastInside = new Pose[grabbables.Length];
        for (int i = 0; i < grabbables.Length; i++)
            lastInside[i] = new Pose(grabbables[i].transform.position, grabbables[i].transform.rotation);
    }

    private void FixedUpdate()
    {
        var room = new Bounds(transform.position, size);

        for (int i = 0; i < grabbables.Length; i++)
        {
            XRGrabInteractable item = grabbables[i];
            if (item == null) continue;

            Transform t = item.transform;
            if (room.Contains(t.position))
                lastInside[i] = new Pose(t.position, t.rotation);
            else if (!item.isSelected)
                PutBack(item, lastInside[i]);
        }
    }

    private static void PutBack(XRGrabInteractable item, Pose pose)
    {
        if (item.TryGetComponent(out Rigidbody body) && !body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        item.transform.SetPositionAndRotation(pose.position, pose.rotation);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(transform.position, size);
    }
}
