using UnityEngine;

public class ShipMovement : MonoBehaviour
{
    [Header("Translation")]
    public float accel = 20f;
    public float strafeAccel = 18f;
    public float verticalAccel = 18f;
    [Header("Rotation")]
    public float pitchTorque = 6f;
    public float turnTorque = 8f;
    public float rollTorque = 6f;
    public float maxSpeed = 18f;
    [SerializeField]
    Rigidbody rb;
    public Rigidbody Body => rb;
    Vector3 translationInput;
    Vector3 rotationInput;

    void Awake()
    {
        if (rb == null && !TryGetComponent(out rb))
            rb = GetComponentInChildren<Rigidbody>() ?? GetComponentInParent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError($"ShipMovement requires a Rigidbody on {name} or its hierarchy.");
            enabled = false;
        }
    }

    public void SetInput(Vector3 translation, Vector3 rotation)
    {
        translationInput = new Vector3(
            Mathf.Clamp(translation.x, -1f, 1f),
            Mathf.Clamp(translation.y, -1f, 1f),
            Mathf.Clamp(translation.z, -1f, 1f));

        rotationInput = new Vector3(
            Mathf.Clamp(rotation.x, -1f, 1f),
            Mathf.Clamp(rotation.y, -1f, 1f),
            Mathf.Clamp(rotation.z, -1f, 1f));
    }

    void FixedUpdate()
    {
        if (!enabled || rb == null) return;

        Vector3 localForce = new Vector3(
            translationInput.x * strafeAccel,
            translationInput.y * verticalAccel,
            translationInput.z * accel);
        Vector3 worldForce = rb.transform.TransformDirection(localForce);
        rb.AddForce(worldForce, ForceMode.Acceleration);

        Vector3 localTorque = new Vector3(
            rotationInput.x * pitchTorque,
            rotationInput.y * turnTorque,
            rotationInput.z * rollTorque);
        Vector3 worldTorque = rb.transform.TransformDirection(localTorque);
        rb.AddTorque(worldTorque, ForceMode.Acceleration);

        if (rb.linearVelocity.magnitude > maxSpeed)
            rb.linearVelocity = rb.linearVelocity.normalized * maxSpeed;
    }
}
