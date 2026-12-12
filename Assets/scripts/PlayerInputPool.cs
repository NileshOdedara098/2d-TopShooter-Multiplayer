using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInputPool : MonoBehaviour, INetworkRunnerCallbacks
{
    public static PlayerInputPool instance = null;
    public TopDownMovement _inputActions;
    private Camera _cachedCamera;
    private int _lastCameraSearchFrame = -1;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        _inputActions = new TopDownMovement();
        _inputActions.Enable();
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }

        _inputActions?.Disable();
        _inputActions?.Dispose();
        _inputActions = null;
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        if (_inputActions == null) return;

        Vector2 move = _inputActions.Player.Move.ReadValue<Vector2>();

        Camera activeCamera = ResolveActiveCamera();

        // Calculate look direction locally using player's position and mouse position
        Vector2 lookDirection = Vector2.zero;
        var localPlayer = runner.GetPlayerObject(runner.LocalPlayer);
        if (localPlayer != null && activeCamera != null)
        {
            Vector2 mouseScreen = _inputActions.Player.Look.ReadValue<Vector2>();
            Vector3 mouseWorld = activeCamera.ScreenToWorldPoint(
                new Vector3(mouseScreen.x, mouseScreen.y, -activeCamera.transform.position.z)
            );

            Vector2 toMouse = (Vector2)(mouseWorld - localPlayer.transform.position);
            if (toMouse.sqrMagnitude > 0.0001f)
            {
                lookDirection = toMouse.normalized;
            }
        }

        bool fire = _inputActions.Player.Fire.IsPressed(); // or WasPressedThisFrame()

        NetworkButtons buttons = default;
        if (fire)
            buttons.SetDown(0); // fire is button 0

        NetworkInputData inputData = new NetworkInputData
        {
            Movement = move,
            Look = lookDirection, // Send direction instead of screen coordinates
            Buttons = buttons
        };

        input.Set(inputData);
    }

    // Forward session updates to ConnectionManager
    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessions)
    {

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
    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data) { }
    private Camera ResolveActiveCamera()
    {
        if (_cachedCamera != null && _cachedCamera.isActiveAndEnabled)
        {
            return _cachedCamera;
        }

        if (_lastCameraSearchFrame == Time.frameCount)
        {
            return null;
        }

        _lastCameraSearchFrame = Time.frameCount;
        Camera candidate = Camera.main;
        if (candidate == null || !candidate.isActiveAndEnabled)
        {
            candidate = FindFirstObjectByType<Camera>();
        }
        _cachedCamera = (candidate != null && candidate.isActiveAndEnabled) ? candidate : null;
        return _cachedCamera;
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
        _cachedCamera = null;
        _lastCameraSearchFrame = -1;
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
        _cachedCamera = null;
        _lastCameraSearchFrame = -1;
    }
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
