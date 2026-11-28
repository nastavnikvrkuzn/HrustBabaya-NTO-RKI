using UnityEngine;

public class WaterSplash : MonoBehaviour
{
    public AudioClip splashSound; // Сюда перетащишь свой звук
    private AudioSource source;

    void Start()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (splashSound != null)
        {
            source.PlayOneShot(splashSound);
        }
    }
}
