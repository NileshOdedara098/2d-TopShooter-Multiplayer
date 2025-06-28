using Fusion;
using UnityEngine;

public class PlayerController : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private Camera cam;
    [SerializeField] private float rotationSmoothing = 10f; // New smoothing parameter

    [Header("Shooting")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private NetworkObject bulletPrefab;
    [SerializeField] private float bulletForce = 20f;

    // Cache these to avoid repeated calculations
    private Vector2 _currentMoveDirection;
    private float _targetRotation;
    private float _currentRotation;

    public override void Spawned()
    {
        if (Object.HasInputAuthority)
        {
            // Only find camera for local player
            if (cam == null) cam = Camera.main;

            // Attach camera to player with smooth follow
            if (cam != null)
            {
                // Don't parent directly - use smooth follow instead
                cam.transform.position = new Vector3(transform.position.x, transform.position.y, -10);
                cam.GetComponent<SmoothCameraFollow>().target = transform;
            }

            // Set physics interpolation for smoother movement
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!GetInput(out NetworkInputData input) || !Object.HasInputAuthority)
            return;

        // Store input for smooth processing
        _currentMoveDirection = input.Movement;

        // Process rotation
        RotatePlayer(input.Look);

        // Process shooting
        if (input.Fire)
        {
            Shoot();
        }
    }

    public override void Render()
    {
        // Handle movement in Render for smoother client-side experience
        if (Object.HasInputAuthority)
        {
            MovePlayer(_currentMoveDirection);
        }
    }

    private void MovePlayer(Vector2 movement)
    {
        if (movement.sqrMagnitude > 1)
            movement.Normalize();

        // Use velocity-based movement for smoother physics
        rb.linearVelocity = movement * moveSpeed;
    }

    private void RotatePlayer(Vector2 lookInput)
    {
        if (Object.HasInputAuthority && cam != null)
        {
            // Convert mouse position to world coordinates
            Vector3 mouseWorldPos = cam.ScreenToWorldPoint(new Vector3(
                lookInput.x,
                lookInput.y,
                -cam.transform.position.z // Use camera's Z position
            ));

            // Calculate direction
            Vector2 lookDirection = (mouseWorldPos - rb.transform.position).normalized;

            // Calculate target rotation
            _targetRotation = Mathf.Atan2(lookDirection.y, lookDirection.x) * Mathf.Rad2Deg - 90f;
        }
        else if (lookInput.sqrMagnitude > 0.01f)
        {
            // Direct input for gamepad
            _targetRotation = Mathf.Atan2(lookInput.y, lookInput.x) * Mathf.Rad2Deg - 90f;
        }

        // Smoothly interpolate rotation
        _currentRotation = Mathf.LerpAngle(rb.rotation, _targetRotation, rotationSmoothing * Runner.DeltaTime);
        rb.MoveRotation(_currentRotation);
    }

    private void Shoot()
    {
        if (Runner.IsServer)
        {
            var bullet = Runner.Spawn(
                bulletPrefab,
                firePoint.position,
                firePoint.rotation,
                Object.InputAuthority
            );

            bullet.GetComponent<Rigidbody2D>().AddForce(
                firePoint.up * bulletForce,
                ForceMode2D.Impulse
            );
        }
    }

    public struct NetworkInputData : INetworkInput
    {
        public Vector2 Movement;
        public Vector2 Look;
        public NetworkBool Fire;
    }
}