using Fusion;
using UnityEngine;

public class DespawnAfterTime : NetworkBehaviour
{
    [SerializeField] private float lifeTime = 0.5f; // Match your effect duration
    private float _timer;

    public override void Spawned()
    {
        _timer = 0f;
    }

    public override void FixedUpdateNetwork()
    {
        _timer += Runner.DeltaTime;
        if (_timer >= lifeTime && Runner.IsServer)
        {
            Runner.Despawn(Object);
        }
    }
}