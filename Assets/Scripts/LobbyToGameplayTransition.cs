using System.Collections;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

// Transitions the local scene presentation after the authoritative lobby phase ends.
[RequireComponent(typeof(ConnectToLobbyTransition))]
public class LobbyToGameplayTransition : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "GameplayScene";

    private bool _triggered;

    private void Update()
    {
        if (_triggered) return;

        var gm = NetworkGameManager.Instance;
        if (gm == null || !gm.IsReady) return;

        // CONFIRMED LIVE BUG this guards against: same race as LobbyUIManager's own
        // Object.IsValid check — during a Host Migration, the OLD (about-to-be-
        // destroyed) NetworkGameManager stays reachable via the static Instance for
        // one more frame (GameObject not destroyed yet, plain IsReady bool still
        // true) even though Fusion has already torn down its networked backing as
        // part of runner.Shutdown(). Reading CurrentPhase on it threw
        // InvalidOperationException ("Networked properties can only be accessed
        // when Spawned() has been called"), caught live on a client mid-migration.
        // Checking Object.IsValid first avoids ever touching a Fusion-invalidated
        // networked property.
        if (gm.Object == null || !gm.Object.IsValid) return;

        if (gm.CurrentPhase == NetworkGameManager.GamePhase.Lobby && !NetworkBootstrap.MigrationResumedPastLobby) return;
        _triggered = true;
        StartCoroutine(TransitionToGameplay(NetworkBootstrap.MigrationResumedPastLobby, gm.Runner));
    }

    private IEnumerator TransitionToGameplay(bool restoredByMigration, NetworkRunner runner)
    {
        if (restoredByMigration)
        {
            // Fusion restores the gameplay scene for a migration that resumed past Lobby.
            // It may appear a few frames after the resumed phase; don't load a duplicate.
            while (runner != null && runner.IsRunning && !ResolveGameplayScene().IsValid())
                yield return null;
            if (runner == null || !runner.IsRunning) yield break;
        }
        else if (!ResolveGameplayScene().IsValid())
        {
            // A migration that resumed IN the lobby can reach this path later via Start Game.
            yield return SceneManager.LoadSceneAsync(gameplaySceneName, LoadSceneMode.Additive);
        }

        // ===================================================================
        // Move GameplayScene's contents into the RUNNER'S OWN simulation scene.
        // ===================================================================
        //
        // CONFIRMED LIVE BUG — this is the one that made players "walk fine on the
        // old plane, then fall straight through the grass and keep falling forever".
        //
        // Fusion does not simulate in Unity's default physics scene. This runner
        // creates its OWN PhysicsScene, and SimpleKCC on the player prefab does all
        // of its ground checks against that one (runner.GetPhysicsScene()), NOT
        // against Physics.defaultPhysicsScene. Measured live during a real match:
        //
        //     runnerPhysicsScene == Physics.defaultPhysicsScene   ->  False
        //     player  scene = NetworkRunner_Host_..._[Player:1]   ->  runner physics
        //     Lawn    scene = GameplayScene                       ->  DEFAULT physics
        //     runnerPhysics.Raycast(under the player)             ->  NOTHING
        //     Physics.Raycast(same ray, default scene)            ->  hits Lawn
        //
        // ConnectScene's content works because Fusion merged it into the runner's
        // scene when the runner started, so it lives in the runner's physics scene.
        // But GameplayScene is loaded here with a plain SceneManager.LoadSceneAsync,
        // which leaves every collider in it — the whole school, every floor slab,
        // every wall, the lawn — in the DEFAULT physics scene, completely invisible
        // to the character controller. The level was, from the player's point of
        // view, simply not there. That is why they only fell once ConnectScene's
        // plane stopped holding them up, and why the fall never ended: there is no
        // geometry at all in the runner's physics scene below y = 0.
        //
        // This also explains why every static check passed while the game was
        // broken. Editor-side raycasts, capsule casts and the floor-hole sweep all
        // query the default physics scene, where the geometry genuinely is solid.
        // Only a query through runner.GetPhysicsScene() shows the hole.
        //
        // Moving the roots across puts the level in the same physics scene as the
        // players. RenderSettings (skybox, ambient, fog) stay with the GameplayScene
        // asset itself rather than its GameObjects, so the SetActiveScene call below
        // still applies the right lighting even though the scene is left empty.
        if (runner != null)
        {
            Scene simulationScene = runner.SimulationUnityScene;
            Scene loadedGameplay = SceneManager.GetSceneByName(gameplaySceneName);

            if (simulationScene.IsValid() && loadedGameplay.IsValid() && loadedGameplay.isLoaded
                && loadedGameplay != simulationScene)
            {
                GameObject[] gameplayRoots = loadedGameplay.GetRootGameObjects();
                foreach (GameObject gameplayRoot in gameplayRoots)
                {
                    SceneManager.MoveGameObjectToScene(gameplayRoot, simulationScene);
                }
                Debug.Log($"[LobbyToGameplayTransition] Moved {gameplayRoots.Length} root object(s) from {gameplaySceneName} into the runner's simulation scene '{simulationScene.name}' so their colliders exist in Fusion's physics scene.");
            }
        }
        else
        {
            Debug.LogError("[LobbyToGameplayTransition] No NetworkRunner available — GameplayScene's colliders will stay in the default physics scene and players will fall through the level.");
        }

        // Even if gameplay was already present, complete the camera/UI handoff.
        var desiredActiveScene = ResolveGameplayScene();
        if (!desiredActiveScene.IsValid())
        {
            Debug.LogError("[LobbyToGameplayTransition] Gameplay content is unavailable; keeping the lobby floor.");
            yield break;
        }

        SceneManager.SetActiveScene(desiredActiveScene);
        GetComponent<ConnectToLobbyTransition>().FinishGameplayHandoff();

        // Bring the discussion room up NOW, in this same transition, instead of
        // loading it each time Discussion starts.
        //
        // Per-round loading would mean an async scene load landing on the exact tick
        // the Host wants to teleport ten players into that room — the teleport would
        // run against a room that does not exist yet, and every peer would be racing
        // its own copy of that load independently. Loading it once, up front, means
        // that by the time the first Discussion arrives (several phases later) the
        // room is guaranteed present, already inside the runner's physics scene, and
        // already parked at DiscussionRoom.WorldOrigin on every peer — which is what
        // makes the Host's computed seat positions land in the same place on every
        // client. It costs one additive scene sitting 300m above the map that nothing
        // renders until somebody is standing in it.
        //
        // Deliberately placed AFTER SetActiveScene so the active scene stays
        // GameplayScene and the school's skybox/lighting are the ones that apply.
        yield return DiscussionRoom.LoadAndPlace(runner);

    }

    private Scene ResolveGameplayScene()
    {
        var scene = SceneManager.GetSceneByName(gameplaySceneName);
        if (scene.IsValid() && scene.isLoaded) return scene;

        // Fusion can merge gameplay under a wrapper. Its scene is the actual content
        // scene, unlike the runner object's special DontDestroyOnLoad scene.
        var wrapper = GameObject.Find("[" + gameplaySceneName + "]");
        return wrapper != null ? wrapper.scene : default;
    }
}
