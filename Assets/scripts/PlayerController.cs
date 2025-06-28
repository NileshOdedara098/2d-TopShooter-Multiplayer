using Fusion;
using Unity.Cinemachine;
using UnityEngine;

public class TopDown2DPlayerController : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private Camera cam;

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
        if (Object.HasInputAuthority)
        {
            if (cam == null)
                cam = Camera.main;

            if (cam != null)
            {
                cam.transform.position = new Vector3(transform.position.x, transform.position.y, -10f);
                var cineCam = FindAnyObjectByType<CinemachineCamera>();
                if (cineCam != null)
                    cineCam.Target.TrackingTarget = this.transform;
            }

            // Calculate cooldown ticks based on runner tick rate
            fireCooldownTicks = Mathf.CeilToInt(fireCooldownSeconds * Runner.TickRate);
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

        transform.Translate(direction * moveSpeed * Runner.DeltaTime);
    }

    private void RotateToLook(Vector2 lookInput)
    {
        if (cam == null) return;

        Vector3 mouseWorld = cam.ScreenToWorldPoint(new Vector3(lookInput.x, lookInput.y, -cam.transform.position.z));
        Vector2 direction = (mouseWorld - transform.position).normalized;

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
        Runner.Spawn(bulletPrefab, firePoint.position, firePoint.rotation, Object.InputAuthority);
    }
}
