using Fusion;
using UnityEngine;

public class BulletController : NetworkBehaviour
{
    public GameObject hitEffect;
    [SerializeField] private float speed = 20f;
    [SerializeField] private float lifeTime = 3f;

    [SerializeField] private float damage = 20f;

    [Networked] public PlayerRef OwnerPlayerRef { get; set; } // Networked owner reference
    [Networked] private TickTimer _lifeTimer { get; set; }

    private BoxCollider2D _boxCollider;
    private bool _hasHit;
    private readonly RaycastHit2D[] _hitBuffer = new RaycastHit2D[8];
    private ContactFilter2D _hitFilter;

    public override void Spawned()
    {
        _hasHit = false;
        _boxCollider = GetComponent<BoxCollider2D>();

        _hitFilter = new ContactFilter2D
        {
            useTriggers = false,
            useLayerMask = true,
            layerMask = Physics2D.GetLayerCollisionMask(gameObject.layer)
        };

        if (Object.HasStateAuthority)
        {
            _lifeTimer = TickTimer.CreateFromSeconds(Runner, lifeTime);
        }
    }

    public override void FixedUpdateNetwork()
    {
        float stepDistance = speed * Runner.DeltaTime;

        if (Object.HasStateAuthority && !_hasHit)
        {
            Physics2D.SyncTransforms();
            int hitCount = SweepStep(stepDistance);
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit2D hit = _hitBuffer[i];
                if (TryHandleHit(hit.collider, hit.distance > 0f ? hit.point : (Vector2)transform.position))
                {
                    return;
                }
            }
        }

        transform.Translate(-Vector3.left * stepDistance, Space.Self);

        if (Object.HasStateAuthority && _lifeTimer.Expired(Runner))
        {
            Runner.Despawn(Object);
        }
    }

    private int SweepStep(float stepDistance)
    {
        Vector2 origin = transform.position;
        Vector2 direction = transform.right;

        if (_boxCollider != null)
        {
            Vector2 scaledSize = Vector2.Scale(_boxCollider.size, new Vector2(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y)));
            Vector2 scaledOffset = Vector2.Scale(_boxCollider.offset, new Vector2(transform.lossyScale.x, transform.lossyScale.y));
            Vector2 boxCenter = origin + (Vector2)(transform.rotation * scaledOffset);
            return Physics2D.BoxCast(boxCenter, scaledSize, transform.eulerAngles.z, direction, _hitFilter, _hitBuffer, stepDistance);
        }

        return Physics2D.Raycast(origin, direction, _hitFilter, _hitBuffer, stepDistance);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHandleHit(other, transform.position);
    }

    private bool TryHandleHit(Collider2D other, Vector2 impactPoint)
    {
        if (_hasHit || Object == null || !Object.IsValid || !Object.HasStateAuthority)
            return false;

        if (other == null || other.isTrigger)
            return false;

        if (other.CompareTag("Player"))
        {
            if (IsOwnerPlayer(other))
                return false;

            var player = other.GetComponentInParent<TopDown2DPlayerController>();
            if (player == null || !player.IsAlive)
                return false;

            _hasHit = true;
            transform.position = new Vector3(impactPoint.x, impactPoint.y, transform.position.z);
            player.RPC_TakeDamage(damage, OwnerPlayerRef);
            ProcessHit();
            return true;
        }

        _hasHit = true;
        transform.position = new Vector3(impactPoint.x, impactPoint.y, transform.position.z);
        ProcessHit();
        return true;
    }

    private bool IsOwnerPlayer(Collider2D playerCollider)
    {
        NetworkObject playerNetworkObject = playerCollider.GetComponentInParent<NetworkObject>();
        return playerNetworkObject != null && playerNetworkObject.InputAuthority == OwnerPlayerRef;
    }

    private void ProcessHit()
    {
        // Spawn hit effect as a networked object
        if (hitEffect != null)
        {
            Runner.Spawn(hitEffect, transform.position, Quaternion.identity);
        }
        Runner.Despawn(Object);
    }

}