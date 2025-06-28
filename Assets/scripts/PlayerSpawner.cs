using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static PlayerController;
using Random = UnityEngine.Random;

public class PlayerSpawner : MonoBehaviour, INetworkRunnerCallbacks
{
    [SerializeField] private NetworkObject _playerPrefab;
    private TopDownMovement _inputActions;
    private NetworkInputData _inputData;

    private void Awake()
    {
        Debug.Log("PlayerSpawner.Awake() called");
        _inputActions = new TopDownMovement();

        // TEMPORARY: Force keyboard input
        InputSystem.AddDevice<Keyboard>();
        InputSystem.AddDevice<Mouse>();

        Debug.Log($"Input actions created: {_inputActions != null}");
        _inputActions.Player.Enable();
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"Player joined: {player}");

        if (runner.IsServer)
        {
            Debug.Log($"Spawning player for {player}");
            Vector3 spawnPos = new Vector3(Random.Range(-3, 3), Random.Range(-3, 3), 0);

            NetworkObject playerObj = runner.Spawn(
                _playerPrefab,
                spawnPos,
                Quaternion.identity,
                player
            );
        }
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        // Debug 1: Check if input actions system exists
        if (_inputActions == null)
        {
            Debug.LogError("OnInput: _inputActions is null! Input won't be processed.");
            return;
        }        

        // Create new input data structure
        var inputData = new NetworkInputData();

        try
        {
            // Debug 4: Attempt to read each input value
            if (_inputActions.Player.Move != null)
            {
                inputData.Movement = _inputActions.Player.Move.ReadValue<Vector2>();
                // Debug.Log($"Move input: {inputData.Movement}");
            }
            else
            {
                Debug.LogWarning("Move action is missing!");
            }

            if (_inputActions.Player.Look != null)
            {
                inputData.Look = _inputActions.Player.Look.ReadValue<Vector2>();
                // Debug.Log($"Look input: {inputData.Look}");
            }
            else
            {
                Debug.LogWarning("Look action is missing!");
            }

            if (_inputActions.Player.Fire != null)
            {
                inputData.Fire = _inputActions.Player.Fire.triggered;
                // Debug.Log($"Fire triggered: {inputData.Fire}");
            }
            else
            {
                Debug.LogWarning("Fire action is missing!");
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
        }

        // Set the input for this tick
        input.Set(inputData);
        // Debug.Log("Input packaged and sent");
    }

    public void OnConnectedToServer(NetworkRunner runner)
    {
        Debug.Log("Connected to server - enabling input");

        if (_inputActions != null)
        {
            Debug.Log("Enabling Player input actions");
            _inputActions.Player.Enable();
            Debug.Log("Player input actions enabled");
        }
        else
        {
            Debug.LogError("Cannot enable input - _inputActions is null!");
        }
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        Debug.Log($"Disconnected from server: {reason}");
        if (_inputActions != null)
        {
            Debug.Log("Disabling Player input actions");
            _inputActions.Player.Disable();
        }
    }

    // Other required callbacks with empty implementations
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