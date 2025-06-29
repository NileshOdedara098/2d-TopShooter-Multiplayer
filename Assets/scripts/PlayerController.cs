using Fusion;
using FusionDemo;
using Unity.Cinemachine;
using UnityEngine;

public class TopDown2DPlayerController : NetworkBehaviour
{
    #region Variables

    [Header("Apperance")]
    public SpriteRenderer spriteRenderer;
    public GameObject deathEffectPrefab;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    private Camera cam;

    [Header("Collision")]
    [SerializeField] private float collisionOffset = 0.05f;
    [SerializeField] private CircleCollider2D circleCollider;
    public LayerMask obstacleLayer;

    [Header("Shooting")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private NetworkObject bulletPrefab;
    [SerializeField] private float fireCooldownSeconds = 0.2f;
    [SerializeField] private float bulletSpeed = 10f;

    // Add this field
    [Header("Username UI")]
    [SerializeField] private NetworkObject usernameLabelPrefab;    

    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float respawnTime = 3f;
    [SerializeField] private Color damageFlashColor = Color.red;
    [SerializeField] private float damageFlashDuration = 0.1f;

    // Add this field
    [Header("Health Bar UI")]
    [SerializeField] private NetworkObject healthBarPrefab;
    private PlayerHealthBar healthBar;

    // Add this property
    public float MaxHealth => maxHealth;


    [Networked] public float Health { get; set; }
    [Networked] public bool IsAlive { get; set; }
    [Networked] private TickTimer respawnTimer { get; set; }
    [Networked] private TickTimer damageFlashTimer { get; set; }

    private Color originalColor;
    private Vector3 initialSpawnPosition;
    private bool _wasAlive = true;

    private Vector2 _moveInput;
    private Vector2 _lookInput;
    private int fireCooldownTicks;
    private int lastFireTick = -999999;

    #endregion

    #region Management Methods

    public override void Spawned()
    {
        initialSpawnPosition = transform.position;
        originalColor = spriteRenderer.material.color;

        if (cam == null)
            cam = Camera.main;

        if (Runner.IsServer)
        {
            Health = maxHealth;
            IsAlive = true;

            // Create health bar
            if (healthBarPrefab)
            {
                var healthBarObj = Runner.Spawn(healthBarPrefab,
                                              transform.position + Vector3.up * 1.5f,
                                              Quaternion.identity);
                var healthBar = healthBarObj.GetComponent<PlayerHealthBar>();

                // Use RPC to initialize on all clients
                healthBar.RPC_Initialize(Object);
            }

            // Spawn username label
            if (usernameLabelPrefab)
            {
                var labelObj = Runner.Spawn(usernameLabelPrefab,
                                          transform.position + Vector3.up * 1.5f,
                                          Quaternion.identity);
                var usernameLabel = labelObj.GetComponent<PlayerUsernameLabel_New>();
                usernameLabel.Initialize(Object);

                string username = "";
                var playerSettingsView = FindFirstObjectByType<IntroSampleCharacterSelectionUI>(FindObjectsInactive.Include);
                if (playerSettingsView != null)
                {
                    username = playerSettingsView.ConnectionArgs.Username;
                }
                else
                {
                    username = $"Player {Object.InputAuthority.PlayerId}";
                }

                // Use RPC to set username on all clients
                usernameLabel.RPC_SetUsernameLabel(username);
            }
        }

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
        //else
        //{
        //    // Set red color for other players
        //    spriteRenderer.material.color = Color.blue;
        //}

        // Force initial visual update
        _wasAlive = !IsAlive;
    }

    public override void Render()
    {
        base.Render();

        // Update alive state visuals
        if (_wasAlive != IsAlive)
        {
            _wasAlive = IsAlive;
            spriteRenderer.enabled = IsAlive;
            circleCollider.enabled = IsAlive;
        }

        // Handle damage flash effect
        if (damageFlashTimer.IsRunning)
        {
            if (damageFlashTimer.Expired(Runner))
            {
                spriteRenderer.material.color = originalColor;
            }
            else if (Runner.IsForward)
            {
                spriteRenderer.material.color = Color.Lerp(
                    originalColor,
                    damageFlashColor,
                    damageFlashTimer.RemainingTime(Runner) ?? 0f
                );
            }
        }
    }

    private NetworkButtons _previousButtons;

    public override void FixedUpdateNetwork()
    {
        if (GetInput<NetworkInputData>(out var input))
        {
            if (IsAlive) // Only process input if alive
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

        // Update health bar position
        if (healthBar != null && IsAlive)
        {
            healthBar.transform.position = transform.position + Vector3.up * 1.5f;
        }

        // Handle respawn timer
        if (!IsAlive && respawnTimer.Expired(Runner))
        {
            Respawn();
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

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_TakeDamage(float damage)
    {
        if (!IsAlive) return;

        Health -= damage;

        // Show damage effect
        damageFlashTimer = TickTimer.CreateFromSeconds(Runner, damageFlashDuration);

        if (Health <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        IsAlive = false;
        respawnTimer = TickTimer.CreateFromSeconds(Runner, respawnTime);

        // Show death effect
        if (Runner.IsServer && deathEffectPrefab)
        {
            Runner.Spawn(deathEffectPrefab, transform.position);
        }
    }

    private void Respawn()
    {
        if (!Runner.IsServer) return;

        Health = maxHealth;
        IsAlive = true;
        transform.position = initialSpawnPosition;
        damageFlashTimer = TickTimer.None;
    }

    #endregion

}
