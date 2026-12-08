internal enum PuzzleInteraction { Clue, Keypad, Sequence, Choice, Dials }

internal sealed class ExtraPersonalPuzzle
{
    internal readonly string Title;
    internal readonly int Metal, Wire, Chemical;
    internal readonly PuzzleStep[] Steps;

    internal ExtraPersonalPuzzle(string title, int metal, int wire, int chemical, params PuzzleStep[] steps)
    {
        Title = title;
        Metal = metal;
        Wire = wire;
        Chemical = chemical;
        Steps = steps;
    }

    internal static readonly ExtraPersonalPuzzle[] Catalog =
    {
        new("The Blackout Incident", 1, 1, 0,
            new("Science Lab: read the emergency chart", "Emergency chart", "Switch symbols: Circle, Triangle, Square", "Find the maintenance notice for the switch order.", "Read chart"),
            new("Washroom: inspect the maintenance notice", "Maintenance notice", "Triangle → Square → Circle", "Use this order at the Reception circuit panel.", "Save order"),
            new("Reception: restore the circuit", "Emergency switches", "", "Press the switches in the maintenance order.", "Restore circuit",
                PuzzleInteraction.Sequence, 231, "Circle", "Triangle", "Square")),

        new("The Torn Page", 0, 1, 1,
            new("Upper Library: inspect the torn page", "Torn book page", "Moon → Star → Sun", "Find the matching symbols on the Music Room board.", "Save page"),
            new("Music Room: decode the symbols", "Music board", "Moon = Mi   Star = Do   Sun = Sol", "Convert the page symbols to notes in order.", "Record notes"),
            new("Library Archive: open the drawer", "Archive drawer", "", "Enter the three translated notes in page order.", "Open drawer",
                PuzzleInteraction.Sequence, 213, "Do", "Mi", "Sol")),

        new("The Final Borrower", 1, 1, 0,
            new("Library: read the loan register", "Loan register", "Locker 308 · A Guide to Campus Birds", "Retrieve the overdue book from the listed locker.", "Save entry"),
            new("Student Lockers: retrieve the overdue book", "Borrower’s locker", "", "Enter the locker number from the loan register.", "Take book",
                PuzzleInteraction.Keypad, 308),
            new("Library: return the book", "Return kiosk", "", "Choose the category for A Guide to Campus Birds.", "Return book",
                PuzzleInteraction.Choice, 2, "Fiction", "Nature", "History")),

        new("The Midnight Atlas", 0, 1, 0,
            new("Library: inspect the marked campus map", "Campus atlas", "Fountain → Oak → Gate", "Read the engraved number at each marked landmark.", "Save map"),
            new("Courtyard: inspect the landmark engravings", "Courtyard engravings", "Oak = 2   Gate = 5   Fountain = 6", "Enter the numbers in the order drawn on the map.", "Record engravings"),
            new("Library: unlock the emergency map", "Map terminal", "", "Enter the landmark numbers in map order.", "Unlock map",
                PuzzleInteraction.Keypad, 625)),

        new("The Hidden Photograph", 1, 0, 1,
            new("Library: inspect the photograph", "Auditorium photograph", "Row C · Seat 12", "Inspect the space below that auditorium seat.", "Save seat number"),
            new("Auditorium: search Row C, Seat 12", "Folded note", "Key → Eye → Bell", "Use these three icons on the Upper Library cabinet.", "Take note"),
            new("Upper Library: unlock the cabinet", "Archive cabinet", "", "Enter the icons from the folded note in order.", "Unlock envelope",
                PuzzleInteraction.Sequence, 312, "Eye", "Bell", "Key")),

        new("The Final Announcement", 0, 2, 0,
            new("Music Room: inspect the rehearsal sheet", "Rehearsal sheet", "Sound icons: Bell, Chime, Drum", "Find the running order on the auditorium stage poster.", "Save rehearsal sheet"),
            new("Auditorium Stage: read the poster", "Stage poster", "Chime → Drum → Bell", "Replay the announcement from the Sound Booth.", "Save order"),
            new("Sound Booth: replay the announcement", "Sound controls", "", "Press the sound buttons in poster order.", "Replay announcement",
                PuzzleInteraction.Sequence, 231, "Bell", "Chime", "Drum")),

        new("The Silent Projector", 1, 0, 0,
            new("Auditorium: inspect the projector sticker", "Projector sticker", "Blue ↑   Red →   Green ↓", "Match the arrow colors to the lab chart.", "Save arrow order"),
            new("Science Lab: inspect the wall chart", "Lab wall chart", "Green = 4   Blue = 7   Red = 2", "Set the dials in the sticker’s left-to-right order.", "Record values"),
            new("Auditorium Booth: set the projector dials", "Projector controls", "", "Set one digit on each dial in sticker order.", "Project photo",
                PuzzleInteraction.Dials, 724))
    };
}

internal sealed class PuzzleStep
{
    internal readonly string Objective, Title, Clue, Hint, Action;
    internal readonly PuzzleInteraction Interaction;
    internal readonly int Answer;
    internal readonly string[] Options;

    internal PuzzleStep(string objective, string title, string clue, string hint, string action,
        PuzzleInteraction interaction = PuzzleInteraction.Clue, int answer = -1, params string[] options)
    {
        Objective = objective;
        Title = title;
        Clue = clue;
        Hint = hint;
        Action = action;
        Interaction = interaction;
        Answer = answer;
        Options = options;
    }
}
