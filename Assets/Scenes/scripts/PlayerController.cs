using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float jumpForce = 5f;
    public float mass = 1f; // Player mass for physics interactions
    public float mouseSensitivity = 2f;

    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundDistance = 0.4f;
    public LayerMask groundMask;

    [Header("Attack Settings")]
    public float attackRange = 1.5f;
    public float attackDamage = 10f;
    public float attackForce = 10f;
    public float attackCooldown = 0.5f;
    public LayerMask attackLayers; // What can be attacked

    private Rigidbody rb;
    private bool isGrounded;
    private Vector3 moveInput;
    private float lastAttackTime = 0f;
    private Animator animator;
    private float rotationY = 0f;
    int isWalkingHash;

    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody>();

        // Add Rigidbody if it doesn't exist
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }

        // Lock ALL rotations to prevent spinning when pushed
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezeRotationZ;
        rb.mass = mass;
        rb.drag = 4f; // Add drag to prevent sliding
        rb.useGravity = true; // Ensure gravity is enabled
        rb.interpolation = RigidbodyInterpolation.Interpolate; // Smooth movement
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous; // Better collision detection

        // Get Animator component if it exists
        animator = GetComponent<Animator>();
        isWalkingHash = Animator.StringToHash("isWalking");
        
        // Lock cursor for first-person controls
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Update is called once per frame for input
    void Update()
    {
        // Ground check (only if groundCheck is assigned)
        if (groundCheck != null)
        {
            isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
            Debug.Log($"IsGrounded: {isGrounded}");
        }
        else
        {
            // Simple raycast ground check if no groundCheck transform is assigned
            isGrounded = Physics.Raycast(transform.position, Vector3.down, 1.1f);
            Debug.Log($"IsGrounded (Raycast): {isGrounded}");
        }

        // Mouse look - rotate player on Y axis
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        rotationY += mouseX;
        transform.rotation = Quaternion.Euler(0, rotationY, 0);
        
        // Unlock cursor with ESC key
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        
        // Get input
        float moveX = Input.GetAxis("Horizontal"); // A/D or Left/Right arrows
        float moveZ = Input.GetAxis("Vertical");   // W/S or Up/Down arrows

        // Calculate movement direction
        moveInput = transform.right * moveX + transform.forward * moveZ;
        moveInput.y = 0f; // Keep horizontal only
        moveInput = moveInput.normalized; // Normalize for consistent speed

        bool isWalking = animator.GetBool(isWalkingHash);
        bool forwardPressed = Input.GetKey("w");

        // If player presses w key
        if (forwardPressed)
        {
            // Then set the isWalking boolean to be true
            animator.SetBool(isWalkingHash, true);
        }
        else
        {
            // Then set the isWalking boolean to be false
            animator.SetBool(isWalkingHash, false);
        }

        // Jump input (Space bar)
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded)
        {
            Jump();
        }

        // Attack input (Left Mouse Button or Left Ctrl)
        if (Input.GetButtonDown("Fire1") || Input.GetKeyDown(KeyCode.LeftControl))
        {
            TryAttack();
        }
    }

    // FixedUpdate is called at fixed intervals for physics
    void FixedUpdate()
    {
        // Only move if there's actual input
        if (moveInput.magnitude > 0.01f)
        {
            // Apply horizontal movement while preserving vertical velocity (gravity)
            Vector3 targetVelocity = moveInput * moveSpeed;
            targetVelocity.y = rb.velocity.y;

            // Apply the velocity
            rb.velocity = targetVelocity;
        }
        else
        {
            // Stop horizontal movement when no input, but preserve vertical velocity
            rb.velocity = new Vector3(0, rb.velocity.y, 0);
        }
    }

    // This method will be called when the player collides with objects
    void OnCollisionEnter(Collision collision)
    {
        // You can add custom behavior here when hitting specific objects
        // For example, if you want to detect hitting a fence:
        if (collision.gameObject.CompareTag("Fence"))
        {
            Debug.Log("Hit a fence!");
            // The physics engine will automatically handle the collision response
        }
    }

    // Jump function
    void Jump()
    {
        // Set velocity directly for more reliable jump
        rb.velocity = new Vector3(rb.velocity.x, 0f, rb.velocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        Debug.Log($"Player jumped! Force: {jumpForce}, isGrounded: {isGrounded}");
    }

    // Try to perform an attack
    void TryAttack()
    {
        // Check if cooldown has passed
        if (Time.time - lastAttackTime < attackCooldown)
        {
            return; // Still on cooldown
        }

        // Update last attack time
        lastAttackTime = Time.time;

        // Trigger animation if animator exists
        if (animator != null)
        {
            animator.SetTrigger("Attack");
        }

        // Perform the actual attack
        PerformAttack();
    }

    // Perform the attack - detect and damage objects in range
    void PerformAttack()
    {
        Debug.Log("Player attacking!");

        // Calculate attack position (in front of player)
        Vector3 attackPosition = transform.position + transform.forward * (attackRange / 2f);

        // Detect all colliders in attack range
        Collider[] hitColliders = Physics.OverlapSphere(attackPosition, attackRange / 2f, attackLayers);

        foreach (Collider hit in hitColliders)
        {
            // Don't hit yourself
            if (hit.gameObject == gameObject)
                continue;

            Debug.Log($"Hit: {hit.gameObject.name}");

            // Apply force to objects with Rigidbody
            Rigidbody hitRb = hit.GetComponent<Rigidbody>();
            if (hitRb != null)
            {
                Vector3 forceDirection = (hit.transform.position - transform.position).normalized;
                hitRb.AddForce(forceDirection * attackForce, ForceMode.Impulse);

                // If it's a fence, trigger break if force is high enough
                fence fenceScript = hit.GetComponent<fence>();
                if (fenceScript != null)
                {
                    Debug.Log("Punching fence!");
                    // Create a fake collision to trigger fence break
                    Collision fakeCollision = null;
                    // Since we can't easily create a Collision, we'll add force
                    // The fence script will detect this via OnCollisionEnter naturally
                }
            }

            // You can add health/damage system here
            // Example: hit.GetComponent<Health>()?.TakeDamage(attackDamage);
        }
    }

    // Visualize attack range and ground check in editor
    void OnDrawGizmosSelected()
    {
        // Draw attack range sphere
        Gizmos.color = Color.red;
        Vector3 attackPosition = transform.position + transform.forward * (attackRange / 2f);
        Gizmos.DrawWireSphere(attackPosition, attackRange / 2f);

        // Draw ground check sphere
        if (groundCheck != null)
        {
            Gizmos.color = isGrounded ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundDistance);
        }
    }
}
