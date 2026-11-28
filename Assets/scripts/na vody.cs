using UnityEngine;

public class WaterSound : MonoBehaviour
{
    public AudioClip splashSound;

    private void OnTriggerEnter(Collider other)
    {

        if (other.attachedRigidbody != null && splashSound != null)
        {
            AudioSource.PlayClipAtPoint(splashSound, Camera.main.transform.position);
        }
    }
}
