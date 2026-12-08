using System;
using UnityEngine;

internal sealed class MissingStudentPuzzleUI
{
    private PuzzleStep ExtraStep => TaskManager.GetExtraPuzzleStep(_openedStep);
    private bool IsKeypad => ExtraStep == null ? TaskManager.GetPuzzleAnswer(_openedStep) >= 0
        : ExtraStep.Interaction == PuzzleInteraction.Keypad;
    private readonly int[] _dials = new int[3];
    public bool IsConfirmed { get; private set; }
    private const float RetryDelay = 1.5f;
    private const float PanelWidth = 680f;
    private const float PanelHeight = 510f;

    private static readonly Color Backdrop = new(0.02f, 0.03f, 0.05f, 0.88f);
    private static readonly Color Panel = new(0.065f, 0.085f, 0.12f);
    private static readonly Color Accent = new(0.53f, 0.81f, 0.76f);
    private static readonly Color Muted = new(0.70f, 0.76f, 0.82f);
    private static readonly Color Error = new(1f, 0.66f, 0.62f);

    private int _openedStep;
    private string _code = "";
    private string _feedback = "";
    private float _retryAt;
    private GameObject _inputBlocker;
    private GUIStyle _heading;
    private GUIStyle _title;
    private GUIStyle _body;
    private GUIStyle _display;
    private GUIStyle _button;
    private GUIStyle _feedbackStyle;

    public bool IsOpen { get; private set; }

    public void Open(int step)
    {
        if (step < 0 || step >= TaskManager.PersonalPuzzleCount * TaskManager.PersonalPuzzleStationStride) return;

        _openedStep = step;
        IsConfirmed = false;
        Array.Clear(_dials, 0, _dials.Length);
        _code = "";
        _feedback = "";
        _retryAt = 0f;
        IsOpen = true;
        if (_inputBlocker == null) CreateInputBlocker();
    }

    public void Close()
    {
        IsOpen = false;
        if (_inputBlocker == null) return;

        _inputBlocker.SetActive(false);
        UnityEngine.Object.Destroy(_inputBlocker);
        _inputBlocker = null;
    }

    // The game HUD uses uGUI, which processes pointer input independently of OnGUI.
    private void CreateInputBlocker()
    {
        _inputBlocker = new GameObject("Missing Student Input Blocker", typeof(RectTransform),
            typeof(Canvas), typeof(UnityEngine.UI.GraphicRaycaster));
        Canvas canvas = _inputBlocker.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;

        var blocker = new GameObject("Block HUD Input", typeof(RectTransform),
            typeof(UnityEngine.UI.Image));
        var rect = (RectTransform)blocker.transform;
        rect.SetParent(_inputBlocker.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        blocker.GetComponent<UnityEngine.UI.Image>().color = Color.clear;
    }

    public void ConfirmCompletion(int puzzle)
    {
        if (IsConfirmed) return;
        IsConfirmed = true;
        if (puzzle != 8) return;
        AudioClip clip = Resources.Load<AudioClip>("FinalAnnouncement");
        if (clip != null)
            AudioSource.PlayClipAtPoint(clip, Camera.main != null ? Camera.main.transform.position : Vector3.zero);
    }

    public void Draw(int step, Action<int> submit)
    {
        if (!IsOpen) return;
        if (step != _openedStep)
        {
            Close();
            return;
        }

        HandleKeys(submit);
        if (!IsOpen) return;

        InitializeStyles();
        var oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        bool oldEnabled = GUI.enabled;
        try
        {
            Fill(new Rect(0, 0, Screen.width, Screen.height), Backdrop);
            float scale = Mathf.Min(1.25f, Mathf.Min(Screen.width / 740f, Screen.height / 560f));
            Vector2 origin = new((Screen.width - PanelWidth * scale) * 0.5f,
                (Screen.height - PanelHeight * scale) * 0.5f);
            GUI.matrix = Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1f));
            Fill(new Rect(0, 0, PanelWidth, PanelHeight), Panel);
            Fill(new Rect(0, 0, PanelWidth, 3), Accent);
            int puzzle = step / TaskManager.PersonalPuzzleStationStride;
            int localStep = step % TaskManager.PersonalPuzzleStationStride;
            string title = TaskManager.GetPuzzleTitle(puzzle).ToUpperInvariant();
            GUI.Label(new Rect(38, 28, 480, 26), $"{title}  /  STEP {localStep + 1} OF {TaskManager.GetPuzzleStepCount(puzzle)}", _heading);
            if (GUI.Button(new Rect(535, 25, 106, 34), "Close [Esc]", _button))
                Close();

            if (IsConfirmed)
            {
                DrawCompletion(puzzle);
                return;
            }

            switch (step)
            {
                case 0:
                    DrawClue("Library yearbook", "Class 2, Seat 17", "Find the student's desk in Class 2.",
                        "Continue", submit);
                    break;
                case 1:
                    DrawClue("Note under Seat 17", $"Locker {TaskManager.GetPuzzleAnswer(2)}", "Use the number on the locker keypad.",
                        "Take note", submit);
                    break;
                case 2:
                    DrawKeypad("Student locker keypad", "Enter the three digits from the desk note.", "Open locker", submit);
                    break;
                case 3:
                    DrawClue("Reception circuit panel", "Fuse collected", "Install the fuse to restore the circuit.",
                        "Insert fuse", submit);
                    break;
                case 4:
                    DrawClue("Principal’s torn memo", "BLUE   →   RED   →   GREEN",
                        "Find the numbered archive folders in Administration.", "Save memo", submit);
                    break;
                case 5:
                    DrawClue("Numbered archive folders", "Green 8    •    Blue 4    •    Red 1",
                        "Use the memo's color order to arrange the folder numbers.", "Record folders", submit);
                    break;
                case 6:
                    DrawKeypad("Library archive keypad", "Enter the folder numbers in the memo's color order.",
                        "Unlock cabinet", submit);
                    break;
                case 7:
                    DrawClue("Archive cabinet", "Sealed incident report",
                        "Collect the report from the unlocked cabinet.", "Take report", submit);
                    break;
                case 8:
                    DrawClue("Old examination sheet", "Missing entries: Q2, Q5, Q8",
                        "Find the teacher’s answer key in the library. Read the missing entries in question order.",
                        "Save exam sheet", submit);
                    break;
                case 9:
                    DrawClue("Teacher’s answer key", "Q5 = 3    Q4 = 9    Q8 = 6    Q2 = 7",
                        "Use only the questions missing from the exam sheet.", "Save answer key", submit);
                    break;
                case 10:
                    DrawKeypad("Exam-record terminal", "Enter the three missing digits in question order.",
                        "Restore exam record", submit);
                    break;
                default:
                    DrawExtraStep(submit);
                    break;
            }
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
            GUI.enabled = oldEnabled;
        }
    }

    private void DrawCompletion(int puzzle)
    {
        GUI.Label(new Rect(38, 91, 604, 44), "Task complete", _title);
        if (puzzle == 9)
        {
            Texture photo = Resources.Load<Texture2D>("PuzzleSchoolPhoto");
            if (photo != null) GUI.DrawTexture(new Rect(38, 149, 604, 248), photo, ScaleMode.ScaleToFit);
        }
        else
        {
            string message = puzzle == 8 ? "The final announcement is playing." : "Your task progress is saved.";
            GUI.Label(new Rect(38, 154, 604, 60), message, _body);
        }

        if (GUI.Button(new Rect(38, 420, 240, 45), "Continue [Enter]", _button)) Close();
    }

    private void DrawExtraStep(Action<int> submit)
    {
        PuzzleStep step = ExtraStep;
        if (step == null) return;
        switch (step.Interaction)
        {
            case PuzzleInteraction.Clue:
                DrawClue(step.Title, step.Clue, step.Hint, step.Action, submit);
                return;
            case PuzzleInteraction.Keypad:
                DrawKeypad(step.Title, step.Hint, step.Action, submit);
                return;
        }

        GUI.Label(new Rect(38, 86, 604, 44), step.Title, _title);
        GUI.Label(new Rect(38, 135, 604, 55), step.Hint, _body);
        if (step.Interaction == PuzzleInteraction.Dials)
        {
            for (int i = 0; i < _dials.Length; i++)
            {
                int x = 38 + i * 202;
                if (GUI.Button(new Rect(x, 205, 180, 35), "+", _button)) _dials[i] = (_dials[i] + 1) % 10;
                GUI.Label(new Rect(x, 241, 180, 62), _dials[i].ToString(), _display);
                if (GUI.Button(new Rect(x, 303, 180, 35), "−", _button)) _dials[i] = (_dials[i] + 9) % 10;
            }
        }
        else
        {
            for (int i = 0; i < step.Options.Length; i++)
            {
                if (!GUI.Button(new Rect(38 + i * 202, 205, 180, 44), step.Options[i], _button)) continue;
                if (step.Interaction == PuzzleInteraction.Choice) _code = (i + 1).ToString();
                else AddDigit(i + 1);
                _feedback = "";
            }

            string chosen = "";
            foreach (char digit in _code)
                chosen += (chosen.Length == 0 ? "" : "  →  ") + step.Options[digit - '1'];
            GUI.Label(new Rect(38, 259, 604, 54), chosen, _body);
            if (GUI.Button(new Rect(38, 320, 120, 36), "Reset", _button)) _code = "";
        }

        DrawSubmitButton(new Rect(38, 400, 275, 44), $"{step.Action} [Enter]", submit);
        DrawFeedback(451);
    }

    private void DrawClue(string location, string clue, string objective, string action, Action<int> submit)
    {
        GUI.Label(new Rect(38, 91, 604, 44), location, _title);
        Fill(new Rect(38, 158, 604, 108), Backdrop);
        GUI.Label(new Rect(54, 166, 572, 88), clue, _display);
        GUI.Label(new Rect(38, 284, 604, 61), objective, _body);
        DrawSubmitButton(new Rect(38, 408, 240, 52), $"{action} [Enter]", submit);
        DrawFeedback(357);
    }

    private void DrawKeypad(string title, string hint, string action, Action<int> submit)
    {
        GUI.Label(new Rect(38, 81, 604, 44), title, _title);
        GUI.Label(new Rect(38, 128, 604, 35), hint, _body);
        Fill(new Rect(38, 171, 604, 57), Backdrop);
        GUI.Label(new Rect(38, 171, 604, 57), _code.PadRight(3, '•'), _display);

        for (int i = 1; i <= 9; i++)
        {
            var rect = new Rect(38 + (i - 1) % 3 * 116, 244 + (i - 1) / 3 * 49, 106, 41);
            if (GUI.Button(rect, i.ToString(), _button)) AddDigit(i);
        }

        if (GUI.Button(new Rect(38, 391, 106, 41), "Clear", _button)) _code = "";
        if (GUI.Button(new Rect(154, 391, 106, 41), "0", _button)) AddDigit(0);
        if (GUI.Button(new Rect(270, 391, 106, 41), "Delete", _button)) DeleteDigit();
        DrawSubmitButton(new Rect(402, 391, 240, 41), $"{action} [Enter]", submit);
        DrawFeedback(446);
    }

    private void DrawSubmitButton(Rect rect, string text, Action<int> submit)
    {
        bool previous = GUI.enabled;
        GUI.enabled = previous && Time.unscaledTime >= _retryAt;
        if (GUI.Button(rect, text, _button)) Submit(submit);
        GUI.enabled = previous;
    }

    private void DrawFeedback(float y)
    {
        bool pending = Time.unscaledTime < _retryAt;
        _feedbackStyle.normal.textColor = !pending && _feedback.Length > 0 ? Error : Muted;
        string text = pending ? "Checking…" : _feedback;
        GUI.Label(new Rect(38, y, 604, 32), text, _feedbackStyle);
    }

    private void HandleKeys(Action<int> submit)
    {
        var input = Event.current;
        if (input.type != EventType.KeyDown) return;
        if (input.keyCode == KeyCode.Escape) Close();
        else if (input.keyCode == KeyCode.Return || input.keyCode == KeyCode.KeypadEnter) Submit(submit);
        else if (IsKeypad && input.keyCode == KeyCode.Backspace) DeleteDigit();
        else if (IsKeypad && input.character >= '0' && input.character <= '9')
            AddDigit(input.character - '0');
        else return;
        input.Use();
    }

    private void AddDigit(int digit)
    {
        if (_code.Length >= 3) return;
        _feedback = "";
        _code += digit.ToString();
    }

    private void DeleteDigit()
    {
        if (_code.Length == 0) return;
        _feedback = "";
        _code = _code.Substring(0, _code.Length - 1);
    }

    private void Submit(Action<int> submit)
    {
        if (!IsOpen) return;
        if (IsConfirmed) { Close(); return; }
        if (Time.unscaledTime < _retryAt) return;
        int answer = 0;
        if (IsKeypad)
        {
            if (_code.Length != 3 || !int.TryParse(_code, out answer))
            {
                _feedback = "Enter all three digits.";
                return;
            }

            if (answer != TaskManager.GetPuzzleAnswer(_openedStep))
            {
                _feedback = "Incorrect code. Check your clues and try again.";
                _code = "";
                return;
            }
        }

        else if (ExtraStep != null && ExtraStep.Interaction != PuzzleInteraction.Clue)
        {
            if (ExtraStep.Interaction == PuzzleInteraction.Dials)
                answer = _dials[0] * 100 + _dials[1] * 10 + _dials[2];
            else if (!int.TryParse(_code, out answer)
                || (ExtraStep.Interaction == PuzzleInteraction.Sequence && _code.Length != 3))
            {
                _feedback = "Complete the selection first.";
                return;
            }
            if (answer != ExtraStep.Answer)
            {
                _feedback = "That combination does not match the clues.";
                _code = "";
                return;
            }
        }

        submit(answer);
        _retryAt = Time.unscaledTime + RetryDelay;
        _feedback = "Step not confirmed. Try again.";
    }

    private void InitializeStyles()
    {
        if (_title != null) return;
        _heading = MakeLabel(17, FontStyle.Bold, Accent, TextAnchor.MiddleLeft);
        _title = MakeLabel(32, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
        _body = MakeLabel(22, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
        _body.wordWrap = true;
        _display = MakeLabel(32, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
        _display.wordWrap = true;
        _feedbackStyle = MakeLabel(18, FontStyle.Normal, Muted, TextAnchor.MiddleLeft);
        _button = new GUIStyle(GUI.skin.button) { fontSize = 18, fontStyle = FontStyle.Bold };
    }

    private static GUIStyle MakeLabel(int size, FontStyle fontStyle, Color color, TextAnchor align)
    {
        var label = new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = fontStyle,
            alignment = align
        };
        label.normal.textColor = color;
        return label;
    }

    private static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
