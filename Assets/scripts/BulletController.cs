using Fusion;
using UnityEngine;

public class BulletController : NetworkBehaviour
{
    public GameObject hitEffect;
    [SerializeField] private float speed = 20f;
    [SerializeField] private float lifeTime = 3f;
    [SerializeField] private float selfHitGracePeriod = 0.1f; // Time to ignore owner collisions

    [SerializeField] private float damage = 20f;

    private float timer;
    [Networked] public PlayerRef OwnerPlayerRef { get; set; } // Networked owner reference
    private float spawnTime;

    public override void Spawned()
    {
        timer = 0f;
        spawnTime = Runner.SimulationTime;
    }

    public override void FixedUpdateNetwork()
    {
        transform.Translate(-Vector3.left * speed * Runner.DeltaTime, Space.Self);

        timer += Runner.DeltaTime;
        if (timer >= lifeTime)
        {
            Runner.Despawn(Object);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!Runner.IsServer) return;

        float timeSinceSpawn = Runner.SimulationTime - spawnTime;

        if (other.CompareTag("Player"))
        {
            // Check if hit player is the owner and within grace period
            if (IsOwnerPlayer(other) && timeSinceSpawn < selfHitGracePeriod)
            {
                return;
            }

            var player = other.GetComponent<TopDown2DPlayerController>();
            if (player != null)
            {
                player.RPC_TakeDamage(damage);
            }

            ProcessHit();
        }
        else
        {
            ProcessHit();
        }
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