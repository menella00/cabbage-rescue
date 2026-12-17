using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Настройки движения")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float rotationSpeed = 12f;
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Animator animator;

    public bool CanMove { get; set; } = false;

    private Vector3 inputDirection;

    private void Awake()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody>();

        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (rb != null)
        {
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.constraints = RigidbodyConstraints.FreezePositionY
                           | RigidbodyConstraints.FreezeRotationX
                           | RigidbodyConstraints.FreezeRotationZ;
        }
    }

    private void Update()
    {
        if (!CanMove)
        {
            inputDirection = Vector3.zero;
            UpdateAnimation(false);
            return;
        }

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");
        Vector3 raw = new Vector3(horizontal, 0f, vertical);
        inputDirection = raw.sqrMagnitude > 1f ? raw.normalized : raw;

        UpdateAnimation(inputDirection.sqrMagnitude > 0.01f);
    }

    private void FixedUpdate()
    {
        if (rb == null) return;

        rb.angularVelocity = Vector3.zero;

        Vector3 targetVelocity = CanMove ? inputDirection * moveSpeed : Vector3.zero;

#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = new Vector3(targetVelocity.x, 0f, targetVelocity.z);
#else
        rb.velocity = new Vector3(targetVelocity.x, 0f, targetVelocity.z);
#endif

        if (CanMove && inputDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(inputDirection, Vector3.up);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, targetRot, rotationSpeed * Time.fixedDeltaTime));
        }
    }

    private void UpdateAnimation(bool isMoving)
    {
        if (animator != null)
        {
            animator.SetBool("IsMoving", isMoving);
        }
    }
}