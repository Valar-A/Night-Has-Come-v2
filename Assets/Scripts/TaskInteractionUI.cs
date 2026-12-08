using Fusion;
using TMPro;
using UnityEngine;

// Scene-authored UI only. The host owns task time, rewards and crafting decisions.
public class TaskInteractionUI : MonoBehaviour
{
    [SerializeField] private GameObject promptRoot;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private UnityEngine.UI.Image progressFill;
    [SerializeField] private TMP_Text inventoryText;
    [SerializeField] private TMP_Text taskListText;
    private float _nextRequest;
    private readonly MissingStudentPuzzleUI _missingStudent = new();
    private int _openStep = -1;
    private int _openPuzzle;
    private TaskManager _openTaskManager;

    private static bool _assignedTasksOpen;
    private static bool _puzzleOpen;
    private string _assignedTasks = "";
    private Vector2 _taskListScroll;
    private GUIStyle _taskPanelTitle;
    private GUIStyle _taskPanelBody;
    private GUIStyle _taskPanelHint;

    public static bool IsPuzzleOpen => _puzzleOpen || _assignedTasksOpen;

    private void ClosePuzzle()
    {
        if (_openStep < 0) return;
        _missingStudent.Close();
        _openStep = -1;
        _openTaskManager = null;
        _puzzleOpen = false;
    }

    private void OnDisable()
    {
        _assignedTasksOpen = false;
        ClosePuzzle();
    }

    private void OnGUI()
    {
        if (_assignedTasksOpen) DrawAssignedTasks();
        if (_missingStudent.IsOpen)
        {
            _missingStudent.Draw(_openPuzzle * TaskManager.PersonalPuzzleStationStride + _openStep, SubmitPuzzleStep);
            if (!_missingStudent.IsOpen) ClosePuzzle();
        }
    }

    private void DrawAssignedTasks()
    {
        if (_taskPanelTitle == null)
        {
            _taskPanelTitle = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
            _taskPanelBody = new GUIStyle(GUI.skin.label) { fontSize = 21, wordWrap = true };
            _taskPanelHint = new GUIStyle(GUI.skin.label) { fontSize = 16 };
            _taskPanelTitle.normal.textColor = Color.white;
            _taskPanelBody.normal.textColor = new Color32(221, 230, 241, 255);
            _taskPanelHint.normal.textColor = new Color32(144, 209, 198, 255);
        }

        const float width = 650f;
        const float height = 435f;
        float scale = Mathf.Min(Screen.width / 720f, Screen.height / 480f, 1.4f);
        var origin = new Vector3((Screen.width - width * scale) / 2f, (Screen.height - height * scale) / 2f);
        Matrix4x4 previousMatrix = GUI.matrix;
        Color previousColor = GUI.color;

        GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.75f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, Vector3.one * scale);
        GUI.color = new Color32(19, 27, 39, 255);
        GUI.DrawTexture(new Rect(0, 0, width, height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(28, 20, width - 56, 45), "Assigned Tasks", _taskPanelTitle);
        var taskText = new GUIContent(_assignedTasks);
        float bodyWidth = width - 82;
        float bodyHeight = _taskPanelBody.CalcHeight(taskText, bodyWidth);
        _taskListScroll = GUI.BeginScrollView(new Rect(28, 81, width - 56, 305), _taskListScroll,
            new Rect(0, 0, bodyWidth, Mathf.Max(304, bodyHeight)));
        GUI.Label(new Rect(0, 0, bodyWidth, bodyHeight), taskText, _taskPanelBody);
        GUI.EndScrollView();
        GUI.Label(new Rect(28, 393, width - 56, 25), "Tab or Esc to close", _taskPanelHint);

        GUI.matrix = previousMatrix;
        GUI.color = previousColor;
    }

    private void SubmitPuzzleStep(int answer)
    {
        if (_openTaskManager != null && _openTaskManager.Object != null && _openTaskManager.Object.IsValid)
            _openTaskManager.RPC_AdvancePersonalPuzzle((byte)_openPuzzle, (byte)_openStep, answer);
    }

    private void Update()
    {
        var tasks = TaskManager.Instance;
        var gm = NetworkGameManager.Instance;
        bool ready = tasks != null && tasks.Object != null && tasks.Object.IsValid
            && gm != null && gm.IsReady && gm.Object != null && gm.Object.IsValid && gm.Runner != null;
        if (!ready) { _assignedTasksOpen = false; ClosePuzzle(); Show(null); if (inventoryText != null) inventoryText.text = ""; if (taskListText != null) taskListText.text = ""; return; }
        var player = gm.Runner.LocalPlayer;
        bool hasList = tasks.TryGetLocalAssignment(out var list);
        var text = new System.Text.StringBuilder();
        for (int puzzle = 0; puzzle < TaskManager.PersonalPuzzleCount; puzzle++)
        {
            if (!tasks.TryGetPersonalPuzzleProgress(player, puzzle, out int step)) continue;
            text.AppendLine($"{TaskManager.GetPuzzleTitle(puzzle)} · {step}/{TaskManager.GetPuzzleStepCount(puzzle)}");
            string objective = TaskManager.GetPuzzleObjective(puzzle, step);
            if (tasks.UsesCampusTestStation(puzzle, step))
                objective += $" · Entrance test station {TaskManager.GetCampusTestStationNumber(puzzle, step)}";
            text.AppendLine(objective);
        }

        if (hasList)
        {
            for (int i = 0; i < TaskManager.TasksPerPlayer; i++)
                if (list.GetSlot(i) != TaskManager.NoTask)
                    text.AppendLine((list.IsSlotCompleted(i) ? "[DONE] " : "- ") + TaskNodeRegistry.GetDisplayName(list.GetSlot(i)));
        }
        _assignedTasks = text.Length > 0 ? text.ToString() : "No tasks assigned yet.";
        if (inventoryText != null)
        {
            bool hasInventory = tasks.TryGetInventory(player, out var inv);
            inventoryText.text = hasInventory
                ? $"METAL {inv.Metal}   WIRE {inv.Wire}   CHEMICAL {inv.Chemical}\n"
                    + (inv.Shield ? "SHIELD READY - blocks one mafia attack" : inv.Crafted ? "SHIELD USED" : tasks.ShieldClaimed ? "Shield already claimed" : $"SHIELD: {tasks.Recipe}")
                    + $"\nWALLET: {LocalCoinWallet.Balance} coins"
                : "";
        }
        if (!NetworkGameManager.IsFreeRoamPhase(gm.CurrentPhase))
        {
            _assignedTasksOpen = false;
            if (taskListText != null) taskListText.text = "";
            ClosePuzzle();
            Show(null);
            return;
        }
        var obj = gm.Runner.GetPlayerObject(player);
        if (obj == null || !obj.TryGetComponent(out PlayerState state) || !state.IsAlive)
        {
            _assignedTasksOpen = false;
            if (taskListText != null) taskListText.text = "";
            ClosePuzzle();
            Show(null);
            return;
        }

        if (taskListText != null) taskListText.text = _assignedTasksOpen ? "" : "[Tab] Assigned Tasks";
        if (!_missingStudent.IsOpen && Input.GetKeyDown(KeyCode.Tab))
            _assignedTasksOpen = !_assignedTasksOpen;
        if (_assignedTasksOpen && Input.GetKeyDown(KeyCode.Escape))
            _assignedTasksOpen = false;
        if (_assignedTasksOpen)
        {
            Show(null);
            return;
        }

        if (_missingStudent.IsOpen)
        {
            if (_openTaskManager != tasks || Input.GetKeyDown(KeyCode.Escape)
                || !tasks.TryGetPersonalPuzzleProgress(player, _openPuzzle, out int activeStep)
                || !tasks.IsNearPersonalPuzzleStation(obj.transform, _openPuzzle, _openStep))
                ClosePuzzle();
            else if (_openPuzzle >= 3 && activeStep == TaskManager.GetPuzzleStepCount(_openPuzzle))
                _missingStudent.ConfirmCompletion(_openPuzzle);
            else if (_openStep != activeStep)
                ClosePuzzle();
            Show(null);
            return;
        }
        if (tasks.TryGetWork(player, out var work))
        {
            float remaining = work.Timer.RemainingTime(gm.Runner) ?? 0f;
            Show($"{TaskNodeRegistry.GetDisplayName(work.Node)} - {remaining:0.0}s\nStay near the station", 1f - remaining / TaskManager.WorkSeconds);
            return;
        }
        for (int puzzle = 0; puzzle < TaskManager.PersonalPuzzleCount; puzzle++)
        {
            if (!tasks.TryGetPersonalPuzzleProgress(player, puzzle, out int puzzleStep)
                || !tasks.IsNearPersonalPuzzleStation(obj.transform, puzzle, puzzleStep))
                continue;

            Show($"Press [F] - {TaskManager.GetPuzzleObjective(puzzle, puzzleStep)}",
                (float)puzzleStep / TaskManager.GetPuzzleStepCount(puzzle));
            if (Input.GetKeyDown(KeyCode.F))
            {
                _openTaskManager = tasks;
                _openPuzzle = puzzle;
                _openStep = puzzleStep;
                _missingStudent.Open(puzzle * TaskManager.PersonalPuzzleStationStride + puzzleStep);
                _puzzleOpen = true;
                Show(null);
            }
            return;
        }

        if (CraftingStation.IsNear(obj.transform))
        {
            tasks.TryGetInventory(player, out var inv);
            bool affordable = tasks.CanAfford(inv);
            Show(tasks.ShieldClaimed ? "Shield already crafted this match" : affordable
                ? "Press [F] - Craft shield" : $"Shield requires {tasks.Recipe}");
            if (!tasks.ShieldClaimed && affordable && Input.GetKeyDown(KeyCode.F) && Time.unscaledTime >= _nextRequest)
            { tasks.RPC_CraftShield(); _nextRequest = Time.unscaledTime + .5f; }
            return;
        }
        if (!tasks.TryGetLocalAssignment(out var assignment)) { Show(null); return; }
        byte best = TaskManager.NoTask;
        float distance = float.MaxValue;
        TaskNodeMarker node = null;
        for (int i = 0; i < TaskManager.TasksPerPlayer; i++)
        {
            byte index = assignment.GetSlot(i);
            if (index == TaskManager.NoTask || assignment.IsSlotCompleted(i)
                || !TaskNodeRegistry.TryGetNode(index, out var candidate)) continue;
            float d = Vector3.Distance(obj.transform.position, candidate.transform.position);
            if (d > candidate.InteractRadius || d >= distance) continue;
            best = index; node = candidate; distance = d;
        }
        if (node == null) { Show(null); return; }
        Show($"Press [F] - {node.DisplayName}\n5 seconds - stay near the station");
        if (Input.GetKeyDown(KeyCode.F) && Time.unscaledTime >= _nextRequest)
        { tasks.RPC_StartTask(best); _nextRequest = Time.unscaledTime + .5f; }
    }

    private void Show(string text, float progress = 0f)
    {
        if (promptRoot != null) promptRoot.SetActive(text != null);
        if (promptText != null) promptText.text = text ?? "";
        if (progressFill != null) progressFill.fillAmount = Mathf.Clamp01(progress);
    }
}
