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
using LMS.Data;
using LMS.DisplayDataModels;

namespace LMS.UI;

public class SubjectSelectionUI :UI {
    private List<string> _subjectLines = new List<string>();
    private List<Subject> _subjects = new List<Subject>(); //MUST be in the same order as the subjectLines (line 1 should corespond to the code for line 1, etc.)

    private DataStore _ds;

    public SubjectSelectionUI() :
            base("Subjects", "Select a Subject", new List<char> { 'E', 'e', 'C', 'c', 'D', 'd' },
                    "'E' - New Exam based Subject, 'C' - New CA based Subject, 'D' - Delete selected Subject") {
        Logger.Info("SubjectSelectionUI: Subject Selection UI initialising");

        _ds = DataFactory.GetDatastore();
        foreach (string code in _ds.Subjects.Keys) {
            AddSubjectToLists(_ds.Subjects[code]);
        }
        Logger.Debug($"SubjectSelectionUI: Subject Selection UI initialised for {_subjectLines.Count} subjects");
    }

    private void AddSubjectToLists(Subject subject) {
        _subjectLines.Add(GetDisplayLine(subject));
        _subjects.Add(subject);
    }

    private string GetDisplayLine(Subject subject) {
        return $"{subject.Code, -10} - {TrimToLength(subject.Title, Console.WindowWidth - 15)}";
    }

    private void RemoveSubjectFromLists(int selectedIdx) {
        _subjectLines.RemoveAt(selectedIdx);
        _subjects.RemoveAt(selectedIdx);
    }

    protected override List<string> GetItemsToDisplay() => _subjectLines;

   // Handles menu selection. Returns a bool as to whether the course list wss changed or not (whether to reload it!)
    protected override bool HandleUISpecificOption(ConsoleKeyInfo keyPressed, int selectedIdx) {
        Logger.Debug($"SubjectSelectionUI: Handling UI Specific keypress {keyPressed.KeyChar} on index {selectedIdx}");
        bool changeApplied = false;
        switch (keyPressed.KeyChar) {
            case 'E':   //Fall through to handle lower case char as well
            case 'e':
                // Create a new TestedSubject and allow the user to edit it's details
                Logger.Debug("SubjectSelectionUI: Adding new TestedSubject (Exam based subject)");

                TestedSubject newTestedSubject = new TestedSubject("", 0, "", "", "", 0);
                bool escPressed = (new TestedSubjectDetailsUI(_ds, newTestedSubject, true).Display());
                if (!escPressed) {
                    _ds.AddUpdateSubject(newTestedSubject);
                    _ds.Save();
                    AddSubjectToLists(newTestedSubject);
                }
                changeApplied = true;
                break;
            case 'C':   //Fall through to handle lower case char as well
            case 'c':
                //Create a new ContinuousAssessmentSubject and allow the user to edit it's details
                Logger.Debug("SubjectSelectionUI: Adding new ContinuousAssessmentSubject");

                ContinuousAssessmentSubject newCASubject = new ContinuousAssessmentSubject("", 0, "", "", "");
                escPressed = (new ContinuousAssessmentSubjectDetailsUI(_ds, newCASubject, true).Display());
                if (!escPressed) {
                    _ds.AddUpdateSubject(newCASubject);
                    _ds.Save();
                    AddSubjectToLists(newCASubject);
                }
                changeApplied = true;
                break;
            case 'D':   //Fall through to handle lower case char as well
            case 'd':
                // Delete the currently selected course
                Logger.Info($"SubjectSelectionUI: Deleting subject with code: {_subjects[selectedIdx].Code}");

                //Danger - Not asking for confirmation here!!!!!
                //Check if the subject is used for any course before removing it
                List<string> coursesUsingSubject = IsSubjectStudiedInAnyCourse(_subjects[selectedIdx].Code);
                if (coursesUsingSubject.Count == 0) {
                    Logger.Debug($"SubjectSelectionUI: Subject (index {selectedIdx}) { _subjects[selectedIdx].Code } is not studied in any course. Proceeding with deletion.");

                    _ds.RemoveSubject(_subjects[selectedIdx].Code);
                    _ds.Save();
                    RemoveSubjectFromLists(selectedIdx);

                    changeApplied = true;
                } else {
                    Logger.Warning($"SubjectSelectionUI: Unable to delete subject. Subject is studied on the following courses [{string.Join(", ", coursesUsingSubject)}].");
                    WriteError($"Unable to delete {_subjects[selectedIdx].Code}. Studied on courses: [{string.Join(", ", coursesUsingSubject)}]");
                }

                break;
            default:

                break;
        }
        return changeApplied;
    }

    //Attempt to use LINQ
    private List<string> IsSubjectStudiedInAnyCourse(string subjectCode) =>
        _ds.Courses.Values.Where(c => IsSubjectStudiedOnCourse(c, subjectCode))
            .Select(c => c.Code)
            .ToList();

    private bool IsSubjectStudiedOnCourse(Course c, string subjectCode) {
        foreach (int yr in c.SubjectsByYear.Keys) {
            if (c.SubjectsByYear[yr].Any(s => s.Code == subjectCode)) {
                return true;    //Return as soon as one is found!
            }
        }
        return false;
    }

    protected override void PerformSelectAction(int selectedIdx) {
        bool escPressed = false;
        Subject s = _subjects[selectedIdx];
        Logger.Trace($"SubjectSelectionUI: Selected subject: {s}");
        if (_subjects[selectedIdx] is TestedSubject) {
            escPressed = (new TestedSubjectDetailsUI(_ds, (TestedSubject)s).Display());
        }  else if (_subjects[selectedIdx] is ContinuousAssessmentSubject) {
            escPressed = (new ContinuousAssessmentSubjectDetailsUI(_ds, (ContinuousAssessmentSubject)s).Display());
        }
        Logger.Trace($"SubjectSelectionUI: Esc pressed: {escPressed} - Subject new state: {s}");

        if (!escPressed) {
            _ds.AddUpdateSubject(_subjects[selectedIdx]);
            _subjectLines[selectedIdx] = GetDisplayLine(_subjects[selectedIdx]);
            _ds.Save();
        }
    }
}

public abstract class SubjectDetailsUI<T> : UI where T : Subject {
    protected List<string> _displayLines = new List<string>();
    private T _originalSubject;
    protected T _subject;

    protected int _fieldEditStartPos = 0;

    private bool _isNewSubject;

    private DataStore _ds;

    public SubjectDetailsUI(DataStore ds, T subject, bool isNewSubject, List<char>? acceptableChars = null) : base("Subject Details", "Edit the details of the subject", acceptableChars) {
        _ds = ds;
        _originalSubject = subject;
        _subject = (T)subject.Clone();
        _isNewSubject = isNewSubject;

        LoadSubjectDetailsForDisplay(_subject);

        //Need to ensure the ':' is aligned on all displayed lines!
        _fieldEditStartPos = _displayLines[0].IndexOf(':') + 2 + ITEM_PREFIX.Length;
    }

    protected void LoadSubjectDetailsForDisplay(T subject) {
        _displayLines.Clear();

        _displayLines.Add(GetDisplayLine("Code", _subject.Code));
        _displayLines.Add(GetDisplayLine("Title", _subject.Title));
        _displayLines.Add(GetDisplayLine("Description", _subject.Description));
        _displayLines.Add(GetDisplayLine("Credits", _subject.Credits));
        _displayLines.Add(GetDisplayLine("Lecturer", _subject.Lecturer));

        AddSubjectTypeSpecificLines(subject, _displayLines);
    }

    protected override bool IsAcceptableUISpecificOption(ConsoleKeyInfo key) {
        return base.IsAcceptableUISpecificOption(key) || key.Key == ConsoleKey.Spacebar;
    }

    protected string GetDisplayLine(string fieldName, Object contents) {
        return $"{fieldName.PadRight(13)} : {contents.ToString()}";
    }


    protected override List<string> GetItemsToDisplay() => _displayLines;

    protected abstract void AddSubjectTypeSpecificLines(T subject, List<string> lines);

     protected override void DisplayAvailableOptions() {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        Console.SetCursorPosition(0, _lastDisplayLineNum + OPTION_OFFSET_FROM_LASTLINE);
        Console.WriteLine($"++ Up/Down to navigate, Enter to edit a field, Space to save, Esc to quit ++");

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    protected override bool HandleUISpecificOption(ConsoleKeyInfo keyPressed, int selectedIdx) {
        Logger.Debug($"SubjectDetailsUI: Handling UI Specific keypress {keyPressed.KeyChar} ({keyPressed.Key}) on index {selectedIdx}");
        bool changeApplied = false;
        switch (keyPressed.KeyChar) {
            default:
                if (keyPressed.Key == ConsoleKey.Spacebar) {
                    Logger.Debug($"SubjectDetailsUI: Save the subject details - {_subject.ToString()}");
                    _originalSubject.UpdateFrom(_subject);
                    changeApplied = true;
                }
                break;
        }
        return changeApplied;
    }

     protected override void PerformSelectAction(int selectedIdx) {
        Logger.Trace($"SubjectDetailsUI: Editing subject line {selectedIdx} - {_subject.GetClassType()}");
        ClearLineNum(CurrentLineNum, _fieldEditStartPos);
        Console.SetCursorPosition(_fieldEditStartPos, CurrentLineNum);
        string newContents = GetNewFieldContents();
        if ("" != newContents) {
            switch (selectedIdx) {
                case 0:
                    if (_ds.Subjects.ContainsKey(newContents)) {
                        Logger.Warning($"SubjectDetailsUI: Subject code {newContents} already exists in the database.");
                        WriteError($"Subject code {newContents} already exists. Please enter a unique code.");
                    } else {
                        _subject.Code = newContents;
                        _displayLines[0] = GetDisplayLine("Code", _subject.Code);
                    }
                    // Code line selected
                    break;
                case 1:
                    // Title line selected
                    _subject.Title = newContents;
                    _displayLines[1] = GetDisplayLine("Title", _subject.Title);
                    break;
                case 2:
                    _subject.Description = newContents;
                    _displayLines[2] = GetDisplayLine("Description", _subject.Description);
                    // Description line selected
                    break;
                case 3:
                    // Credits line selected
                    try {
                        _subject.Credits = long.Parse(newContents);
                        _displayLines[3] = GetDisplayLine("Credits", _subject.Credits);
                    } catch (FormatException) {
                        WriteError("Invalid number format for Credits.");
                    }
                    break;
                case 4:
                    // Lecturer line selected
                    _subject.Lecturer = newContents;
                    _displayLines[4] = GetDisplayLine("Lecturer", _subject.Lecturer);
                    break;
                default:
                    PerformSubjectTypeSpecificSelectAction(selectedIdx, newContents);
                    break;
            }
            Logger.Debug($"SubjectDetailsUI: Finished editing line {selectedIdx} - Subject is now [{_subject}]");
        } else {
            Logger.Debug($"SubjectDetailsUI: Empty field contents for line {selectedIdx}. Subject unchanged [{_subject}]");
        }
    }

    private string GetNewFieldContents() {
        Console.CursorVisible = true;
        string input = Console.ReadLine() ?? "";
        Console.CursorVisible = false;
        Logger.Trace($"SubjectDetailsUI: New field contents entered: {input}");
        return input;
    }

    //If it's an existing Subject we cannot select the 'code' line. Otherwise, check if there are type sopecific restrictions
    protected override bool AllowedToSelect(int selectedIdx) {
        Logger.Trace($"SubjectDetailsUI: Checking if line {selectedIdx} is allowed to be selected. - Is new subject: {_isNewSubject}. Type specific check {AllowedToSelectForType(selectedIdx)}");
        if (selectedIdx == 0) {
            return _isNewSubject;
        }
        return AllowedToSelectForType(selectedIdx);

    }

    protected virtual bool AllowedToSelectForType(int selectedIdx) => true;

    protected virtual void PerformSubjectTypeSpecificSelectAction(int selectedIdx, string newContents) {
        // Default implementation does nothing
    }

    protected override bool ExitUI(ConsoleKeyInfo keyPressed) {
        return keyPressed.Key == ConsoleKey.Escape || keyPressed.Key == ConsoleKey.Spacebar;
    }
}

public class TestedSubjectDetailsUI : SubjectDetailsUI<TestedSubject> {
    public TestedSubjectDetailsUI(DataStore ds, TestedSubject subject, bool isNewSubject = false) : 
            base(ds, subject, isNewSubject) {}

    protected override void AddSubjectTypeSpecificLines(TestedSubject subject, List<string> lines) {
        TestedSubject testedSubject = (TestedSubject)subject;
        lines.Add(GetDisplayLine("Exam duration", testedSubject.ExamDuration));
    }

    protected override void PerformSubjectTypeSpecificSelectAction(int selectedIdx, string newContents) {
        switch (selectedIdx) {
            case 5: //Exam duration
                try {
                    Console.CursorVisible = true;
                    _subject.ExamDuration = long.Parse(newContents);
                    _displayLines[5] = GetDisplayLine("Exam duration", _subject.ExamDuration);
                } catch (FormatException) {
                    Console.CursorVisible = false;
                    WriteError("Invalid number format for Exam Duration.");
                }
                break;
            default:
                //non-selectable line! Should never have gotten here!
                Logger.Error("TestSubjectDetailsUI: Unselectable line selected - Check how!");
                break;
        }
    }

}

public class ContinuousAssessmentSubjectDetailsUI : SubjectDetailsUI<ContinuousAssessmentSubject> {

    private int skipLine = -1;

    public ContinuousAssessmentSubjectDetailsUI(DataStore ds, ContinuousAssessmentSubject subject, bool isNewSubject = false) :
            base(ds, subject, isNewSubject, new List<char>() { 'A', 'a', 'R', 'r' }) {}

   protected override void DisplayAvailableOptions() {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        Console.SetCursorPosition(0, _lastDisplayLineNum + OPTION_OFFSET_FROM_LASTLINE);
        Console.WriteLine($"++ 'A' - Add an Assignment, 'R' - Remove an Assignment, Up/Down to navigate, Enter to edit a field, Space to save, Esc to quit ++");

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    protected override void AddSubjectTypeSpecificLines(ContinuousAssessmentSubject subject, List<string> lines) {
        skipLine = lines.Count;
        lines.Add("Assignments:");
        subject.Assignments.ForEach(a => lines.Add(GetAssignmentDisplayLine(a)));
    }

    private string GetAssignmentDisplayLine(Assignment assignment) => 
            $"    {assignment.Title, -30} (Weight: {assignment.Weight})";

    protected override bool ShouldSkipLine(int selectedIdx)  => selectedIdx == skipLine;

    protected override bool AllowedToSelectForType(int selectedIdx) => selectedIdx <= skipLine;

    protected override bool HandleUISpecificOption(ConsoleKeyInfo keyPressed, int selectedIdx) {
        Logger.Debug($"ContinuousAssessmentSubjectDetailsUI: Handling UI specific keypress {keyPressed.KeyChar} on index {selectedIdx}");
        bool changeApplied = false;
        switch (keyPressed.KeyChar) {
           case 'A':   //Fall thru to handle lowercase 'a' as well
           case 'a':
                // Add an assignment to the CA subject
                changeApplied = AddAssignment(GetMenuLineNum());
                DisplayAvailableOptions();  //Redisplay the available options after adding an assignment (we used this line for the data entry)
                break;
            case 'R':   //Fall thru to handle lowercase 'r' as well
            case 'r':
                // Remove an assignment from the CA subject
                changeApplied = RemoveAssignment(selectedIdx);
                break;
            default:
                Logger.Trace($"ContinuousAssessmentSubjectDetailsUI: Key not handled, fall upwards. Default handling for keypress {keyPressed.KeyChar} ({keyPressed.Key}) on index {selectedIdx}");
                base.HandleUISpecificOption(keyPressed, selectedIdx);
                break;
        }
        return changeApplied;
    }

    private bool RemoveAssignment(int selectedIdx) {
        //Figure out the Assignment corresponding to the selectedIdx
        int assignmentIdx = selectedIdx - (skipLine + 1);   //Only 1 skipline for CA subjects, anything after that is an assignment
        if (assignmentIdx < 0) {
            Logger.Debug($"ContinuousAssessmentSubjectDetailsUI: Attempting to remove an assignment, but non-assignment line selected: {selectedIdx}");
            return false;
        }

        if (assignmentIdx >=  _subject.Assignments.Count) {
            Logger.Warning($"ContinuousAssessmentSubjectDetailsUI: Detected assignment idx {assignmentIdx} out of range for removal ({_subject.Assignments.Count} assignments present)");
            throw new ArgumentOutOfRangeException(nameof(selectedIdx), $"Assignment index {assignmentIdx} out of range for removal");
        }
        Logger.Debug($"ContinuousAssessmentSubjectDetailsUI: Removing assignment [{_displayLines[selectedIdx].Trim()}] at assignment index {assignmentIdx}");
        _subject.RemoveAssignment(_subject.Assignments[assignmentIdx]);
        _displayLines.RemoveAt(selectedIdx);
        return true;
    }

    private bool AddAssignment(int inputEntryLineNum) {
        // Implementation for adding an assignment goes here
        bool added = false;


        Console.SetCursorPosition(0, inputEntryLineNum);
        ClearCurrentLine(); // Clear the current line for input
        Console.Write("Assignment Weight :            Title : ");
        
        long weight = GetAssignmentWeight(inputEntryLineNum, 20);

        string? title = null;
        if (weight > 0) {
            title = GetAssignmentTitle(inputEntryLineNum, 39);
        }

        if (! string.IsNullOrEmpty(title?.Trim())) {
            Assignment newAssignment = new Assignment(title, weight);
            _subject.AddAssignment(newAssignment);
            // _displayLines.Add(GetAssignmentDisplayLine(newAssignment));
            LoadSubjectDetailsForDisplay(_subject);

            added = true;

            Logger.Debug($"ContinuousAssessmentSubjectDetailsUI: Added assignment. Subject details now [{_subject}]");
        }
        return added;
    }

    private long GetAssignmentWeight(int inputEntryLineNum, int cursorLeft) {
        Console.SetCursorPosition(cursorLeft, inputEntryLineNum);
        Console.CursorVisible = true;
        try {
            if (long.TryParse(Console.ReadLine(), out long weight)) {
                return weight;
            }
            Logger.Warning("ContinuousAssessmentSubjectDetailsUI: Invalid weight entered.");
            return 0;
        } finally {
            Console.CursorVisible = false;  //Always make sure cursor is invisible again
        }
    }

    private string? GetAssignmentTitle(int inputEntryLineNum, int cursorLeft) {
        Console.SetCursorPosition(cursorLeft, inputEntryLineNum);
        Console.CursorVisible = true;
        try {
            return Console.ReadLine();
        } finally {
            Console.CursorVisible = false;  //Always make sure cursor is invisible again
        }
    }

}
