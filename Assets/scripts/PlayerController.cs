using Fusion;
using Unity.Cinemachine;
using UnityEngine;

public class TopDown2DPlayerController : NetworkBehaviour
{
    [Header("Apperance")]
    public SpriteRenderer spriteRenderer;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    private Camera cam;

    [Header("Collision")]
    [SerializeField] private float collisionOffset = 0.05f;
    private CircleCollider2D circleCollider;
    public LayerMask obstacleLayer;

    [Header("Shooting")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private NetworkObject bulletPrefab;
    [SerializeField] private float fireCooldownSeconds = 0.2f;
    [SerializeField] private float bulletSpeed = 10f;


    private Vector2 _moveInput;
    private Vector2 _lookInput;
    private int fireCooldownTicks;
    private int lastFireTick = -999999;

    public override void Spawned()
    {
        if (cam == null)
            cam = Camera.main;

        if (Object.HasInputAuthority)
        {
            // Set camera target
            var cineCam = FindAnyObjectByType<CinemachineCamera>();
            if (cineCam != null)
                cineCam.Target.TrackingTarget = this.transform;

            circleCollider = GetComponent<CircleCollider2D>();
            GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic; // Disable physics movement

            // Calculate cooldown ticks based on runner tick rate
            fireCooldownTicks = Mathf.CeilToInt(fireCooldownSeconds * Runner.TickRate);
        }
        else
        {
            // Set red color for other players
            spriteRenderer.material.color = Color.red;
        }
    }

    private NetworkButtons _previousButtons;

    public override void FixedUpdateNetwork()
    {
        if (GetInput<NetworkInputData>(out var input))
        {
            _moveInput = input.Movement;
            _lookInput = input.Look;

            bool fireJustPressed = input.Buttons.WasPressed(_previousButtons, 0);
            _previousButtons = input.Buttons;

            MovePlayer(_moveInput);
            RotateToLook(_lookInput);

            if (fireJustPressed)
                Shoot();
        }
    }

    private void MovePlayer(Vector2 direction)
    {
        if (direction.sqrMagnitude > 1)
            direction.Normalize();

        Vector2 movement = direction * moveSpeed * Runner.DeltaTime;
        Vector2 newPosition = (Vector2)transform.position + movement;

        // Precise collision detection
        if (!DetectCollision(newPosition))
        {
            transform.position = newPosition;
        }
        else
        {
            // Try horizontal movement only
            Vector2 horizontalPos = new Vector2(newPosition.x, transform.position.y);
            if (!DetectCollision(horizontalPos))
            {
                transform.position = horizontalPos;
            }

            // Try vertical movement only
            Vector2 verticalPos = new Vector2(transform.position.x, newPosition.y);
            if (!DetectCollision(verticalPos))
            {
                transform.position = verticalPos;
            }
        }
    }

    private bool DetectCollision(Vector2 position)
    {
        if (circleCollider == null) return false;

        float radius = circleCollider.radius * (1 - collisionOffset);
        return Physics2D.OverlapCircle(position, radius, obstacleLayer);
    }

    private void RotateToLook(Vector2 direction)
    {
        if (direction.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, angle - 90f);
        }
    }

    private void Shoot()
    {
        if (!Runner.IsServer)
            return;

        int currentTick = Runner.Tick.Raw;
        if (currentTick - lastFireTick < fireCooldownTicks)
            return;

        lastFireTick = currentTick;
        // Example spawn code in player weapon script
        var bullet = Runner.Spawn(bulletPrefab, firePoint.position, firePoint.rotation);
        bullet.GetComponent<BulletController>().OwnerPlayerRef = Object.InputAuthority;
    }

}
