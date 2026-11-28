using UnityEngine;

public class AutoSliceCucumber : MonoBehaviour
{
    [Header("Настройки нарезки")]
    public int slicesCount = 15;
    public float sliceRadius = 0.2f;
    public float sliceThickness = 0.015f;
    public AudioClip sliceSound;

    private bool isOnBoard = false;

    private void OnCollisionStay(Collision collision)
    {
        if (collision.gameObject.CompareTag("CuttingBoard"))
        {
            isOnBoard = true;
        }
    }

    private void OnCollisionExit(Collision collision)
    {
        if (collision.gameObject.CompareTag("CuttingBoard"))
        {
            isOnBoard = false;
        }
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(1) && isOnBoard)
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                if (hit.transform == transform || hit.transform.IsChildOf(transform))
                {
                    SliceWithoutPrefab();
                }
            }
        }
    }

    void SliceWithoutPrefab()
    {
        if (sliceSound != null)
        {
            AudioSource.PlayClipAtPoint(sliceSound, Camera.main.transform.position);
        }
        
        MeshRenderer origRenderer = GetComponentInChildren<MeshRenderer>();
        Material cucumberMat = (origRenderer != null) ? origRenderer.sharedMaterial : null;

        for (int i = 0; i < slicesCount; i++)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            piece.name = "CucumberSlice_" + (i + 1);

            piece.transform.localScale = new Vector3(sliceRadius, sliceThickness, sliceRadius);

            float spacing = sliceThickness * 2.2f;
            float offset = (i - (slicesCount - 1) / 2f) * spacing;
            piece.transform.position = transform.position + transform.right * offset + Vector3.up * 0.04f;

            if (cucumberMat != null)
            {
                piece.GetComponent<MeshRenderer>().sharedMaterial = cucumberMat;
            }

            piece.layer = gameObject.layer;
            piece.tag = gameObject.tag;

            Rigidbody rb = piece.AddComponent<Rigidbody>();
            rb.mass = 0.15f;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }

        Destroy(gameObject);
    }
}
