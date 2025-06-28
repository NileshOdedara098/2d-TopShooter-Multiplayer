using Fusion;
using UnityEngine;

public class BulletController : NetworkBehaviour
{
    public GameObject hitEffect;
    [SerializeField] private float speed = 20f;
    [SerializeField] private float lifeTime = 3f;

    private float timer;

    public override void Spawned()
    {
        timer = 0f;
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
        if (Runner.IsServer && !other.CompareTag("Player"))
        {
            if (hitEffect != null)
            {
                var effect = Instantiate(hitEffect, transform.position, Quaternion.identity);
                Destroy(effect, 0.5f);
            }

            Runner.Despawn(Object);
        }
    }
}
