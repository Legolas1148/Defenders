// 13-12-2025 AI-Tag
// This was created with the help of Assistant, a Unity Artificial Intelligence product.

using Photon.Pun;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target; // Assign the InterceptorShip(Clone) transform here
    public Vector3 offset = new Vector3(0, 1, -10); // Adjust the offset as needed
    [Tooltip("Use the target's local orientation when applying the offset.")]
    public bool offsetInLocalSpace = true;
    [Tooltip("Seconds between attempts to find the local ship when no target is assigned.")]
    public float requeryInterval = 0.5f;

    float nextQueryTime;

    void LateUpdate()
    {
        if (target == null && Time.time >= nextQueryTime)
        {
            nextQueryTime = Time.time + requeryInterval;
            TryAssignLocalShip();
        }

        if (target == null) return;

        Vector3 desiredPosition = offsetInLocalSpace ? target.TransformPoint(offset) : target.position + offset;
        transform.position = desiredPosition;
        transform.rotation = target.rotation;
    }

    void TryAssignLocalShip()
    {
        var controllers = FindObjectsOfType<PlayerController>();
        foreach (var controller in controllers)
        {
            var view = controller.GetComponent<PhotonView>();
            if (view != null && view.IsMine)
            {
                target = controller.transform;
                return;
            }
        }
    }
}
