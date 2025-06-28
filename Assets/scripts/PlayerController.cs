using Fusion;
using Unity.Cinemachine;
using UnityEngine;

public class PlayerController : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 5f;
    [SerializeField] private Camera cam;
    [SerializeField] private float rotationSmoothing = 10f;

    [Header("Shooting")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private NetworkObject bulletPrefab;
    [SerializeField] private float bulletForce = 20f;

    public Vector2 _currentMoveDirection;
    public Vector2 _currentLookDirection;
    public bool isFiring = false;

    private float _targetRotation;
    private float _currentRotation;

    public override void Spawned()
    {
        if (Object.HasInputAuthority)
        {
            if (cam == null) cam = Camera.main;

            if (cam != null)
            {
                cam.transform.position = new Vector3(transform.position.x, transform.position.y, -10);
                var cineCam = FindAnyObjectByType<CinemachineCamera>();
                cineCam.Target.TrackingTarget = this.transform;
            }
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (GetInput<NetworkInputData>(out var input))
        {
            _currentMoveDirection = input.Movement;
            _currentLookDirection = input.Look;
            isFiring = input.Fire;
        }
    }

    public override void Render()
    {
        if (Object.HasInputAuthority)
        {
            MovePlayer(_currentMoveDirection);
            RotatePlayer(_currentLookDirection);

            if (isFiring)
            {
                Shoot();
            }
        }
    }

    private void MovePlayer(Vector2 movement)
    {
        if (movement.sqrMagnitude > 1f)
            movement.Normalize();

        // Translate using transform
        Vector3 delta = (Vector3)movement * moveSpeed * Runner.DeltaTime;
        transform.Translate(delta, Space.World);
    }

    private void RotatePlayer(Vector2 lookInput)
    {
        if (Object.HasInputAuthority && cam != null)
        {
            Vector3 mouseWorldPos = cam.ScreenToWorldPoint(new Vector3(
                lookInput.x,
                lookInput.y,
                -cam.transform.position.z
            ));

            Vector2 lookDir = (mouseWorldPos - transform.position).normalized;
            _targetRotation = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg - 90f;
        }
        else if (lookInput.sqrMagnitude > 0.01f)
        {
            _targetRotation = Mathf.Atan2(lookInput.y, lookInput.x) * Mathf.Rad2Deg - 90f;
        }

        _currentRotation = Mathf.LerpAngle(transform.eulerAngles.z, _targetRotation, rotationSmoothing * Runner.DeltaTime);
        transform.rotation = Quaternion.Euler(0, 0, _currentRotation);
    }

    private void Shoot()
    {
        if (Runner.IsServer)
        {
            Runner.Spawn(
                bulletPrefab,
                firePoint.position,
                firePoint.rotation,
                Object.InputAuthority
            );
        }
    }
}

