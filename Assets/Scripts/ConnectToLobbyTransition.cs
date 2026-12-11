using UnityEngine;
using UnityEngine.SceneManagement;

// Lives on Canvas/UIPanelManager in ConnectScene. The lobby is part of ConnectScene itself:
// its UI panels (LobbyPanel, Figma Character Selection, Figma Waiting Room) sit under the main
// Canvas next to the menu panels, and the lobby uses ConnectScene's own camera, light and floor.
// Entering the lobby only switches the menu off and the lobby panels + player camera on.
public class ConnectToLobbyTransition : MonoBehaviour
{
    [Tooltip("Old connect panel hidden once the lobby starts.")]
    [SerializeField] private GameObject connectUIRoot;
    [Tooltip("Canvas/LobbyPanel (Lobby + Character Selection managers). Inactive until the lobby starts.")]
    [SerializeField] private GameObject lobbyPanel;
    [Tooltip("Lobby screens hidden again when gameplay starts (Character Selection, Waiting Room).")]
    [SerializeField] private GameObject[] lobbyScreens;
    [Tooltip("ConnectScene's Main Camera. Its CameraFollow is switched on in the lobby.")]
    [SerializeField] private CameraFollow lobbyCamera;
    [SerializeField] private GameObject connectFloor;
    [SerializeField] private Light lobbySun;

    private bool _entered;

    private void Update()
    {
        if (_entered) return;

        var gm = NetworkGameManager.Instance;
        // The old instance can remain reachable for a frame after Fusion invalidates it.
        if (gm == null || !gm.IsReady || gm.Object == null || !gm.Object.IsValid) return;
        _entered = true;

        connectUIRoot.SetActive(false);
        if (NetworkBootstrap.MigrationResumedPastLobby || gm.CurrentPhase != NetworkGameManager.GamePhase.Lobby)
        {
            // A migrated match starts with a fresh Connect hierarchy. Never restore lobby UI
            // into gameplay. Keep the Connect camera until the gameplay camera is available.
            HideLobby();
            return;
        }

        var scene = gameObject.scene;
        if (scene.IsValid() && scene.isLoaded && SceneManager.GetActiveScene() != scene)
            SceneManager.SetActiveScene(scene);

        RenderSettings.sun = lobbySun;
        lobbyCamera.enabled = true;
        lobbyPanel.SetActive(true);
        // Keep the Connect floor until gameplay geometry is in the runner's physics scene.
    }

    internal void FinishGameplayHandoff()
    {
        connectUIRoot.SetActive(false);
        if (RenderSettings.sun == lobbySun) RenderSettings.sun = null;
        HideLobby();
        lobbyCamera.gameObject.SetActive(false);
        connectFloor.SetActive(false);
    }

    private void HideLobby()
    {
        lobbyPanel.SetActive(false);
        if (lobbyScreens != null)
            foreach (var screen in lobbyScreens)
                if (screen != null) screen.SetActive(false);
    }
}
