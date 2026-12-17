using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 11f, -9f);
    [SerializeField] private float smoothTime = 0.12f;
    [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1f, 0f);

    private Vector3 velocity;
    private Quaternion fixedRotation;

    private void Start()
    {
        if (target == null) return;
        transform.position = target.position + offset;
        transform.LookAt(target.position + lookOffset);
        fixedRotation = transform.rotation;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPos = target.position + offset;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, smoothTime);
        transform.rotation = fixedRotation;
    }
}