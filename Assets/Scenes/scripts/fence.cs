using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class fence : MonoBehaviour
{
    [Header("Fence Physics Settings")]
    public float fenceMass = 2f;
    public float fenceDrag = 0.5f;
    public float fenceAngularDrag = 0.05f;

    [Header("Break Settings")]
    public float breakForceThreshold = 5f;
    public bool destroyOnBreak = true;
    public float destroyDelay = 2f;

    [Header("Visual Effects")]
    public ParticleSystem breakEffect;
    public AudioClip breakSound;

    private Rigidbody rb;
    private bool isBroken = false;
    private AudioSource audioSource;

    // Start is called before the first frame update
    void Start()
    {
        // Get or add Rigidbody component
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }

        // Apply customizable physics properties
        rb.mass = fenceMass;
        rb.drag = fenceDrag;
        rb.angularDrag = fenceAngularDrag;

        // Get or add AudioSource for break sound
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null && breakSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        // Try to set the fence tag, but don't error if it doesn't exist
        try
        {
            if (!gameObject.CompareTag("Fence"))
            {
                gameObject.tag = "Fence";
            }
        }
        catch
        {
            // Tag doesn't exist in Unity, that's okay - the script still works
            Debug.LogWarning("Fence tag not defined. Create it in Unity: Inspector > Tag > Add Tag > 'Fence'");
        }
    }

    // Detect collision with player or other objects
    void OnCollisionEnter(Collision collision)
    {
        // Check if fence is already broken
        if (isBroken) return;

        // Calculate collision force magnitude
        float collisionForce = collision.relativeVelocity.magnitude;

        Debug.Log($"Fence hit by {collision.gameObject.name} with force: {collisionForce}");

        // Check if collision force exceeds break threshold
        if (collisionForce >= breakForceThreshold)
        {
            BreakFence(collision);
        }
    }

    void BreakFence(Collision collision)
    {
        isBroken = true;

        Debug.Log("Fence is breaking!");

        // Play break effect if assigned
        if (breakEffect != null)
        {
            ParticleSystem effect = Instantiate(breakEffect, transform.position, Quaternion.identity);
            Destroy(effect.gameObject, 2f);
        }

        // Play break sound if assigned
        if (breakSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(breakSound);
        }

        // Apply force to make fence fall realistically
        if (rb != null)
        {
            Vector3 forceDirection = collision.contacts[0].normal * -1;
            rb.AddForce(forceDirection * collision.relativeVelocity.magnitude * 2f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 5f, ForceMode.Impulse);
        }

        // Destroy fence after delay if enabled
        if (destroyOnBreak)
        {
            Destroy(gameObject, destroyDelay);
        }
    }
}
