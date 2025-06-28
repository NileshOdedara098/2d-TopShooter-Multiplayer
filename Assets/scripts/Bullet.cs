using Fusion;
using UnityEngine;

public class Bullet : NetworkBehaviour
{
    public GameObject hitEffect;

    [SerializeField] private float destroyAfter = 2f;
    private Rigidbody2D rb;
    private float spawnTime;

    public override void Spawned()
    {
        rb = GetComponent<Rigidbody2D>();
        spawnTime = Runner.SimulationTime;
    }

    public override void FixedUpdateNetwork()
    {
        // Destroy bullet after set time
        if (Runner.SimulationTime > spawnTime + destroyAfter && Object.IsValid)
        {
            Runner.Despawn(Object);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Only server handles collision
        if (Runner.IsServer && !collision.CompareTag("Player"))
        {
            GameObject effect = Instantiate(hitEffect, transform.position, Quaternion.identity);
            Destroy(effect, .5f);
            Runner.Despawn(Object);
        }
    }
}
