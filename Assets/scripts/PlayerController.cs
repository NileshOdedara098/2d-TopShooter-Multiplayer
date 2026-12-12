using Fusion;
using FusionDemo;
using Unity.Cinemachine;
using UnityEngine;

public class TopDown2DPlayerController : NetworkBehaviour
{

    #region Variables

    [Header("Apperance")]
    public SpriteRenderer[] spriteRenderer;
    public GameObject deathEffectPrefab;
    [Networked] private Vector4 ClothColorVector { get; set; }
    [Networked] private bool IsColorSet { get; set; }
    private Color[] _baseColors;
    public Color ClothColor
    {
        get => new Color(ClothColorVector.x, ClothColorVector.y, ClothColorVector.z, ClothColorVector.w);
        set => ClothColorVector = new Vector4(value.r, value.g, value.b, value.a);
    }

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

    public float MaxHealth => maxHealth;

    [Networked] public float Health { get; set; }
    [Networked] public bool IsAlive { get; set; }
    [Networked] private TickTimer respawnTimer { get; set; }
    [Networked] private TickTimer damageFlashTimer { get; set; }
    [Networked] private TickTimer _fireCooldownTimer { get; set; }

    private Vector3 initialSpawnPosition;
    private bool _wasAlive = true;

    [Networked] public int Score { get; set; }
    [Networked] public NetworkString<_32> PlayerUsername { get; set; }
    [Networked] private NetworkObject _healthBarObject { get; set; }
    [Networked] private NetworkObject _usernameLabelObject { get; set; }

    private Vector2 _moveInput;
    private Vector2 _lookInput;

    // Add this variable to TopDown2DPlayerController
    private FusionDemoSpawnerHost _spawnerHost;

    #endregion

    #region Management Methods

    public override void Spawned()
    {
        initialSpawnPosition = transform.position;

        // Add this line to find the spawner host
        _spawnerHost = FindFirstObjectByType<FusionDemoSpawnerHost>();

        if (cam == null)
            cam = Camera.main;


        // Initialize base colors array
        int spriteCount = spriteRenderer != null ? spriteRenderer.Length : 0;
        _baseColors = new Color[spriteCount];
        for (int i = 0; i < spriteCount; i++)
        {
            if (spriteRenderer[i] != null)
            {
                _baseColors[i] = spriteRenderer[i].material.color;
            }
        }

        // Server: Set random DARK cloth color if not already set
        if (Runner.IsServer && !IsColorSet)
        {
            // Generate darker shades (lower value/brightness)
            float hue = Random.value;
            float saturation = Random.Range(0.7f, 1f);  // Higher saturation
            float value = Random.Range(0.2f, 0.5f);     // Lower value = darker

            ClothColor = Color.HSVToRGB(hue, saturation, value);
            IsColorSet = true;
        }

        if (Runner.IsServer)
        {
            Health = maxHealth;
            IsAlive = true;
            Score = 0; // Initialize score to 0

            // Create health bar
            if (healthBarPrefab)
            {
                _healthBarObject = Runner.Spawn(healthBarPrefab,
                                                transform.position + Vector3.up * 1.5f,
                                                Quaternion.identity);
                if (_healthBarObject != null && _healthBarObject.TryGetComponent<PlayerHealthBar>(out var spawnedHealthBar))
                {
                    // Use RPC to initialize on all clients
                    spawnedHealthBar.RPC_Initialize(Object);
                }
            }

            // Spawn username label
            if (usernameLabelPrefab)
            {
                string username = PlayerUsername.ToString();
                if (string.IsNullOrWhiteSpace(username))
                {
                    username = $"Player {Object.InputAuthority.PlayerId}";
                }

                _usernameLabelObject = Runner.Spawn(
                    usernameLabelPrefab,
                    transform.position + Vector3.up * 1.5f,
                    Quaternion.identity,
                    onBeforeSpawned: (_, labelObj) =>
                    {
                        if (labelObj.TryGetComponent<PlayerUsernameLabel_New>(out var usernameLabel))
                        {
                            usernameLabel.Initialize(Object);
                            usernameLabel.SetUsernameLabel(username);
                        }
                    });
            }
        }

        if (circleCollider == null)
            circleCollider = GetComponent<CircleCollider2D>();

        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic; // Disable physics movement on all peers
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        if (Object.HasInputAuthority)
        {
            // Set camera target
            var cineCam = FindAnyObjectByType<CinemachineCamera>();
            if (cineCam != null)
                cineCam.Target.TrackingTarget = this.transform;
        }

        // Force initial visual update
        _wasAlive = !IsAlive;
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        if (!hasState || runner == null || !runner.IsRunning || !runner.IsServer)
            return;

        DespawnChildNetworkObject(runner, _healthBarObject);
        DespawnChildNetworkObject(runner, _usernameLabelObject);
        _healthBarObject = null;
        _usernameLabelObject = null;
    }

    private static void DespawnChildNetworkObject(NetworkRunner runner, NetworkObject target)
    {
        if (target != null && target.IsValid)
        {
            runner.Despawn(target);
        }
    }

    public override void Render()
    {
        base.Render();

        // Update cloth color before processing visuals
        if (spriteRenderer.Length > 1)
        {
            _baseColors[1] = ClothColor;
        }

        // Alive state changed
        if (_wasAlive != IsAlive)
        {
            _wasAlive = IsAlive;
            for (int i = 0; i < spriteRenderer.Length; ++i)
            {
                spriteRenderer[i].enabled = IsAlive;
                if (IsAlive) spriteRenderer[i].material.color = _baseColors[i];
            }
            if (circleCollider != null)
            {
                circleCollider.enabled = IsAlive;
            }
        }

        // Damage flash effect
        if (damageFlashTimer.IsRunning)
        {
            if (damageFlashTimer.Expired(Runner))
            {
                for (int i = 0; i < spriteRenderer.Length; ++i)
                {
                    spriteRenderer[i].material.color = _baseColors[i];
                }
            }
            else
            {
                for (int i = 0; i < spriteRenderer.Length; ++i)
                {
                    spriteRenderer[i].material.color = Color.Lerp(
                        _baseColors[i],
                        damageFlashColor,
                        damageFlashTimer.RemainingTime(Runner) ?? 0f
                    );
                }
            }
        }
        // Reset color when no damage flash
        else if (IsAlive)
        {
            for (int i = 0; i < spriteRenderer.Length; ++i)
            {
                spriteRenderer[i].material.color = _baseColors[i];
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

        if (!_fireCooldownTimer.ExpiredOrNotRunning(Runner))
            return;

        _fireCooldownTimer = fireCooldownSeconds > 0f
            ? TickTimer.CreateFromSeconds(Runner, fireCooldownSeconds)
            : TickTimer.None;

        var bullet = Runner.Spawn(bulletPrefab, firePoint.position, firePoint.rotation);
        if (bullet != null && bullet.TryGetComponent<BulletController>(out var bulletController))
        {
            bulletController.OwnerPlayerRef = Object.InputAuthority;
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    public void RPC_TakeDamage(float damage, PlayerRef attackerRef) // Add attackerRef parameter
    {
        if (!IsAlive) return;

        Health -= damage;
        damageFlashTimer = TickTimer.CreateFromSeconds(Runner, damageFlashDuration);

        if (Health <= 0)
        {
            // Attribute kill to attacker
            if (attackerRef != PlayerRef.None && attackerRef != Object.InputAuthority)
            {
                if (Runner.TryGetPlayerObject(attackerRef, out var attackerObject))
                {
                    var attacker = attackerObject.GetComponent<TopDown2DPlayerController>();
                    if (attacker != null) attacker.Score++;
                }
            }
            Die();
        }
    }

    private void Die()
    {
        IsAlive = false;
        if (circleCollider != null)
        {
            circleCollider.enabled = false;
        }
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
        if (circleCollider != null)
        {
            circleCollider.enabled = true;
        }

        // Modified respawn position logic:
        Vector3 respawnPosition = initialSpawnPosition;

        if (_spawnerHost != null)
        {
            Transform spawnPoint = _spawnerHost.GetRandomSpawnPoint();
            if (spawnPoint != null)
            {
                // Add random offset similar to initial spawn
                Vector2 randomPos = Random.insideUnitCircle * 2;
                respawnPosition = spawnPoint.position + new Vector3(randomPos.x, randomPos.y, 0);
            }
        }

        transform.position = respawnPosition;
        damageFlashTimer = TickTimer.None;
        _fireCooldownTimer = TickTimer.None;
    }

    #endregion

}
