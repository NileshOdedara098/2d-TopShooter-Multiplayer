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

    public void Initialize(NetworkObject player)
    {
        Player = player;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_Initialize(NetworkObject player)
    {
        if (Object.HasStateAuthority)
        {
            Player = player;
        }
    }

    public override void Spawned()
    {
        if (Player != null && Player.TryGetComponent<TopDown2DPlayerController>(out var controller))
        {
            BindPlayerController(controller);
        }

        if (canvasRef != null)
        {
            canvasRef.worldCamera = Camera.main;
        }
    }

    public override void Render()
    {
        // Try to get player controller if not set
        if (playerController == null && Player != null)
        {
            if (Player.TryGetComponent<TopDown2DPlayerController>(out var controller))
            {
                BindPlayerController(controller);
            }
        }

        if (healthSlider == null) return;

        if (playerController == null || !playerController.IsAlive)
        {
            healthSlider.gameObject.SetActive(false);
            return;
        }

        healthSlider.gameObject.SetActive(true);

        // Update health if changed
        if (!Mathf.Approximately(playerController.Health, lastKnownHealth))
        {
            UpdateHealthVisual(playerController.Health);
        }

        // Update position
        transform.position = playerController.transform.position + offset;
    }

    private void BindPlayerController(TopDown2DPlayerController controller)
    {
        playerController = controller;
        maxHealthValue = playerController.MaxHealth;
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealthValue;
        }
        UpdateHealthVisual(playerController.Health);
    }

    private void UpdateHealthVisual(float currentHealth)
    {
        lastKnownHealth = currentHealth;
        if (healthSlider != null)
        {
            healthSlider.value = lastKnownHealth;
        }

        if (healthFill != null && healthGradient != null)
        {
            float healthPercent = maxHealthValue > 0f ? Mathf.Clamp01(lastKnownHealth / maxHealthValue) : 0f;
            healthFill.color = healthGradient.Evaluate(healthPercent);
        }
    }
}