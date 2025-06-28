using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class PlayerSpawner : MonoBehaviour, INetworkRunnerCallbacks
{
    [SerializeField] private NetworkObject _playerPrefab;
    public TopDownMovement _inputActions;

    private void Awake()
    {
        Debug.Log("PlayerSpawner.Awake() called");
        _inputActions = new TopDownMovement();
        _inputActions.Enable();
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (runner.IsServer)
        {
            Vector3 spawnPos = new Vector3(Random.Range(-3, 3), Random.Range(-3, 3), 0);

            runner.Spawn(_playerPrefab, spawnPos, Quaternion.identity, player);
        }
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        Vector2 move = _inputActions.Player.Move.ReadValue<Vector2>();
        Vector2 look = _inputActions.Player.Look.ReadValue<Vector2>();
        bool fire = _inputActions.Player.Fire.IsPressed(); // or WasPressedThisFrame()

        NetworkButtons buttons = default;
        if (fire)
            buttons.SetDown(0); // fire is button 0

        NetworkInputData inputData = new NetworkInputData
        {
            Movement = move,
            Look = look,
            Buttons = buttons
        };

        input.Set(inputData);
    }


    public void OnConnectedToServer(NetworkRunner runner)
    {
        _inputActions?.Enable();
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        _inputActions?.Disable();
    }

    // Required empty callbacks
    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }
    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
    public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    public void OnSceneLoadDone(NetworkRunner runner) { }
    public void OnSceneLoadStart(NetworkRunner runner) { }
    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
}

public struct NetworkInputData : INetworkInput
{
    public Vector2 Movement;
    public Vector2 Look;
    public NetworkButtons Buttons;
}
