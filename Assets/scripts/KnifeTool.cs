using UnityEngine;

public class KnifeTool : MonoBehaviour
{
    [Header("Настройки ножа")]
    public float followStrength = 25f;
    public float maxSpeed = 15f;
    public Vector3 holdRotationOffset = Vector3.zero;
    public AudioClip sliceSound;

    [Header("Параметры долек")]
    public int slicesCount = 15;
    [Tooltip("Множитель толщины (если дольки слишком толстые/тонкие — чуть подстрой)")]
    public float thicknessMultiplier = 0.45f;

    private Camera cam;
    private Rigidbody rb;
    private bool isHeld = false;
    private float zDistance;
    private Vector3 startPosition;
    private Quaternion startRotation;

    void Start()
    {
        cam = Camera.main;
        rb = GetComponent<Rigidbody>();
        startPosition = transform.position;
        startRotation = transform.rotation;

        if (rb != null)
        {
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                {
                    isHeld = true;
                    zDistance = cam.WorldToScreenPoint(transform.position).z;

                    if (rb != null)
                    {
                        rb.useGravity = false;
                        rb.isKinematic = false;
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                    }

                    transform.rotation = startRotation * Quaternion.Euler(holdRotationOffset);
                }
            }
        }

        if (isHeld && Input.GetMouseButtonUp(0))
        {
            isHeld = false;
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.useGravity = true;
            }
            transform.position = startPosition;
            transform.rotation = startRotation;
        }
    }

    void FixedUpdate()
    {
        if (isHeld && rb != null)
        {
            Vector3 mousePos = new Vector3(Input.mousePosition.x, Input.mousePosition.y, zDistance);
            Vector3 targetPos = cam.ScreenToWorldPoint(mousePos);

            Vector3 direction = targetPos - rb.position;
            Vector3 desiredVelocity = direction * followStrength;

            rb.linearVelocity = Vector3.ClampMagnitude(desiredVelocity, maxSpeed);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!isHeld) return;

        if (collision.gameObject.CompareTag("Cucumber") && !collision.gameObject.name.StartsWith("CucumberSlice"))
        {
            SliceCucumber(collision.gameObject);
        }
    }

    void SliceCucumber(GameObject cucumber)
    {
        if (sliceSound != null)
        {
            AudioSource.PlayClipAtPoint(sliceSound, cam.transform.position);
        }

        MeshRenderer origRenderer = cucumber.GetComponentInChildren<MeshRenderer>();
        Material cucumberMat = (origRenderer != null) ? origRenderer.sharedMaterial : null;
        Collider origCollider = cucumber.GetComponent<Collider>();

        Vector3 realSize = Vector3.one * 0.2f;
        if (origRenderer != null)
            realSize = origRenderer.bounds.size;
        else if (origCollider != null)
            realSize = origCollider.bounds.size;

        float cucumberLength = Mathf.Max(realSize.x, realSize.y, realSize.z);
        float cucumberThickness = Mathf.Min(realSize.x, realSize.y, realSize.z);

        if (cucumberThickness < 0.01f) cucumberThickness = 0.2f;

        float autoRadius = cucumberThickness;
        float autoThickness = (cucumberLength / slicesCount) * thicknessMultiplier;
        float autoGap = (cucumberLength / slicesCount) * 1.15f;

        if (origCollider != null) origCollider.enabled = false;

        GameObject[] createdSlices = new GameObject[slicesCount];

        for (int i = 0; i < slicesCount; i++)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            piece.name = "CucumberSlice_" + (i + 1);

            piece.transform.localScale = new Vector3(autoRadius, autoThickness, autoRadius);

            float offset = (i - (slicesCount - 1) / 2f) * autoGap;
            piece.transform.position = cucumber.transform.position + cucumber.transform.right * offset + Vector3.up * (autoThickness * 1.5f);

            if (cucumberMat != null)
            {
                piece.GetComponent<MeshRenderer>().sharedMaterial = cucumberMat;
            }

            piece.layer = cucumber.layer;
            piece.tag = cucumber.tag;

            Rigidbody pieceRb = piece.AddComponent<Rigidbody>();
            pieceRb.mass = 0.2f;
            pieceRb.linearDamping = 3f;
            pieceRb.angularDamping = 5f;
            pieceRb.collisionDetectionMode = CollisionDetectionMode.Continuous;

            createdSlices[i] = piece;
        }

        for (int i = 0; i < createdSlices.Length; i++)
        {
            Collider colA = createdSlices[i].GetComponent<Collider>();
            for (int j = i + 1; j < createdSlices.Length; j++)
            {
                Collider colB = createdSlices[j].GetComponent<Collider>();
                Physics.IgnoreCollision(colA, colB, true);
            }
        }

        Destroy(cucumber);
    }
}
