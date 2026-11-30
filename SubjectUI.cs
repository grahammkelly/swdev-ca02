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
            base("Subjects", "Select a Subject", new List<char> { 'E', 'C', 'D' }, 
                    "'E' - New Exam based Subject, 'C' - New Continuous Assessment based Subject, 'D' - Delete selected Subject") {
        Logger.Info("SubjectSelectionUI: Subject Selection UI initialising");
        _ds = DataFactory.GetDatastore();
        foreach (string code in _ds.Subjects.Keys) {
            AddSubjectToLists(_ds.Subjects[code]);
        }
        Logger.Debug($"SubjectSelectionUI: Subject Selection UI initialised for {_subjectLines.Count} subjects");
    }    

    private void AddSubjectToLists(Subject subject) {
        _subjectLines.Add($"{subject.Code, -10} - {TrimToLength(subject.Title, Console.WindowWidth - 15)}");
        _subjects.Add(subject);
    }

    private void RemoveSubjectFromLists(int selectedIdx) {
        _subjectLines.RemoveAt(selectedIdx);
        _subjects.RemoveAt(selectedIdx);
    }

    protected override List<string> GetItemsToDisplay() => _subjectLines;

   // Handles menu selection. Returns a bool as to whether the course list wss changed or not (whether to reload it!)
    protected override void HandleUISpecificOption(ConsoleKeyInfo keyPressed, int selectedIdx) {
        Logger.Debug($"SubjectSelectionUI: Handling UI Specific keypress {keyPressed.KeyChar} on index {selectedIdx}");
        switch (keyPressed.KeyChar) {
            case 'E':
                // Create a new Course and allow the user to edit it's details
                Logger.Debug("Adding new subject");
                TestedSubject newSubject = new TestedSubject("", 0, "", "", "", 0);
                bool escPressed = (new TestedSubjectDetailsUI(newSubject).Display());
                if (!escPressed) {
                    _ds.AddUpdateSubject(newSubject);
                    _ds.Save();
                    AddSubjectToLists(newSubject);
                }
                break;
            case 'D':
                // Delete the currently selected course
                Logger.Info($"SubjectSelectionUI: Deleting subject with code: {_subjects[selectedIdx].Code}");
                
                //Danger - Not asking for confirmation here!!!!!
                RemoveSubjectFromLists(selectedIdx);
                _ds.RemoveSubject(_subjects[selectedIdx].Code);
                _ds.Save();

                //TODO - What if we remove the last item in the list? How to handle the selected index afterwards?

                break;
            default:
                
                break;
        }
    }

    protected override void PerformSelectAction(int selectedIdx) {
        bool escPressed = false;
        Subject s = _subjects[selectedIdx];
        Logger.Trace($"SubjectSelectionUI: Selected subject: {s}");
        if (_subjects[selectedIdx] is TestedSubject) {
            escPressed = (new TestedSubjectDetailsUI((TestedSubject)s).Display());
        }  else if (_subjects[selectedIdx] is ContinuousAssessmentSubject) {
            escPressed = (new ContinuousAssessmentSubjectDetailsUI((ContinuousAssessmentSubject)s).Display());
        }
        Logger.Trace($"SubjectSelectionUI: Esc pressed: {escPressed} - Subject new state: {s}");

        if (!escPressed) {
            AddSubjectToLists(_ds.Subjects[_subjects[selectedIdx].Code]);
            _ds.Save();
        }
    }

}

public abstract class SubjectDetailsUI : UI {
    protected List<string> _displayLines = new List<string>();
    private Subject _subject;

    public SubjectDetailsUI(Subject subject, List<char>? acceptableChars = null) : base("Subject Details", "Edit the details of the subject", acceptableChars) {
        _subject = subject;

        _displayLines.Add($"Code: {_subject.Code}");
        _displayLines.Add($"Title: {_subject.Title}");
        _displayLines.Add($"Description: {_subject.Description}");
        _displayLines.Add($"Credits: {_subject.Credits}");
        _displayLines.Add($"Lecturer: {_subject.Lecturer}");
        
        AddSubjectTypeSpecificLines(subject, _displayLines);
    }

    protected override List<string> GetItemsToDisplay() => _displayLines;

    protected abstract void AddSubjectTypeSpecificLines(Subject subject, List<string> lines);

     protected override void DisplayAvailableOptions() {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        Console.SetCursorPosition(0, _lastDisplayLineNum + OPTION_OFFSET_FROM_LASTLINE);
        Console.WriteLine($"++ Up/Down to navigate, Enter to edit a field, Space to save, Esc to quit ++");

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    protected override void PerformSelectAction(int selectedIdx) {
        Logger.Trace($"Editing subject line {selectedIdx} - {_subject.GetClassType()}");
        switch (selectedIdx) {
            case 0:
                // Code line selected
                break;
            case 1:
                // Title line selected
                break;
            case 2:
                // Description line selected
                break;
            case 3:
                // Credits line selected
                break;
            case 4:
                // Lecturer line selected
                break;
            default:
                PerformSubjectTypeSpecificSelectAction(selectedIdx);
                break;
        }
    }

    protected abstract void PerformSubjectTypeSpecificSelectAction(int selectedIdx);
}

public class TestedSubjectDetailsUI : SubjectDetailsUI {
    private TestedSubject _subject;

    public TestedSubjectDetailsUI(TestedSubject subject) : base(subject) {
        _subject = subject;
    }

    protected override void AddSubjectTypeSpecificLines(Subject subject, List<string> lines) {
        TestedSubject testedSubject = (TestedSubject)subject;
        lines.Add($"Exam duration: {testedSubject.ExamDuration}");
    }

    protected override void PerformSubjectTypeSpecificSelectAction(int selectedIdx) {
        switch (selectedIdx) {
            case 5: //Exam duration
                break;
            default:
                //nselectable line! Should never have gotten here!
                Logger.Error("Unselectable line selected - Check how!");
                break;
        }
    }

}

public class ContinuousAssessmentSubjectDetailsUI : SubjectDetailsUI {
    private ContinuousAssessmentSubject _subject;

    private int skipLine = -1;

    public ContinuousAssessmentSubjectDetailsUI(ContinuousAssessmentSubject subject) : base(subject, new List<char>() {'A', 'R'}) {
        _subject = subject;
    }

   protected override void DisplayAvailableOptions() {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        Console.SetCursorPosition(0, _lastDisplayLineNum + OPTION_OFFSET_FROM_LASTLINE);
        Console.WriteLine($"++ 'A' - Add an Assignment, 'R' - Remove an Assignment, Up/Down to navigate, Enter to edit a field, Space to save, Esc to quit ++");

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    protected override void AddSubjectTypeSpecificLines(Subject subject, List<string> lines) {
        ContinuousAssessmentSubject s = (ContinuousAssessmentSubject)subject;
        skipLine = lines.Count;
        lines.Add("Assignments:");
        s.Assignments.ForEach(a => lines.Add($"    {a.Title, -30} (Weight: {a.Weight})"));
    }   

    protected override bool ShouldSkipLine(int selectedIdx) {
        Logger.Trace($"ContinuousAssessmentSubjectDetailsUI: Skip check for line {selectedIdx} - {selectedIdx == skipLine}");
        return selectedIdx == skipLine;
    }

    protected override void PerformSubjectTypeSpecificSelectAction(int selectedIdx) {
        //Edit the selected Assignment line
    }
}
