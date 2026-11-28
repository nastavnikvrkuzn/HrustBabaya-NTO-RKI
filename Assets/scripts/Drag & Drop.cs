using UnityEngine;

public class DragObject : MonoBehaviour
{
    [Header("Настройки перетаскивания")]
    public float liftHeight = 1.5f;
    public float moveSpeed = 15f;

    private Rigidbody rb;
    private Camera mainCamera;
    private bool isDragging = false;
    private float startY;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        mainCamera = Camera.main;
        startY = transform.position.y;
    }

    private void OnMouseDown()
    {
        isDragging = true;

        if (rb != null)
        {
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    private void OnMouseDrag()
    {
        if (!isDragging) return;

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

        Plane dragPlane = new Plane(Vector3.up, new Vector3(0, startY + liftHeight, 0));

        if (dragPlane.Raycast(ray, out float distance))
        {
            Vector3 targetPosition = ray.GetPoint(distance);
            transform.position = Vector3.Lerp(transform.position, targetPosition, moveSpeed * Time.deltaTime);
        }
    }

    private void OnMouseUp()
    {
        isDragging = false;

        if (rb != null)
        {
            rb.useGravity = true;
        }
    }
}
