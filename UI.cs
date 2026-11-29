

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

public abstract class UI {
    protected static readonly int OPTION_OFFSET_FROM_LASTLINE = 2;
    protected static readonly int ERROR_LINE_OFFSET_FROM_LASTLINE = 4;

    private static readonly string ITEM_PREFIX = "  | ";


    private static readonly string SPACER = new string(' ', Console.WindowWidth - ITEM_PREFIX.Length);


    protected int _maxScreenWidth = Console.WindowWidth;


    protected readonly int _firstDisplayLineNum = 2;
    protected readonly int _lastDisplayLineNum = 20;
    protected int DisplayWindowLength  { get => _lastDisplayLineNum - _firstDisplayLineNum + 1; }
    protected int CurrentBottomIdx { get => Math.Min(_currentTopIdx + DisplayWindowLength - 1, GetItemsToDisplay().Count); }
    protected string _uiTitle;
    protected string _uiItemType;

    private int _currentTopIdx = 0;
    private int _currentLineNum = 0;

    protected bool _scrollable = false;

    private string _uiSpecificOptionsDescription = "";

    protected readonly List<ConsoleKey> AcceptableKeys = new List<ConsoleKey> { ConsoleKey.Escape, ConsoleKey.Enter, 
            ConsoleKey.UpArrow, ConsoleKey.DownArrow };
    protected readonly List<char> _acceptableChars = new List<char>();


    protected UI(string uiItemType, string uiTitle, List<char>? acceptableChars = null, string uiSpecificOptionsDescription = "") {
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
        while (key.Key != ConsoleKey.Escape) {
            HandleMenuSelection(key);
            key = GetUserOption();
        }
        return key.Key == ConsoleKey.Escape;
    }

    private void DisplayUIScreen() {
        Console.Clear();

        DisplayUITitle();

        DisplaySelectableItems();

        DisplayAvailableOptions();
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
        for (; displayItemIdx < GetItemsToDisplay().Count && Console.CursorTop <= _lastDisplayLineNum; displayItemIdx++) {
                    Logger.Trace($"Current index {displayItemIdx} of {GetItemsToDisplay().Count}. Line: {Console.CursorTop}.  Max displayable line: {_lastDisplayLineNum}. First display line: {_firstDisplayLineNum}.");
            ClearLineNum(Console.CursorTop, ITEM_PREFIX.Length);
            Console.WriteLine($"{ITEM_PREFIX}{TrimToLength(GetItemsToDisplay()[displayItemIdx])}");
        }
        displayItemIdx --; // Reduce by 1 so it represents the last actually displayed item's index
        _scrollable = displayItemIdx < GetItemsToDisplay().Count;
        Logger.Debug($"Displayed items {_currentTopIdx} to {displayItemIdx} ({displayItemIdx - _currentTopIdx + 1} lines) of {GetItemsToDisplay().Count} (Scrollable? {(_scrollable ? "Yes" : "No")})");
        return Console.CursorTop;
    }

    protected int CalculateSelectedItemIdx() {
        return _currentLineNum - _firstDisplayLineNum + _currentTopIdx;
    }

    // private int GetCurrentlySelectedIdx() {
    //     return _currentTopIdx + (_currentLineNum - _firstDisplayLineNum);
    // }

    // The displayable (selectable) items to display
    protected abstract List<string> GetItemsToDisplay();

    // Displays the options available to the user
    protected virtual void DisplayAvailableOptions() {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        Console.SetCursorPosition(0, _lastDisplayLineNum + OPTION_OFFSET_FROM_LASTLINE);
        Console.WriteLine($"++ {(_uiSpecificOptionsDescription.Length > 0 ? $"{_uiSpecificOptionsDescription}, " : "")} Up/Down to navigate, Enter to select, and Escape to quit ++");

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    // Get the user's menu selection
    private ConsoleKeyInfo GetUserOption() {
        ConsoleKeyInfo key = Console.ReadKey(true);
        Logger.Trace($"Detected key press: {key.Key} ({key.KeyChar})");
        if (key.Key != ConsoleKey.Escape) {            
            while (!IsAcceptableOption(key)) {
                WriteError("Invalid key pressed. Please try again.");
                key = Console.ReadKey(true);
                ClearError();
                Logger.Trace($"Detected key press: {key.Key} ({key.KeyChar})");
            }
        }
        return key;
    }

    protected virtual bool ShouldSkipLine(int lineIdx) {
        Logger.Trace("Default ShouldSkipLine - always false");
        return false;
    }

    private bool IsAcceptableOption(ConsoleKeyInfo key) {
        return (IsAcceptableGeneralOption(key.Key) ||
                IsAcceptableUISpecificOption(key));
    }

    private bool IsAcceptableGeneralOption(ConsoleKey key) => AcceptableKeys.Contains(key);

    protected virtual bool IsAcceptableUISpecificOption(ConsoleKeyInfo key) => _acceptableChars.Contains(key.KeyChar);
    
    //Virtual in case I want to completely override this functionality (eg. don't allow Escape, etc.)
    protected virtual void HandleMenuSelection(ConsoleKeyInfo keyPressed) {
        ClearSelection();
        ClearError();
        switch (keyPressed.Key) {
            case ConsoleKey.UpArrow:
                Logger.Trace($"Up arrow. Current top idx: {_currentTopIdx}, current bottom idx: {CurrentBottomIdx}, current line number: {_currentLineNum}");
                //Handle the up arrow
                if (_currentLineNum == _firstDisplayLineNum) { //On the top displayable line
                    if (OnFirstSelectableItem()) { //Cannot go up any further
                        Logger.Trace("Already at the top of the list.");
                        MarkCurrentSelectedLine();
                        return;
                    }
                    _currentTopIdx--;
                    DisplaySelectableItems();
                } else {
                    _currentLineNum--;
                }

                if (ShouldSkipLine(CalculateSelectedItemIdx())) {
                    HandleMenuSelection(keyPressed);    //Go up again!
                }

                break;
            case ConsoleKey.DownArrow:
                Logger.Trace($"Down arrow. Current top idx: {_currentTopIdx}, current bottom idx: {CurrentBottomIdx}, current line number: {_currentLineNum}");
                // Handle down arrow key
                if (_currentLineNum == _lastDisplayLineNum) { //On the bottom displayable line
                    if (OnLastSelectableItem()) { //Cannot go down any further
                        Logger.Trace("Already at the bottom of the list.");
                        MarkCurrentSelectedLine();
                        return;
                    }
                    _currentTopIdx++;
                    DisplaySelectableItems();
                } else if (!OnLastSelectableItem()) {
                    _currentLineNum++;
                } else {
                    Logger.Trace("On the last selectable item."); //Different error to the scrollable one so I can detect it visually
                }

                if (ShouldSkipLine(CalculateSelectedItemIdx())) {
                    HandleMenuSelection(keyPressed);    //Go down again!
                }

                break;
            case ConsoleKey.Enter:
                Logger.Trace($"Enter key. Currently selected item: {CalculateSelectedItemIdx()} - {GetItemsToDisplay()[CalculateSelectedItemIdx()]}");
                // Handle enter key
                PerformSelectAction(CalculateSelectedItemIdx());
                Console.CursorVisible = false;  //Make sure the cursor is invisible again
                DisplayUIScreen();
                break;
            case ConsoleKey.Escape:
                Logger.Trace("Escape key");
                // Handle escape key
                break;
            default:
                if (IsAcceptableUISpecificOption(keyPressed)) {
                    HandleUISpecificOption(keyPressed, CalculateSelectedItemIdx());
                } else {
                    Logger.Warning($"Unhandled key: {keyPressed}");
                }
                break;
        }
        MarkCurrentSelectedLine();
    }

    protected abstract void PerformSelectAction(int selectedIdx);

    private bool OnFirstSelectableItem()  => CalculateSelectedItemIdx() == 0;
    private bool OnLastSelectableItem() => CalculateSelectedItemIdx() == GetItemsToDisplay().Count - 1;

    protected virtual void HandleUISpecificOption(ConsoleKeyInfo keyChar, int selectedIdx) {
        // Default implementation does nothing
        if (_acceptableChars.Count > 0) {
            WriteError($"Acceptable menu option detected, but no action specified for that menu option (selected index: {selectedIdx})");
            Logger.Error($"Acceptable menu option detected, but no action specified for that menu option (selected index: {selectedIdx})");
        }   
    }


    private void MarkCurrentSelectedLine() {
        Logger.Trace($"Marking current selected line: {_currentLineNum} (selected item index: {CalculateSelectedItemIdx()} [{GetItemsToDisplay()[CalculateSelectedItemIdx()]}])");

        Console.SetCursorPosition(0, _currentLineNum);
        Console.Write(">");
        Console.SetCursorPosition(0, GetErrorLineNum()+1);
    }

    private void ClearSelection() {
        Logger.Trace($"Clearing selection for line {_currentLineNum} (index {CalculateSelectedItemIdx()})");

        Console.SetCursorPosition(0, _currentLineNum);
        Console.Write(" ");
        Console.SetCursorPosition(0, GetErrorLineNum()+1);
    }

    private void ClearLineNum(int lineNum, int fromColumn = 0) {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        Console.SetCursorPosition(fromColumn, lineNum);
        Console.Write(SPACER.Substring(fromColumn));

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    private void ClearError() => ClearLineNum(GetErrorLineNum());

    private void WriteError(string message) {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        ClearError();
        Console.SetCursorPosition(0, GetErrorLineNum());
        Console.WriteLine($"** ERROR: {message} ** ");

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    protected string TrimToLength(string input, int toMaxLen = -1) {
        toMaxLen = (toMaxLen == -1 ? Console.WindowWidth: toMaxLen) - ITEM_PREFIX.Length;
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

    protected override void HandleUISpecificOption(ConsoleKeyInfo key, int selectedIdx) {
        Logger.Trace($"Key {key.KeyChar} (or {key.Key}) pressed on selected index {selectedIdx}");
        // Handle the menu selection here
    }

    protected override void PerformSelectAction(int selectedIdx) {
        Logger.Trace($"Selected item at index {selectedIdx} - [{GetItemsToDisplay()[selectedIdx]}]");
    }

    protected override bool ShouldSkipLine(int lineIdx) {
        return _skipLines.Contains(lineIdx);
    }
}

public class LmsUI : UI {
    private static readonly List<string> _items = new List<string>() {"Courses", "Subjects"};
    public LmsUI() : base("LMS options", "LMS Main menu") {
        Logger.Info("Main menu selection UI");
    }

    protected override List<string> GetItemsToDisplay() => _items;

    protected override void PerformSelectAction(int selectedIdx) {
        Logger.Trace($"Selected item at index {selectedIdx} - [{GetItemsToDisplay()[selectedIdx]}]");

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
                Logger.Warning($"Unhandled selection index: {selectedIdx}");
                break;
        }
    }
}
