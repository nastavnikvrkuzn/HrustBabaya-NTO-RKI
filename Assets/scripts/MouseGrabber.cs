using UnityEngine;

public class MouseGrabber : MonoBehaviour
{
    public LayerMask grabLayer;
    public float moveSpeed = 25f;

    private Rigidbody grabbedRb;
    private Camera cam;
    private float zDistance;

    void Start()
    {
        cam = GetComponent<Camera>();
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);

            if (Physics.Raycast(ray, out RaycastHit hit, 100f, grabLayer, QueryTriggerInteraction.Ignore))
            {
                if (hit.rigidbody != null)
                {
                    grabbedRb = hit.rigidbody;
                    grabbedRb.useGravity = false;
                    grabbedRb.linearVelocity = Vector3.zero;
                    grabbedRb.angularVelocity = Vector3.zero;

                    zDistance = cam.WorldToScreenPoint(grabbedRb.position).z;
                }
            }
        }

        if (Input.GetMouseButton(0) && grabbedRb != null)
        {
            Vector3 mouseScreenPos = new Vector3(Input.mousePosition.x, Input.mousePosition.y, zDistance);
            Vector3 targetPos = cam.ScreenToWorldPoint(mouseScreenPos);

            grabbedRb.MovePosition(Vector3.Lerp(grabbedRb.position, targetPos, moveSpeed * Time.deltaTime));
        }

        if (Input.GetMouseButtonUp(0) && grabbedRb != null)
        {
            grabbedRb.useGravity = true;
            grabbedRb = null;
        }
    }
}
