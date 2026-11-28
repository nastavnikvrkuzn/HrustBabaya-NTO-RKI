using UnityEngine;

public class BrineBuoyancy : MonoBehaviour
{
    [Header("Вязкость рассола (чем больше, тем медленнее тонет)")]
    [Range(0f, 15f)]
    public float brineViscosity = 6f;

    [Tooltip("Сопротивление вращению в воде")]
    [Range(0f, 10f)]
    public float rotationDamping = 4f;

    private void OnTriggerStay(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;
        if (rb == null) return;

        rb.linearDamping = brineViscosity;
        rb.angularDamping = rotationDamping;
    }

    private void OnTriggerExit(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;
        if (rb != null)
        {
            rb.linearDamping = 0f;
            rb.angularDamping = 0.05f;
        }
    }
}
