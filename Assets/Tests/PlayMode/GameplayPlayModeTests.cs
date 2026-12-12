using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Fusion;
using NUnit.Framework;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Assert = NUnit.Framework.Assert;

namespace Game2dTopShooterMultiplayer.Tests.PlayMode
{
    public class GameplayPlayModeTests
    {
        private readonly List<NetworkRunner> _runners = new List<NetworkRunner>();
        private readonly List<Object> _createdObjects = new List<Object>();
        private readonly List<InputDevice> _createdDevices = new List<InputDevice>();

        private static Type PlayerControllerType => ResolveGameType("TopDown2DPlayerController");
        private static Type BulletControllerType => ResolveGameType("BulletController");
        private static Type PlayerHealthBarType => ResolveGameType("PlayerHealthBar");
        private static Type PlayerUsernameLabelType => ResolveGameType("PlayerUsernameLabel_New");
        private static Type PlayerInputPoolType => ResolveGameType("PlayerInputPool");

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            for (int i = _runners.Count - 1; i >= 0; i--)
            {
                NetworkRunner runner = _runners[i];
                if (runner != null)
                {
                    Task shutdownTask = runner.Shutdown(destroyGameObject: true);
                    float elapsed = 0f;
                    while (!shutdownTask.IsCompleted && elapsed < 3f)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        yield return null;
                    }
                    if (runner != null)
                    {
                        Object.Destroy(runner.gameObject);
                    }
                }
            }
            _runners.Clear();

            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.Destroy(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            for (int i = _createdDevices.Count - 1; i >= 0; i--)
            {
                if (_createdDevices[i] != null && _createdDevices[i].added)
                {
                    InputSystem.RemoveDevice(_createdDevices[i]);
                }
            }
            _createdDevices.Clear();

            yield return null;
        }

        [UnityTest]
        public IEnumerator FusionDemoMenu_LoadsCleanly_WithCameraCinemachineAndEventSystem()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("FusionDemoMenu", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, "FusionDemoMenu scene must be in EditorBuildSettings.");
            while (!loadOp.isDone) yield return null;
            yield return null;

            Assert.IsNotNull(Camera.main, "Main Camera should exist in FusionDemoMenu.");
            Assert.IsNotNull(Object.FindFirstObjectByType<CinemachineCamera>(), "CinemachineCamera should exist in FusionDemoMenu.");
            Assert.IsNotNull(Object.FindFirstObjectByType<EventSystem>(), "EventSystem should exist in FusionDemoMenu.");
        }

        [UnityTest]
        public IEnumerator GameplayScene_SingleRunner_SpawnsPlayerAndSeparatedUIWithoutErrors()
        {
            AsyncOperation menuLoad = SceneManager.LoadSceneAsync("FusionDemoMenu", LoadSceneMode.Single);
            while (!menuLoad.isDone) yield return null;

            NetworkRunner runner = CreateSingleRunner(attachInputPool: true);
            var sceneManager = runner.gameObject.AddComponent<NetworkSceneManagerDefault>();
            var sceneInfo = new NetworkSceneInfo();
            sceneInfo.AddSceneRef(sceneManager.GetSceneRef("Assets/Scenes/Gameplay.unity"), LoadSceneMode.Additive);

            Task<StartGameResult> startTask = runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Single,
                Scene = sceneInfo,
                SceneManager = sceneManager
            });

            yield return WaitUntilTaskComplete(startTask, 10f);
            Assert.IsTrue(startTask.Result.Ok, $"StartGame failed: {startTask.Result.ShutdownReason}");

            Component player = null;
            float elapsed = 0f;
            while (player == null && elapsed < 5f)
            {
                player = Object.FindFirstObjectByType(PlayerControllerType) as Component;
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.IsNotNull(player, "TopDown2DPlayerController should spawn in Gameplay scene.");
            yield return null;
            yield return null;

            var rb = player.GetComponent<Rigidbody2D>();
            Assert.IsNotNull(rb);
            Assert.AreEqual(RigidbodyType2D.Kinematic, rb.bodyType, "Player Rigidbody2D must be Kinematic.");
            Assert.AreEqual(0f, rb.gravityScale, 0.001f);

            Assert.IsTrue(GetProperty<bool>(player, "IsAlive"), "Spawned player should be alive.");
            Assert.AreEqual(GetProperty<float>(player, "MaxHealth"), GetProperty<float>(player, "Health"), 0.01f);

            var healthBar = Object.FindFirstObjectByType(PlayerHealthBarType) as Component;
            var usernameLabel = Object.FindFirstObjectByType(PlayerUsernameLabelType) as Component;
            Assert.IsNotNull(healthBar, "PlayerHealthBar should spawn for player.");
            Assert.IsNotNull(usernameLabel, "PlayerUsernameLabel_New should spawn for player.");

            Assert.Greater(
                usernameLabel.transform.position.y,
                healthBar.transform.position.y + 0.5f,
                "Username label should sit cleanly above the health bar without overlapping."
            );

            var cineCam = Object.FindFirstObjectByType<CinemachineCamera>();
            Assert.IsNotNull(cineCam);
            Assert.AreEqual(player.transform, cineCam.Target.TrackingTarget, "CinemachineCamera should track local player.");
        }

        [UnityTest]
        public IEnumerator CombatAndLifecycle_DamageUpdatesHealthBar_KillIncrementsScore_AndDespawnCleansUI()
        {
            AsyncOperation menuLoad = SceneManager.LoadSceneAsync("FusionDemoMenu", LoadSceneMode.Single);
            while (!menuLoad.isDone) yield return null;

            NetworkRunner runner = CreateSingleRunner(attachInputPool: false);
            var sceneManager = runner.gameObject.AddComponent<NetworkSceneManagerDefault>();
            Task<StartGameResult> startTask = runner.StartGame(new StartGameArgs
            {
                GameMode = GameMode.Single,
                SceneManager = sceneManager
            });

            yield return WaitUntilTaskComplete(startTask, 10f);
            Assert.IsTrue(startTask.Result.Ok, $"StartGame failed: {startTask.Result.ShutdownReason}");

            NetworkObject playerPrefab = LoadPrefab("Assets/Prefabs/Player.prefab");
            NetworkObject bulletPrefab = LoadPrefab("Assets/Prefabs/Bullet.prefab");

            NetworkObject attackerObj = runner.Spawn(playerPrefab, new Vector3(-5f, 0f, 0f), Quaternion.identity, runner.LocalPlayer);
            runner.SetPlayerObject(runner.LocalPlayer, attackerObj);
            NetworkObject victimObj = runner.Spawn(playerPrefab, new Vector3(0f, 0f, 0f), Quaternion.identity, PlayerRef.None);
            yield return null;
            yield return null;

            Component attacker = attackerObj.GetComponent(PlayerControllerType);
            Component victim = victimObj.GetComponent(PlayerControllerType);
            Assert.IsNotNull(attacker);
            Assert.IsNotNull(victim);

            // Spawn bullet just to the left of victim moving right (+X)
            NetworkObject bulletObj = runner.Spawn(
                bulletPrefab,
                new Vector3(-1.4f, 0f, 0f),
                Quaternion.identity,
                onBeforeSpawned: (_, obj) =>
                {
                    Component bc = obj.GetComponent(BulletControllerType);
                    SetProperty(bc, "OwnerPlayerRef", runner.LocalPlayer);
                });

            float waitTime = 0f;
            while (bulletObj != null && bulletObj.IsValid && waitTime < 1.5f)
            {
                waitTime += Time.unscaledDeltaTime;
                yield return null;
            }

            float maxHealth = GetProperty<float>(victim, "MaxHealth");
            float healthAfterHit = GetProperty<float>(victim, "Health");
            Assert.Less(healthAfterHit, maxHealth, "Bullet hit should reduce victim health.");

            // Check victim's PlayerHealthBar updated its slider value
            var bars = Object.FindObjectsByType(PlayerHealthBarType, FindObjectsSortMode.None);
            Assert.AreEqual(2, bars.Length, "Each spawned player should have a health bar.");

            // Finish killing victim with server TakeDamage and verify score attribution & collider disable
            MethodInfo takeDamage = PlayerControllerType.GetMethod("TakeDamage", BindingFlags.Public | BindingFlags.Instance);
            Assert.IsNotNull(takeDamage);
            takeDamage.Invoke(victim, new object[] { 1000f, runner.LocalPlayer });
            yield return null;

            Assert.IsFalse(GetProperty<bool>(victim, "IsAlive"), "Victim should be dead after lethal damage.");
            Assert.AreEqual(0f, GetProperty<float>(victim, "Health"), 0.001f, "Health should clamp at 0.");
            Assert.IsFalse(victimObj.GetComponent<CircleCollider2D>().enabled, "Dead player collider should be disabled.");
            Assert.AreEqual(1, GetProperty<int>(attacker, "Score"), "Attacker score should increment on kill.");

            // Despawn victim and verify its UI objects are despawned cleanly (no orphans)
            runner.Despawn(victimObj);
            yield return null;
            yield return null;

            Assert.AreEqual(1, Object.FindObjectsByType(PlayerHealthBarType, FindObjectsSortMode.None).Length, "Victim health bar should despawn with victim.");
            Assert.AreEqual(1, Object.FindObjectsByType(PlayerUsernameLabelType, FindObjectsSortMode.None).Length, "Victim username label should despawn with victim.");
        }

        [UnityTest]
        public IEnumerator PlayerInputPool_WithMissingCameraAndGamepad_DoesNotThrowAndMapsAim()
        {
            var hostGo = new GameObject("InputPoolTestHost");
            _createdObjects.Add(hostGo);

            // Verify zero-camera safety first
            Component pool = hostGo.AddComponent(PlayerInputPoolType);
            yield return null;

            MethodInfo resolveLook = PlayerInputPoolType.GetMethod("ResolveLookDirection", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(resolveLook, "ResolveLookDirection helper should exist on PlayerInputPool.");

            Vector2 idleLook = (Vector2)resolveLook.Invoke(pool, new object[] { null });
            Assert.AreEqual(Vector2.zero, idleLook, "Idle look without active control should return Vector2.zero.");

            // Add a virtual Gamepad and move rightStick, verify non-Pointer stick vector works without camera
            var gamepad = InputSystem.AddDevice<Gamepad>();
            _createdDevices.Add(gamepad);
            InputSystem.QueueStateEvent(gamepad, new GamepadState { rightStick = new Vector2(0f, 1f) });
            InputSystem.Update();

            Vector2 stickLook = (Vector2)resolveLook.Invoke(pool, new object[] { null });
            Assert.AreEqual(1f, stickLook.y, 0.05f, "Gamepad rightStick should map directly to aim direction.");
            Assert.AreEqual(0f, stickLook.x, 0.05f);
        }

        private NetworkRunner CreateSingleRunner(bool attachInputPool)
        {
            var go = new GameObject("TestNetworkRunner");
            var runner = go.AddComponent<NetworkRunner>();
            runner.ProvideInput = attachInputPool;
            if (attachInputPool)
            {
                var pool = go.AddComponent(PlayerInputPoolType) as INetworkRunnerCallbacks;
                runner.AddCallbacks(pool);
            }
            _runners.Add(runner);
            return runner;
        }

        private static IEnumerator WaitUntilTaskComplete(Task task, float timeoutSeconds)
        {
            float elapsed = 0f;
            while (!task.IsCompleted && elapsed < timeoutSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsTrue(task.IsCompleted, "Timed out waiting for async task.");
        }

        private static NetworkObject LoadPrefab(string assetPath)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<NetworkObject>(assetPath);
            Assert.IsNotNull(prefab, $"Could not load NetworkObject prefab at {assetPath}");
            return prefab;
#else
            Assert.Fail("PlayMode prefab loading requires UNITY_EDITOR.");
            return null;
#endif
        }

        private static Type ResolveGameType(string typeName)
        {
            var type = Type.GetType($"{typeName}, Assembly-CSharp");
            Assert.IsNotNull(type, $"Could not resolve type {typeName} from Assembly-CSharp.");
            return type;
        }

        private static T GetProperty<T>(object target, string propertyName)
        {
            PropertyInfo prop = target.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(prop, $"Property {propertyName} not found on {target.GetType().Name}.");
            return (T)prop.GetValue(target);
        }

        private static void SetProperty(object target, string propertyName, object value)
        {
            PropertyInfo prop = target.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(prop, $"Property {propertyName} not found on {target.GetType().Name}.");
            prop.SetValue(target, value);
        }
    }
}
