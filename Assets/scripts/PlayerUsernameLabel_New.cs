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
    private NetworkString<_32> _lastNetworkUsername;
    private int _lastScore = int.MinValue;

    public void Initialize(NetworkObject player)
    {
        Player = player;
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
        if (Player != null && Player.IsValid && Player.TryGetComponent<TopDown2DPlayerController>(out var controller))
        {
            playerController = controller;
        }

        if (_canvas != null)
        {
            _canvas.worldCamera = Camera.main;
        }

        if (_usernameText != null)
        {
            _lastNetworkUsername = _username;
            if (playerController != null && playerController.Object != null && playerController.Object.IsValid)
            {
                _lastScore = playerController.Score;
                _usernameText.SetText($"{_lastNetworkUsername.Value} [Score:{_lastScore}]");
            }
            else
            {
                _usernameText.SetText(_lastNetworkUsername.Value);
            }
        }
    }

    public override void Render()
    {
        if (_usernameText == null) return;

        if (playerController == null)
        {
            // Try to get player controller if not set
            if (Player != null && Player.IsValid && Player.TryGetComponent<TopDown2DPlayerController>(out var controller))
            {
                playerController = controller;
            }
            else
            {
                _usernameText.gameObject.SetActive(false);
                return;
            }
        }

        if (playerController.Object == null || !playerController.Object.IsValid || !playerController.IsAlive)
        {
            _usernameText.gameObject.SetActive(false);
            return;
        }

        _usernameText.gameObject.SetActive(true);

        // Update position
        transform.position = playerController.transform.position + offset;

        // Update text only when username or score changed (zero-alloc compare)
        NetworkString<_32> currentUsername = _username;
        int score = playerController.Score;
        if (!currentUsername.Equals(_lastNetworkUsername) || score != _lastScore)
        {
            _lastNetworkUsername = currentUsername;
            _lastScore = score;
            _usernameText.SetText($"{currentUsername.Value} [Score:{score}]");
        }
    }
}