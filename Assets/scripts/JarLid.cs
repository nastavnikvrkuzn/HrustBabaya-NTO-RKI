using System.Collections;
using UnityEngine;

public class JarLid : MonoBehaviour
{
    [Header("Цель")]
    [SerializeField] private Transform jarTop;

    [Header("Настройки закручивания")]
    [SerializeField] private float snapDistance = 1.2f;
    [SerializeField] private float screwDuration = 0.6f;
    [SerializeField] private float screwRotations = 2f;
    [SerializeField] private float startHeightOffset = 0.25f;
    [SerializeField] private float finalSinkOffset = 0f;
    [SerializeField] private AudioClip closeSound;

    private Rigidbody rb;
    private bool isScrewing;
    private bool isClosed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        // Начинаем один раз, когда игрок зажимает правую кнопку
        if (isClosed || isScrewing || jarTop == null)
            return;

        if (Input.GetMouseButtonDown(1) &&
            Vector3.Distance(transform.position, jarTop.position) <= snapDistance)
        {
            StartCoroutine(ScrewLidRoutine());
        }
    }

    private IEnumerator ScrewLidRoutine()
    {
        isScrewing = true;

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        if (closeSound != null && Camera.main != null)
            AudioSource.PlayClipAtPoint(closeSound, Camera.main.transform.position);

        Quaternion finalRotation = jarTop.rotation;
        Vector3 finalPosition = jarTop.position - Vector3.up * finalSinkOffset;
        Vector3 startPosition = finalPosition + Vector3.up * startHeightOffset;

        float elapsed = 0f;

        while (elapsed < screwDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / screwDuration);

            transform.position = Vector3.Lerp(startPosition, finalPosition, progress);

            float angle = 360f * screwRotations * progress;
            transform.rotation = finalRotation * Quaternion.Euler(0f, angle, 0f);

            yield return null;
        }

        transform.SetPositionAndRotation(finalPosition, finalRotation);
        transform.SetParent(jarTop);

        isScrewing = false;
        isClosed = true;
    }
}