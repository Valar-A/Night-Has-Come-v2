using System.Collections.Generic;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbyUIManager : MonoBehaviour
{
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private Button startGameButton;
    [SerializeField] private TMP_Text gameCodeText;

    private FigmaWaitingRoom _waiting;
    private readonly List<PlayerRef> _players = new();
    private readonly List<FigmaWaitingRoom.Player> _snapshot = new(), _rendered = new();
    private string _renderedCode;
    private int _renderedCapacity, _renderedMinimum;
    private bool _renderedHost, _renderedReady;

    private void Awake()
    {
        if (playerCountText != null) playerCountText.gameObject.SetActive(false);
        if (startGameButton != null) startGameButton.gameObject.SetActive(false);
        if (gameCodeText != null) gameCodeText.gameObject.SetActive(false);
        _waiting = new FigmaWaitingRoom(OnStartGameClicked);
    }

    private void OnDisable() => _waiting?.SetVisible(false);
    private void OnDestroy() => _waiting?.Dispose();

    private void Update()
    {
        var gm = NetworkGameManager.Instance;
        // The old manager can remain reachable for a frame during host migration.
        if (gm == null || !gm.IsReady || gm.Object == null || !gm.Object.IsValid || gm.Runner == null ||
            gm.CurrentPhase != NetworkGameManager.GamePhase.Lobby)
        {
            _waiting.SetVisible(false);
            return;
        }

        var runner = gm.Runner;
        var local = runner.GetPlayerObject(runner.LocalPlayer);
        if (local == null || !local.IsValid || !local.TryGetComponent(out PlayerState localState) ||
            !localState.HasSelectedCharacter)
        {
            _waiting.SetVisible(false);
            return;
        }

        _players.Clear();
        foreach (var player in runner.ActivePlayers) _players.Add(player);
        _players.Sort((a, b) => a.PlayerId.CompareTo(b.PlayerId));
        _snapshot.Clear();
        foreach (var player in _players)
        {
            var obj = runner.GetPlayerObject(player);
            int character = obj != null && obj.IsValid && obj.TryGetComponent(out PlayerState state)
                && state.HasSelectedCharacter ? state.SelectedCharacterId : -1;
            string name = player == runner.LocalPlayer ? (runner.IsServer ? "You · Host" : "You") : $"Player {player.PlayerId}";
            _snapshot.Add(new FigmaWaitingRoom.Player(name, character));
        }

        string code = runner.SessionInfo.Name;
        if (string.IsNullOrEmpty(code)) code = NetworkBootstrap.Instance?.GameCode;
        int capacity = runner.SessionInfo.MaxPlayers;
        bool ready = gm.AllPlayersHaveCharacterSelections();
        int minimum = gm.MinPlayersToStart;
        if (Changed(code, capacity, runner.IsServer, ready, minimum))
        {
            _waiting.Render(code, capacity, _snapshot, runner.IsServer, ready, minimum);
            _renderedCode = code;
            _renderedCapacity = capacity;
            _renderedHost = runner.IsServer;
            _renderedReady = ready;
            _renderedMinimum = minimum;
            _rendered.Clear();
            _rendered.AddRange(_snapshot);
        }
        _waiting.SetVisible(true);
    }

    private bool Changed(string code, int capacity, bool host, bool ready, int minimum)
    {
        if (_renderedCode != code || _renderedCapacity != capacity || _renderedHost != host || _renderedReady != ready ||
            _renderedMinimum != minimum || _rendered.Count != _snapshot.Count) return true;
        for (int i = 0; i < _snapshot.Count; i++)
            if (_rendered[i].Name != _snapshot[i].Name || _rendered[i].Character != _snapshot[i].Character) return true;
        return false;
    }

    public void OnStartGameClicked() => NetworkGameManager.Instance?.BeginMatch();
}
