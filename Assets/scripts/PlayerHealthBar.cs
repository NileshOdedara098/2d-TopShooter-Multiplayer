using Fusion;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealthBar : NetworkBehaviour
{
    [SerializeField] private Canvas canvasRef;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Gradient healthGradient;
    [SerializeField] private Image healthFill;
    [SerializeField] private Vector3 offset = new Vector3(0, 1.5f, 0);

    [Networked] private NetworkObject Player { get; set; }
    private TopDown2DPlayerController playerController;
    private float maxHealthValue;
    private float lastKnownHealth;

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_Initialize(NetworkObject player)
    {
        Player = player;
    }

    public override void Spawned()
    {
        if (Player != null && Player.TryGetComponent<TopDown2DPlayerController>(out var controller))
        {
            playerController = controller;
            maxHealthValue = playerController.MaxHealth;
            lastKnownHealth = playerController.Health;

            healthSlider.maxValue = maxHealthValue;
            healthSlider.value = lastKnownHealth;
            healthFill.color = healthGradient.Evaluate(1f);
        }
        canvasRef.worldCamera = Camera.main;
    }

    public override void Render()
    {
        // Try to get player controller if not set
        if (playerController == null && Player != null)
        {
            if (Player.TryGetComponent<TopDown2DPlayerController>(out var controller))
            {
                playerController = controller;
                maxHealthValue = playerController.MaxHealth;
                lastKnownHealth = playerController.Health;

                healthSlider.maxValue = maxHealthValue;
                healthSlider.value = lastKnownHealth;
                healthFill.color = healthGradient.Evaluate(1f);
            }
        }

        if (playerController == null)
        {
            healthSlider.gameObject.SetActive(false);
            return;
        }

        if (!playerController.IsAlive)
        {
            healthSlider.gameObject.SetActive(false);
            return;
        }

        healthSlider.gameObject.SetActive(true);

        // Update health if changed
        if (playerController.Health != lastKnownHealth)
        {
            lastKnownHealth = playerController.Health;
            healthSlider.value = lastKnownHealth;

            float healthPercent = Mathf.Clamp01(lastKnownHealth / maxHealthValue);
            healthFill.color = healthGradient.Evaluate(healthPercent);
        }

        // Update position
        transform.position = playerController.transform.position + offset;
    }
}