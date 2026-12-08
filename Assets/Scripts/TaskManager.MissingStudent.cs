using System.Collections.Generic;
using Fusion;
using UnityEngine;

internal struct PersonalPuzzleState : INetworkStruct
{
    public PlayerRef Assignee;
    public byte Progress;
}

public partial class TaskManager
{
    internal const int PersonalPuzzleCount = 10;
    internal const int PersonalPuzzleStationStride = 4;

    private static readonly string[] PuzzleTitles = { "The Missing Student", "The Principal’s Secret", "The Forgotten Examination" };

    // These names are for playing in the current blockout. Authored station IDs take precedence.
    private static readonly string[] BlockoutAnchors =
    {
        "TaskNode_Re-catalogue Library Archive",
        "Room_Classroom 2",
        "TaskNode_Repair Locker Row",
        "TaskNode_Restore Reception Terminal",
        "Room_Headmasters Office",
        "Room_Staff Room",
        "Room_School Library",
        "Room_Second Floor Archive",
        "Room_Classroom 3",
        "Room_School Library",
        "Room_AV Room"
    };

    private static readonly string[] PuzzleObjectives =
    {
        "Library: inspect the old yearbook",
        "Classroom 2: inspect Seat 17",
        "Student Lockers: open Locker 217",
        "Reception: insert the fuse",
        "Principal’s Office: read the torn memo",
        "Administration: inspect the numbered folders",
        "Library: enter the archive code",
        "Archive Cabinet: retrieve the sealed report",
        "Classroom 3: inspect the old exam sheet",
        "Library: inspect the teacher’s answer key",
        "Computer Lab: restore the exam record"
    };

    private readonly Transform[] _blockoutStations = new Transform[PersonalPuzzleCount * PersonalPuzzleStationStride];
    private readonly Transform[] _testStations = new Transform[BlockoutAnchors.Length];

    private static readonly Vector2[] CampusTestOffsets =
    {
        new Vector2(-8, -13), new Vector2(-4, -13), new Vector2(0, -13), new Vector2(8, -13),
        new Vector2(12, -13), new Vector2(16, -13), new Vector2(-8, -21), new Vector2(-4, -21),
        new Vector2(0, -21), new Vector2(8, -21), new Vector2(12, -21)
    };

    [Networked, Capacity(PersonalPuzzleCount)]
    private NetworkDictionary<int, PersonalPuzzleState> PersonalPuzzles => default;

    private void AssignPersonalPuzzles()
    {
        PersonalPuzzles.Clear();

        var candidates = new List<PlayerRef>();
        foreach (PlayerRef player in Runner.ActivePlayers)
        {
            if (CanEarnResources(player)) candidates.Add(player);
        }

        if (candidates.Count == 0) return;
        int index = Random.Range(0, candidates.Count);
        for (int puzzle = 0; puzzle < PersonalPuzzleCount; puzzle++)
        {
            PlayerRef assignee = candidates[(index + puzzle) % candidates.Count];
            PersonalPuzzles.Set(puzzle, new PersonalPuzzleState { Assignee = assignee });
        }
    }

    internal bool TryGetPersonalPuzzleProgress(PlayerRef player, int puzzle, out int step)
    {
        step = 0;
        if (player == PlayerRef.None || !PersonalPuzzles.TryGet(puzzle, out var progress) || progress.Assignee != player)
            return false;

        step = progress.Progress;
        return true;
    }


    internal static string GetPuzzleTitle(int puzzle) => puzzle < 3 ? PuzzleTitles[puzzle] : ExtraPersonalPuzzle.Catalog[puzzle - 3].Title;

    internal static int GetPuzzleStepCount(int puzzle) => puzzle < 3
        ? (puzzle < 2 ? 4 : 3) : ExtraPersonalPuzzle.Catalog[puzzle - 3].Steps.Length;

    internal static string GetPuzzleObjective(int puzzle, int step)
    {
        return step == GetPuzzleStepCount(puzzle) ? "Complete"
            : GetExtraPuzzleStep(puzzle * PersonalPuzzleStationStride + step)?.Objective ?? PuzzleObjectives[puzzle * PersonalPuzzleStationStride + step];
    }

    internal static PuzzleStep GetExtraPuzzleStep(int station)
    {
        int puzzle = station / PersonalPuzzleStationStride;
        int step = station % PersonalPuzzleStationStride;
        return puzzle >= 3 && puzzle < PersonalPuzzleCount && step < GetPuzzleStepCount(puzzle)
            ? ExtraPersonalPuzzle.Catalog[puzzle - 3].Steps[step] : null;
    }

    internal static int GetCampusTestStationNumber(int puzzle, int step) =>
        (puzzle * PersonalPuzzleStationStride + step) % CampusTestOffsets.Length + 1;

    internal bool UsesCampusTestStation(int puzzle, int step)
    {
        return step < GetPuzzleStepCount(puzzle)
            && _blockoutStations[puzzle * PersonalPuzzleStationStride + step] != null
            && _blockoutStations[puzzle * PersonalPuzzleStationStride + step]
                == _testStations[GetCampusTestStationNumber(puzzle, step) - 1];
    }

    internal static int GetPuzzleAnswer(int station) => station switch
    {
        2 => 217,
        6 => 418,
        10 => 736,
        _ => GetExtraPuzzleStep(station)?.Answer ?? -1
    };

    internal bool IsNearPersonalPuzzleStation(Transform player, int puzzle, int step)
    {
        if (step < 0 || step >= GetPuzzleStepCount(puzzle)) return false;

        int index = puzzle * PersonalPuzzleStationStride + step;
        if (PersonalPuzzleStation.TryGet((PersonalPuzzleStation.StationId)index, player.gameObject.scene, out var station))
            return station != null && station.IsNear(player);

        var anchor = _blockoutStations[index];
        if (anchor == null || !anchor.gameObject.activeInHierarchy)
        {
            anchor = index < BlockoutAnchors.Length ? GameObject.Find(BlockoutAnchors[index])?.transform : null;
            if (anchor == null)
            {
                EnsureCampusTestStations(player.gameObject.scene);
                anchor = _testStations[GetCampusTestStationNumber(puzzle, step) - 1];
            }

            if (anchor == null) return false;
            _blockoutStations[index] = anchor;
        }

        return anchor.gameObject.scene == player.gameObject.scene
            && Vector3.Distance(player.position, anchor.position) <= 2.4f;
    }

    private void EnsureCampusTestStations(UnityEngine.SceneManagement.Scene scene)
    {
        var spawnGroup = GameObject.Find("GameplaySpawnPoints");
        var campus = GameObject.Find("Korean_High_School_Reference_Interior 1");
        if (spawnGroup == null || campus == null || spawnGroup.scene != scene || campus.scene != scene)
            return;

        var origin = spawnGroup.transform.Find("Spawn_0");
        if (origin == null) return;

        for (int i = 0; i < _testStations.Length; i++)
        {
            if (_testStations[i] != null) continue;

            Vector2 offset = CampusTestOffsets[i];
            var position = origin.position + new Vector3(offset.x, 0f, offset.y);
            var marker = new GameObject($"Puzzle test station {i + 1}");
            marker.transform.SetParent(spawnGroup.transform, false);
            marker.transform.position = position;
            _testStations[i] = marker.transform;

            var sign = new GameObject("Station sign");
            sign.transform.SetParent(marker.transform, false);
            sign.transform.localPosition = Vector3.up * 1.35f;
            sign.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var label = sign.AddComponent<TextMesh>();
            label.text = $"Entrance test station {i + 1}";
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 48;
            label.characterSize = 0.07f;
            label.color = new Color32(227, 245, 238, 255);
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority, HostMode = RpcHostMode.SourceIsHostPlayer)]
    public void RPC_AdvancePersonalPuzzle(byte puzzle, byte expectedStep, int answer, RpcInfo info = default)
    {
        var game = NetworkGameManager.Instance;
        if (game == null || !game.IsReady || ResourcesSettled
            || !NetworkGameManager.IsFreeRoamPhase(game.CurrentPhase)
            || !TryGetPersonalPuzzleProgress(info.Source, puzzle, out int currentStep)
            || currentStep != expectedStep || currentStep >= GetPuzzleStepCount(puzzle))
            return;

        var player = Runner.GetPlayerObject(info.Source);
        int requiredAnswer = GetPuzzleAnswer(puzzle * PersonalPuzzleStationStride + currentStep);
        if (player == null || !player.TryGetComponent(out PlayerState state) || !state.IsAlive
            || !IsNearPersonalPuzzleStation(player.transform, puzzle, currentStep)
            || (requiredAnswer >= 0 && answer != requiredAnswer))
            return;

        byte nextStep = (byte)(currentStep + 1);
        PersonalPuzzles.Set(puzzle, new PersonalPuzzleState { Assignee = info.Source, Progress = nextStep });
        if (nextStep != GetPuzzleStepCount(puzzle)) return;

        Inventories.TryGet(info.Source, out var inventory);
        if (puzzle >= 3)
        {
            var reward = ExtraPersonalPuzzle.Catalog[puzzle - 3];
            inventory.Metal += reward.Metal;
            inventory.Wire += reward.Wire;
            inventory.Chemical += reward.Chemical;
        }
        else
        {
            if (puzzle == 2) inventory.Wire++;
            else inventory.Metal += puzzle == 0 ? 2 : 1;
            if (puzzle == 0) inventory.Chemical++;
        }
        Inventories.Set(info.Source, inventory);
        TasksCompletedThisMatch++;
    }
}
