

// Copyright (C) 2026 Graham Kelly

// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.

// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.

// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://gnu.org>.

using Logging;

namespace LMS.UI;

//Main UI class. This defines the generic functionality defined for any UI. Sub-types will define any 'specific'
// handling that needs to occur and/or any special key or character input applicable to the specific UI.
public abstract class UI {
    protected static readonly int OPTION_OFFSET_FROM_LASTLINE = 2;
    protected static readonly int ERROR_LINE_OFFSET_FROM_LASTLINE = OPTION_OFFSET_FROM_LASTLINE + 2;

    protected static readonly string ITEM_PREFIX = "  | ";

    private static readonly string SPACER = new string(' ', Console.WindowWidth - ITEM_PREFIX.Length);

    protected int _maxScreenWidth = Console.WindowWidth;

    private string lastError = "";

    // I attempted to make the displayable window dynamic (detect if less than a specific amount of items and adjust 
    // the display window to suit), but was too complex for the time I have. Left the vars here though so I can revisit 
    // if I have the time and inclination.
    // TODO - (low priority) Implement dynamic display window adjustment based on the number of items to display.
    protected readonly int _firstDisplayLineNum = 2;
    protected readonly int _lastDisplayLineNum = 20;
    protected int DisplayWindowLength  { get => _lastDisplayLineNum - _firstDisplayLineNum + 1; }

    protected int CurrentBottomIdx { get => Math.Min(_currentTopIdx + DisplayWindowLength - 1, GetItemsToDisplay().Count); }
    protected string _uiTitle;
    protected string _uiItemType;

    private int _currentTopIdx = 0;
    private int _currentLineNum = 0;
    protected int CurrentLineNum { get => _currentLineNum; }

    protected bool _scrollable = false;

    private string _uiSpecificOptionsDescription = "";

    // Defines the key presses that are acceptable for the current UI context. 
    // By default, every UI allows up/down, Esc and Enter
    protected readonly List<ConsoleKey> AcceptableKeys = new List<ConsoleKey> { ConsoleKey.Escape, ConsoleKey.Enter,
            ConsoleKey.UpArrow, ConsoleKey.DownArrow };
    // Defines the character input that is acceptable for the current UI context.
    // There is no _generic_ character input as each UI context would require different options
    protected readonly List<char> _acceptableChars = new List<char>();

    protected UI(string uiItemType, string uiTitle, List<char>? acceptableChars = null,
            string uiSpecificOptionsDescription = "") {
        _uiItemType = uiItemType;
        _uiTitle = uiTitle;
        _acceptableChars = acceptableChars ?? new List<char>();
        _uiSpecificOptionsDescription = uiSpecificOptionsDescription;
    }

    //Displays the UI. Returns whether escaped or not
    public bool Display() {
        _currentLineNum = _firstDisplayLineNum;
        _currentTopIdx = 0;

        Console.CursorVisible = false;

        DisplayUIScreen();
        MarkCurrentSelectedLine();   //First item is currently selectable

        ConsoleKeyInfo key = GetUserOption();
        //Main event loop of the UI
        while (true) {
            HandleMenuSelection(key);
            if (ExitUI(key)) break;

            key = GetUserOption();
        }
        return key.Key == ConsoleKey.Escape;
    }

    private void DisplayUIScreen() {
        Console.Clear();

        DisplayUITitle();
        DisplaySelectableItems();
        DisplayAvailableOptions();

        WriteError();   //Leave any error that had been displayed previously on the screen
    }

    protected int GetMenuLineNum() => _lastDisplayLineNum + OPTION_OFFSET_FROM_LASTLINE;
    protected int GetErrorLineNum() => _lastDisplayLineNum + ERROR_LINE_OFFSET_FROM_LASTLINE;

    // Displays the title of the screen for the User to see what they are looking at
    private void DisplayUITitle() {
        Console.WriteLine($"{_uiTitle}\n");
    }

    //Displays the items (fields or list of items that can be selected by the user)
    private int DisplaySelectableItems() {
        Console.SetCursorPosition(0, _firstDisplayLineNum);

        int displayItemIdx = _currentTopIdx;
        for (; displayItemIdx < GetItemsToDisplay().Count && 
                Console.CursorTop <= _lastDisplayLineNum; displayItemIdx++) {
            ClearLineNum(Console.CursorTop, ITEM_PREFIX.Length);
            Console.WriteLine($"{ITEM_PREFIX}{TrimToLength(GetItemsToDisplay()[displayItemIdx])}");
        }
        displayItemIdx --; // Reduce by 1 so it represents the last actually displayed item's index
        _scrollable = displayItemIdx < GetItemsToDisplay().Count;

        //We're allowing removal of items, this handles if the l;ast line is deleted
        Logger.Trace($"UI: Current line number before adjustment: {_currentLineNum}, CursorTop: {Console.CursorTop}, ShouldSkipLine: {ShouldSkipLine(_currentLineNum)}");
        while (_currentLineNum >= Console.CursorTop || ShouldSkipLine(CalculateSelectedItemIdx())) {
            _currentLineNum--;
            Logger.Trace($"UI: Current line number after adjustment: {_currentLineNum}, CursorTop: {Console.CursorTop}, ShouldSkipLine: {ShouldSkipLine(_currentLineNum)}");
        }
        Logger.Trace($"UI: Current selected line is {_currentLineNum}");

        // Write 2 blank lines to make sure lines cleared 
        Console.WriteLine(SPACER);
        Console.WriteLine(SPACER);

        Logger.Debug($"UI: Displayed items {_currentTopIdx} to {displayItemIdx} ({displayItemIdx - _currentTopIdx + 1} lines) of {GetItemsToDisplay().Count} (Scrollable? {(_scrollable ? "Yes" : "No")})");
        return Console.CursorTop;
    }

    // Calculates the index of the currently selected item. Explicitly named instead of using the logic throughout to 
    // improve readability and maintainability.
    protected int CalculateSelectedItemIdx() {
        return _currentLineNum - _firstDisplayLineNum + _currentTopIdx;
    }

    // The displayable (selectable) items to display. This is specific to the UI context (menu itmes, Courses, 
    // Subjects, fields, etc.)
    protected abstract List<string> GetItemsToDisplay();

    // Displays the options available to the user
    protected virtual void DisplayAvailableOptions() {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        Console.SetCursorPosition(0, _lastDisplayLineNum + OPTION_OFFSET_FROM_LASTLINE);
        Console.WriteLine($"++ {(_uiSpecificOptionsDescription.Length > 0 ? $"{_uiSpecificOptionsDescription}, " : "")} Up/Down to navigate, Enter to select, and Escape to quit ++");
        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    // Get the user's key press
    private ConsoleKeyInfo GetUserOption() {
        ConsoleKeyInfo key = Console.ReadKey(true);
        // Logger.Trace($"UI: Detected key press: {key.Key} ({key.KeyChar})");
        if (!ExitUI(key)) {
            while (!IsAcceptableOption(key)) {
                WriteError("Invalid key pressed. Please try again.");
                key = Console.ReadKey(true);
                ClearError();
                // Logger.Trace($"UI: Detected key press: {key.Key} ({key.KeyChar})");
            }
        }
        return key;
    }

    // Determines if the current UI should exit based on the key pressed.
    // By default, the UI will exit only if the Escape key is pressed but some UIs allow 'space' to also exit
    protected virtual bool ExitUI(ConsoleKeyInfo keyPressed) {
        return keyPressed.Key == ConsoleKey.Escape;
    }

    //Default is NOT to skip any lines
    protected virtual bool ShouldSkipLine(int lineIdx) => false;

    // Determines if the given key is acceptable for the current UI context.
    // Each UI can define what characters it will handle
    private bool IsAcceptableOption(ConsoleKeyInfo key) {
        return (IsAcceptableGeneralOption(key.Key) ||
                IsAcceptableUISpecificOption(key));
    }

    private bool IsAcceptableGeneralOption(ConsoleKey key) => AcceptableKeys.Contains(key);

    // Defaults to checking if the key character is in the list of acceptable characters for the current UI context, 
    // but we'll allow the subtypes to define how they want to define what is acceptable or not.
    protected virtual bool IsAcceptableUISpecificOption(ConsoleKeyInfo key) => _acceptableChars.Contains(key.KeyChar);

    protected void LogAndPause(string message) {
        Logger.Trace(message);
        Console.CursorVisible = true;
        Console.ReadKey(true);  //Doing nothing with the key pressed. Just need this because debug won;t work in VSCode for console input (at least on Mac!)
        Console.CursorVisible = false;
    }

    //Handles the generic key presses (up/down, Enter and Esc, allowed for _every_ UI). Defers to sub-type specific
    // specififc handling for any other detected key presses, to allow sub-types to add their own behavior.
    protected void HandleMenuSelection(ConsoleKeyInfo keyPressed) {
        ClearSelection();
        ClearError();
        switch (keyPressed.Key) {
            case ConsoleKey.UpArrow:
                NavigateUp();
                break;
            case ConsoleKey.DownArrow:
                NavigateDown();
                break;
            case ConsoleKey.Enter:
                Logger.Trace($"UI: Enter key. Currently selected item: {CalculateSelectedItemIdx()} - {GetItemsToDisplay()[CalculateSelectedItemIdx()]}");
                // Handle enter key
                if (AllowedToSelect(CalculateSelectedItemIdx())) {
                    Logger.Trace($"UI: Performing Select action in index {CalculateSelectedItemIdx()} (allowed to select!)");
                    PerformSelectAction(CalculateSelectedItemIdx());
                    Console.CursorVisible = false;  //Make sure the cursor is invisible again
                    DisplayUIScreen();
                } else {
                    Logger.Debug($"UI: Not allowed to edit line index {CalculateSelectedItemIdx()}");
                }
                break;
            case ConsoleKey.Escape:
                Logger.Trace("UI: Escape key");
                // Handle escape key
                break;
            default:
                Logger.Debug($"UI: Detected keypress {keyPressed.Key}");

                //Now handle any key press that is not a 'generic' key (special for the UI type). For example, 'space'
                // is allowed for editing the Details of Courses and Subjects but not alloowed for other UI types.
                if (IsAcceptableUISpecificOption(keyPressed)) {
                    if (HandleUISpecificOption(keyPressed, CalculateSelectedItemIdx())) {
                        Logger.Debug("Changes made, refreshing the display");
                        DisplaySelectableItems();  // Refresh the UI if the option was handled and changes were made
                    }
                } else {
                    Logger.Warning($"UI: Unhandled key: {keyPressed.Key}");
                }
                break;
        }
        MarkCurrentSelectedLine();
    }

    private void NavigateUp() {
        // Logger.Trace($"UI: Up arrow. Current top idx: {_currentTopIdx}, current bottom idx: {CurrentBottomIdx}, current line number: {_currentLineNum}");

        //Handle the up arrow.
        // If we're mnomt at the top of the UIO's display, move the selecvtion up 1
        // Otherwise, if we're on the top line of the UI's display window and there are undisplayed items above, 
        // scroll the entire displayed data and select the new top item displayed
        if (_currentLineNum == _firstDisplayLineNum) { //On the top displayable line
            if (OnFirstSelectableItem()) { //Cannot go up any further
                // Logger.Trace("UI: Already at the top of the list.");
                MarkCurrentSelectedLine();
                return;
            }
            _currentTopIdx--;
            DisplaySelectableItems();
        } else {
            _currentLineNum--;
        }

        // Some lines are 'unselectable' and should be skipped. For example, headers of sections (like the
        //  year number on modules in a course, etc.).
        // These _always_ occur inside the items list (i.e. at least the second line of the items, and at most 
        // the second last), so no need to worry about this pushing the selection out of bounds.
        if (ShouldSkipLine(CalculateSelectedItemIdx())) {
            NavigateUp();    //Go up again!
        }        
    }

    private void NavigateDown() {
        // Logger.Trace($"UI: Down arrow. Current top idx: {_currentTopIdx}, current bottom idx: {CurrentBottomIdx}, current line number: {_currentLineNum}");

        //Handle down arrow key
        // If we're not at the bottom of the list or displayed items, move the selection down 1 item
        // Oterwise, if we're at the bottom of the displayed window and there are undisplayed items below, 
        // scroll the entire displayed data and select the new bottom item displayed
        if (_currentLineNum == _lastDisplayLineNum) { //On the bottom displayable line
            if (OnLastSelectableItem()) { //Cannot go down any further
                // Logger.Trace("UI: Already at the bottom of the list.");
                MarkCurrentSelectedLine();
                return;
            }
            _currentTopIdx++;
            DisplaySelectableItems();
        } else if (!OnLastSelectableItem()) {
            _currentLineNum++;
        } else {
            // Logger.Trace("UI: On the last selectable item."); //Different error to the scrollable one so I can detect it visually
        }

        // Again, skip any 'unselectable' lines. 
        if (ShouldSkipLine(CalculateSelectedItemIdx())) {
            NavigateDown();    //Go down again!
        }
    }

    // Defines whether the 'select' action is allowed for the curent item. By default it is, but some UIs will have 
    // lines that are non-selectable.
    protected virtual bool AllowedToSelect(int selectedIdx) {
        return true; // By default, all items are allowed to be selected
    }

    //Performs whatever is appropriate when 'Enter' is pressed (in some cases edits, in others opens a new UI, etc.)
    // This is always specific to the UI sub-type
    protected abstract void PerformSelectAction(int selectedIdx);

    //Explicit method names instead of using the logic throughout the UI code for clarity and maintainability
    private bool OnFirstSelectableItem()  => CalculateSelectedItemIdx() == 0;
    private bool OnLastSelectableItem() => CalculateSelectedItemIdx() == GetItemsToDisplay().Count - 1;

    protected virtual bool HandleUISpecificOption(ConsoleKeyInfo keyChar, int selectedIdx) {
        // Default implementation does nothing
        if (_acceptableChars.Count > 0) {
            WriteError($"Acceptable menu option detected, but no action specified for that menu option (selected index: {selectedIdx})");
            Logger.Error($"UI: Acceptable menu option detected, but no action specified for that menu option (selected index: {selectedIdx})");
        }
        return false;
    }

    //
    //Screen and string helpers used throughout the UI and its derived classes
    //

    private void MarkCurrentSelectedLine() {
        Console.SetCursorPosition(0, _currentLineNum);
        Console.Write(">");
        Console.SetCursorPosition(0, GetErrorLineNum()+1);
    }

    private void ClearSelection() {
        Console.SetCursorPosition(0, _currentLineNum);
        Console.Write(" ");
        Console.SetCursorPosition(0, GetErrorLineNum()+1);
    }

    protected void ClearCurrentLine() => ClearLineNum(Console.CursorTop);

    protected void ClearLineNum(int lineNum, int fromColumn = 0) {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        Console.SetCursorPosition(fromColumn, lineNum);
        Console.Write(SPACER.Substring(fromColumn));

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    protected void ClearError() {
        ClearLineNum(GetErrorLineNum());
        lastError = "";
    }

    protected void WriteError(string message = "") {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;
        if (message != "") {
            ClearError();
            Console.SetCursorPosition(0, GetErrorLineNum());
            Console.WriteLine($"** ERROR: {message} ** ");
            lastError = message;
        } else if (lastError != "") {
            Console.SetCursorPosition(0, GetErrorLineNum());
            Console.WriteLine($"** ERROR: {lastError} ** ");
        }

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    protected string TrimToLength(string input, int toMaxLen = -1) {
        toMaxLen = (toMaxLen == -1 ? Console.WindowWidth: toMaxLen) - (ITEM_PREFIX.Length+1);
        return input.Substring(0, Math.Min(input.Length, toMaxLen));
    }
}

public class TestUI : UI {
    private readonly List<string> _items = new List<string>();
    private readonly List<int> _skipLines = new List<int>();

    public TestUI(int numElements = -1)

            : base("test options", "Test UI") {
        numElements = numElements == -1 ? DisplayWindowLength+5 : numElements;
        int skipCount = 1;
        for (int i = 1; i <= numElements-1; i++) {
            _items.Add("Option " + i);
            if (i % 5 == 0) {
                _items.Add("Skip line " + (skipCount++));
                _skipLines.Add(_items.Count - 1); // Keep track of the index of the skip line
            }
        }
        _items.Add("Option " + numElements);
    }

    protected override List<string> GetItemsToDisplay() => _items;

    protected override bool HandleUISpecificOption(ConsoleKeyInfo key, int selectedIdx) {
        Logger.Debug($"TestUI: Handling UI Specific keypress {key.KeyChar} on index {selectedIdx}");
        // Handle the menu selection here
        return false;
    }

    protected override void PerformSelectAction(int selectedIdx) {
        Logger.Trace($"TestUI: Selected item at index {selectedIdx} - [{GetItemsToDisplay()[selectedIdx]}]");
    }

    protected override bool ShouldSkipLine(int lineIdx) => _skipLines.Contains(lineIdx);
}

public class LmsUI : UI {
    private static readonly List<string> _items = new List<string>() {"Courses", "Subjects"};
    public LmsUI() : base("LMS options", "LMS Main menu") {
        Logger.Info("LmsUI: Main menu selection UI");
    }

    protected override List<string> GetItemsToDisplay() => _items;

    protected override void PerformSelectAction(int selectedIdx) {
        Logger.Trace($"LmsUI: Selected item at index {selectedIdx} - [{GetItemsToDisplay()[selectedIdx]}]");

        //Options are hard coded so always index means specific option!
        switch (selectedIdx) {
            case 0:
                new CourseSelectionUI().Display();
                break;
            case 1:
                // Handle "Subjects" option
                new SubjectSelectionUI().Display();
                break;
            default:
                Logger.Warning($"LmsUI: Unhandled selection index: {selectedIdx}");
                break;
        }
    }
}
