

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
    private static readonly int OPTION_OFFSET_FROM_LASTLINE = 2;
    private static readonly int ERROR_LINE_OFFSET_FROM_LASTLINE = 4;

    private static int _maxLastDisplayableLine = Console.WindowHeight - ERROR_LINE_OFFSET_FROM_LASTLINE;

    protected int _maxScreenWidth = Console.WindowWidth;


    protected int _firstDisplayLineNum = 0;
    protected int _lastDisplayLineNum = 0;
    protected string _uiTitle;

    private int _currentTopIdx = 0;
    private int _currentBottomIdx = 0;
    private int _currentLineNum = 0;

    protected bool _scrollable = false;

    private string _uiSpecificOptionsDescription = "";

    protected readonly List<ConsoleKey> AcceptableKeys = new List<ConsoleKey> { ConsoleKey.Escape, ConsoleKey.Enter, 
            ConsoleKey.UpArrow, ConsoleKey.DownArrow };
    protected readonly List<char> _acceptableChars = new List<char>();


    protected UI(string uiTitle, List<char> acceptableChars, string uiSpecificOptionsDescription = "") {
        _uiTitle = uiTitle;
        _acceptableChars = acceptableChars;
        _uiSpecificOptionsDescription = uiSpecificOptionsDescription;

        _lastDisplayLineNum = _maxLastDisplayableLine;
    }

    public void Display() {
        _currentLineNum = _firstDisplayLineNum;
        _currentTopIdx = 0;

        DisplayUIScreen();
        MarkCurrentSelectedLine();   //First item is currently selectable

        ConsoleKeyInfo key = GetUserOption();
        while (key.Key != ConsoleKey.Escape) {
            HandleMenuSelection(key);
            key = GetUserOption();
        }
    }

    private void DisplayUIScreen() {
        Console.Clear();

        DisplayUITitle();
        _firstDisplayLineNum = Console.CursorTop;
        _currentLineNum = _firstDisplayLineNum;

        _lastDisplayLineNum = DisplaySelectableItems() + _firstDisplayLineNum;
        Logger.Debug($"First display line: {_firstDisplayLineNum}, Last display line: {_lastDisplayLineNum}. Current line: {_currentLineNum}");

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
        _currentBottomIdx = CalculateDisplayableItemWindow();
        List<string> displayableItems = GetItemsToDisplay()[_currentTopIdx.._currentBottomIdx];
        int currItemNum = _currentTopIdx;
        int displayedLines = 0;
        for (; currItemNum < displayableItems.Count; currItemNum++, displayedLines++ ) {
                    Logger.Trace($"Current index {currItemNum}. Line: {Console.CursorTop}. Items count: {GetItemsToDisplay().Count}. Max displayable line: {_maxLastDisplayableLine}. First display line: {_firstDisplayLineNum}.");
            Console.WriteLine($"  | {displayableItems[currItemNum - _currentTopIdx]}");
        }
        _scrollable = currItemNum < GetItemsToDisplay().Count;
        _currentBottomIdx = currItemNum - (_scrollable ? 0 : 1);
        Logger.Debug($"Displayed items {_currentTopIdx} to {_currentBottomIdx} ({displayedLines} lines) of {GetItemsToDisplay().Count} (Scrollable? {(_scrollable ? "Yes" : "No")})");
        return displayedLines;
    }

    private int CalculateDisplayableItemWindow() {
        int maxDisplayableIdx = _currentTopIdx + (_maxLastDisplayableLine - _firstDisplayLineNum);    
        return Math.Min(maxDisplayableIdx, GetItemsToDisplay().Count-1);
    }

    private int CalculateSelectedItemIdx() {
        return _currentLineNum - _firstDisplayLineNum + _currentTopIdx;
    }

    private void MarkCurrentSelectedLine() {
        Logger.Debug($"Marking current selected line: {_currentLineNum} (selected item: {CalculateSelectedItemIdx()})");
        Console.SetCursorPosition(0, _currentLineNum);
        Console.Write(">");
        Console.SetCursorPosition(0, GetErrorLineNum()+1);
    }

    private void ClearSelection() {
        Logger.Debug($"Clearing selection for line {_currentLineNum} (index {CalculateSelectedItemIdx()})");
        Console.SetCursorPosition(0, _currentLineNum);
        Console.Write(" ");
        Console.SetCursorPosition(0, GetErrorLineNum()+1);
    }

    // The displayable (selectable) items to display
    protected abstract List<string> GetItemsToDisplay();

    // Displays the options available to the user
    private void DisplayAvailableOptions() {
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

    private bool IsAcceptableOption(ConsoleKeyInfo key) {
        return (IsAcceptableGeneralOption(key.Key) ||
                IsAcceptableUISpecificOption(key.KeyChar));
    }

    private bool IsAcceptableGeneralOption(ConsoleKey key) => AcceptableKeys.Contains(key);

    private bool IsAcceptableUISpecificOption(char keyChar) => _acceptableChars.Contains(keyChar);
    
    //Virtual in cadse I want to completely override this functionality (eg. don't allow Escape, etc.)
    protected virtual void HandleMenuSelection(ConsoleKeyInfo keyPressed) {
        ClearSelection();
        switch (keyPressed.Key) {
            case ConsoleKey.UpArrow:
                Logger.Debug($"Up arrow. Current top idx: {_currentTopIdx}, current bottom idx: {_currentBottomIdx}, current line number: {_currentLineNum}");
                //Handle the up arrow
                if (_currentLineNum == _firstDisplayLineNum) { //On the top displayable line
                    if (_currentTopIdx == 0) { //Cannot go up any further
                        WriteError("Already at the top of the list.");
                        return;
                    }
                    _currentTopIdx--;
                    _currentBottomIdx--;
                    DisplaySelectableItems();
                } else {
                    _currentLineNum--;
                }
                MarkCurrentSelectedLine();
                break;
            case ConsoleKey.DownArrow:
                Logger.Debug($"Down arrow. Current top idx: {_currentTopIdx}, current bottom idx: {_currentBottomIdx}, current line number: {_currentLineNum}");
                // Handle down arrow key
                if (_currentLineNum == _lastDisplayLineNum) { //On the bottom displayable line
                    if (_currentBottomIdx == GetItemsToDisplay().Count - 1) { //Cannot go down any further
                        WriteError("Already at the bottom of the list.");
                        return;
                    }
                    _currentTopIdx++;
                    _currentBottomIdx++;
                    DisplaySelectableItems();
                } else {
                    _currentLineNum++;
                }
                MarkCurrentSelectedLine();
                break;
            case ConsoleKey.Enter:
                Logger.Debug($"Enter key. Currently selected item: {GetCurrentlySelectedIdx()}");
                // Handle enter key
                break;
            case ConsoleKey.Escape:
                Logger.Debug("Escape key");
                // Handle escape key
                break;
            default:
                Logger.Debug($"Unhandled key: {keyPressed}");
                if (IsAcceptableUISpecificOption(keyPressed.KeyChar)) {
                    HandleUISpecificOption(keyPressed.KeyChar);
                }
                break;
        }
    }

    private int GetCurrentlySelectedIdx() {
        return _currentTopIdx + (_currentLineNum - _firstDisplayLineNum);
    }

    protected abstract void HandleUISpecificOption(char keyChar);


    private string spacer => new string(' ', Console.WindowWidth);

    private void ClearLineNum(int lineNum, int fromColumn = 0) {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        Console.SetCursorPosition(fromColumn, lineNum);
        Console.Write(spacer.Substring(fromColumn));

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    private void ClearError() => ClearLineNum(GetErrorLineNum());

    private void WriteError(string message) {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        ClearError();
        Console.SetCursorPosition(0, GetErrorLineNum());
        Console.WriteLine($"** {message} ** ");

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }
}

public class TestUI : UI {

    public TestUI() 
            : base("Test UI", new List<char> { 'a', 'b', 'c' }, "'a' to blah, 'b' to wibble or 'c' to shimmy") {}

    protected override List<string> GetItemsToDisplay() {
        // 100 options. More than enough to fit in the screen, 
        List<string> items = new List<string>();
        for (int i = 1; i < 100; i++) items.Add("Option " + i);
        return items;
    }

    protected override void HandleUISpecificOption(char keyChar) {
        Logger.Trace($"Key {keyChar} pressed");
        // Handle the menu selection here
    }
}
