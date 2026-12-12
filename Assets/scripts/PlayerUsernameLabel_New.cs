using Fusion;
using TMPro;
using UnityEngine;

public class PlayerUsernameLabel_New : NetworkBehaviour
{
    [Networked] private NetworkString<_32> _username { get; set; }

    [Networked] private NetworkObject Player { get; set; }

    [SerializeField] private Canvas _canvas;
    [SerializeField] private TMP_Text _usernameText;
    [SerializeField] private Vector3 offset = new Vector3(0, 1.5f, 0);

    private TopDown2DPlayerController playerController;
    private string _lastUsername = "";

    public void Initialize(NetworkObject player)
    {
        Player = player;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    public void RPC_SetUsernameLabel(string username)
    {
        if (Object.HasStateAuthority)
        {
            _username = username;
        }
    }

    /// <summary>
    /// Set the player username.
    /// </summary>
    public void SetUsernameLabel(string username)
    {
        _username = username;
    }

    public override void Spawned()
    {
        // Get player controller reference
        if (Player != null && Player.TryGetComponent<TopDown2DPlayerController>(out var controller))
        {
            playerController = controller;
        }

        // Initialize text
        _canvas.worldCamera = Camera.main;
        _usernameText.SetText(_username.ToString());
        _lastUsername = _username.ToString();
    }

    public override void Render()
    {
        // Update text if username changed
        string currentUsername = _username.ToString();
        if (currentUsername != _lastUsername)
        {
            _usernameText.SetText(currentUsername);
            _lastUsername = currentUsername;
        }

        if (playerController == null)
        {
            // Try to get player controller if not set
            if (Player != null && Player.TryGetComponent<TopDown2DPlayerController>(out var controller))
            {
                playerController = controller;
            }
            else
            {
                _usernameText.gameObject.SetActive(false);
                return;
            }
        }

        if (playerController.IsAlive == false)
        {
            _usernameText.gameObject.SetActive(false);
            return;
        }

        _usernameText.gameObject.SetActive(true);

        // Update position
        transform.position = playerController.transform.position + offset;

        // Update text to include score
        string username = _username.ToString();
        int score = playerController.Score;
        _usernameText.SetText($"{username} [Score:{score}]");
    }
}