using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ConnectionManager : MonoBehaviour
{
    [SerializeField] private NetworkRunner _runnerPrefab;    
    private NetworkRunner _runner;

    private void Start()
    {
        StartGame(GameMode.AutoHostOrClient);
    }

    async void StartGame(GameMode mode)
    {
        Debug.Log("Starting game...");

        _runner = Instantiate(_runnerPrefab);
        _runner.name = "NetworkRunner";
        Debug.Log($"Runner created: {_runner != null}");

        PlayerSpawner spawner = GetComponent<PlayerSpawner>();
        Debug.Log($"Spawner found: {spawner != null}");

        _runner.AddCallbacks(spawner);
        Debug.Log("Callbacks added");

        var scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex);
        Debug.Log($"Using scene index: {scene.AsIndex}");

        await _runner.StartGame(new StartGameArgs()
        {
            GameMode = mode,
            SessionName = "FusionDemo",
            Scene = scene,
            SceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>(),
            PlayerCount = 4
        });

        Debug.Log("Game started");
    }
}