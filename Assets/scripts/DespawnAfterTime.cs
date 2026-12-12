using Fusion;
using UnityEngine;

public class DespawnAfterTime : NetworkBehaviour
{
    [SerializeField] private float lifeTime = 0.5f; // Match your effect duration
    [Networked] private TickTimer _despawnTimer { get; set; }

    public override void Spawned()
    {
        if (Object.HasStateAuthority)
        {
            _despawnTimer = TickTimer.CreateFromSeconds(Runner, lifeTime);
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (Object.HasStateAuthority && _despawnTimer.Expired(Runner))
        {
            Runner.Despawn(Object);
        }
    }
}