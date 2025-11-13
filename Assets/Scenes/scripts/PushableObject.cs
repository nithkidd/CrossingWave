using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PushableObject : MonoBehaviour
{
    [Header("Physics Settings")]
    public float mass = 5f;
    public float drag = 2f;
    public float angularDrag = 0.5f;

    [Header("Push Settings")]
    public float pushForceMultiplier = 1.5f;
    public bool canBePushed = true;
    public bool useGravity = true;

    private Rigidbody rb;

    void Start()
    {
        // Get or add Rigidbody component
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }

        // Apply physics settings
        rb.mass = mass;
        rb.drag = drag;
        rb.angularDrag = angularDrag;
        rb.useGravity = useGravity;

        // Make sure it's not kinematic so it can move
        rb.isKinematic = false;
    }

    // Called when another object collides with this object
    void OnCollisionEnter(Collision collision)
    {
        if (!canBePushed) return;

        // Check if the collision is from the player
        if (collision.gameObject.CompareTag("Player"))
        {
            // Get the collision force
            Vector3 pushDirection = collision.contacts[0].normal * -1f;
            float pushForce = collision.relativeVelocity.magnitude * pushForceMultiplier;

            // Apply force to the object
            rb.AddForce(pushDirection * pushForce, ForceMode.Impulse);

            Debug.Log($"{gameObject.name} pushed by player with force: {pushForce}");
        }
    }

    // Keep applying force while player is pushing
    void OnCollisionStay(Collision collision)
    {
        if (!canBePushed) return;

        // Check if still colliding with player
        if (collision.gameObject.CompareTag("Player"))
        {
            // Get player's rigidbody to calculate push direction
            Rigidbody playerRb = collision.gameObject.GetComponent<Rigidbody>();

            if (playerRb != null)
            {
                // Calculate push direction from player to object
                Vector3 pushDirection = (transform.position - collision.transform.position).normalized;
                pushDirection.y = 0; // Keep push horizontal

                // Apply continuous force based on player velocity
                float pushForce = playerRb.velocity.magnitude * pushForceMultiplier;
                rb.AddForce(pushDirection * pushForce * 0.1f, ForceMode.Force);
            }
        }
    }
}
