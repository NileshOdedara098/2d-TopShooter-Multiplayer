using Fusion;
using UnityEngine;

public class BulletController : NetworkBehaviour
{
    public GameObject hitEffect;
    [SerializeField] private float speed = 20f;
    [SerializeField] private float lifeTime = 3f;
    [SerializeField] private float selfHitGracePeriod = 0.1f; // Time to ignore owner collisions

    [SerializeField] private float damage = 20f;

    [Networked] public PlayerRef OwnerPlayerRef { get; set; } // Networked owner reference
    [Networked] private TickTimer _lifeTimer { get; set; }
    [Networked] private TickTimer _selfHitGraceTimer { get; set; }

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            _lifeTimer = TickTimer.CreateFromSeconds(Runner, lifeTime);
            _selfHitGraceTimer = selfHitGracePeriod > 0f
                ? TickTimer.CreateFromSeconds(Runner, selfHitGracePeriod)
                : TickTimer.None;
        }
    }

    public override void FixedUpdateNetwork()
    {
        transform.Translate(-Vector3.left * speed * Runner.DeltaTime, Space.Self);

        if (Object.HasStateAuthority && _lifeTimer.Expired(Runner))
        {
            Runner.Despawn(Object);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (Object == null || !Object.IsValid || !Object.HasStateAuthority) return;

        if (other.CompareTag("Player"))
        {
            if (IsOwnerPlayer(other) && !_selfHitGraceTimer.ExpiredOrNotRunning(Runner)) return;

            var player = other.GetComponent<TopDown2DPlayerController>();
            if (player != null)
            {
                // Pass OwnerPlayerRef as the attacker
                player.RPC_TakeDamage(damage, OwnerPlayerRef);
            }
            ProcessHit();
        }
        else ProcessHit();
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