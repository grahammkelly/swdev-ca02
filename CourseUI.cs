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

public class CourseSelectionUI : UI {
    //The following lists/MUST be in the same order  (line X of the 'courseLines' and line X of the 'courseCodes' 
    // MUST relate to the same course, etc.)
    private List<string> _courseLines = new List<string>();
    private List<string> _courseCodes = new List<string>(); 

    private DataStore _ds;

    public CourseSelectionUI() :
            base("Course", "Select a Course", new List<char> { 'N', 'n', 'D', 'd'},
                    "'N' - New Course, 'D' - Delete selected Course") {
        Logger.Info("CourseSelectionUI: Course Selection UI initialising");
        _ds = DataFactory.GetDatastore();
        foreach (string courseCode in _ds.Courses.Keys) {
            AddCourseToLists(_ds.Courses[courseCode]);
        }
        Logger.Debug($"CourseSelectionUI: Course Selection UI initialised for {_courseLines.Count} courses");
    }

    private void AddCourseToLists(Course course) {
        _courseLines.Add(GetDisplayLine(course));
        _courseCodes.Add(course.Code);
    }

    private string GetDisplayLine(Course course) {
        return $"{course.Code, -10} - {TrimToLength(course.Title, Console.WindowWidth - 15)}";
    }

    private void RemoveCourseFromLists(int selectedIdx) {
        Logger.Debug($"CourseSelectionUI: Before removal - Course lines count: {_courseLines.Count}, and code count: {_courseCodes.Count}");
        _courseLines.RemoveAt(selectedIdx);
        _courseCodes.RemoveAt(selectedIdx);
        Logger.Debug($"CourseSelectionUI: After removal - Course lines count: {_courseLines.Count}, and code count: {_courseCodes.Count}");
    }

    protected override List<string> GetItemsToDisplay() => _courseLines;

    // Handles menu selection. Returns a bool as to whether the course list wss changed or not (whether to reload it!)
    protected override bool HandleUISpecificOption(ConsoleKeyInfo keyPressed, int selectedIdx) {
        Logger.Debug($"CourseSelectionUI: Handling UI Specific keypress {keyPressed.KeyChar} on index {selectedIdx}");
        bool changesMade = false;
        switch (keyPressed.KeyChar) {
            case 'N':   //Fall thru to handle lowercase 'n' as well
            case 'n':
                // Create a new Course and allow the user to edit it's details
                Logger.Debug("CourseSelectionUI: Adding new course");
                Course newCourse = new Course();
                bool escPressed = (new CourseDetailsUI(_ds, newCourse, true).Display());
                if (!escPressed && newCourse.Code != "") {
                    _ds.AddUpdateCourse(newCourse);
                    _ds.Save();
                    AddCourseToLists(newCourse);
                }
                changesMade = true;

                break;
            case 'D':   //Fall thru to handle lowercase 'd' as well
            case 'd':
                // Delete the currently selected course
                Logger.Info($"CourseSelectionUI: Deleting course with code: {_courseCodes[selectedIdx]}");

                //Danger - Not asking for confirmation here!!!!!
                _ds.RemoveCourse(_courseCodes[selectedIdx]);
                _ds.Save();
                RemoveCourseFromLists(selectedIdx);
                changesMade = true;

                break;
            default:

                break;
        }
        return changesMade;
    }

    protected override void PerformSelectAction(int selectedIdx) {
        bool escPressed = false;
        Course c = _ds.Courses[_courseCodes[selectedIdx]];
        Logger.Trace($"CourseSelectionUI: Opening Course details UI for course {c}");
        escPressed = new CourseDetailsUI(_ds, c).Display();
        Logger.Trace($"CourseSelectionUI: Course details UI escPressed={escPressed} - Course state now: {c}");

        if (!escPressed) {
            _ds.AddUpdateCourse(c); //Make sure changes are sent to the u derlying database
            _courseLines[selectedIdx] = GetDisplayLine(_ds.Courses[_courseCodes[selectedIdx]]);
            _ds.Save();
        }
    }
}

public class CourseDetailsUI : UI {
    private class SubjectYr {
        public Subject Subject { get; set; }
        public int Year { get; set; }

        public SubjectYr(Subject subject, int year) {
            Subject = subject;
            Year = year;
        }
    }

    private Course _originalCourse; //Reference to the original course
    private Course _course; //Deep clone of the course we're acting on. Any changes will NOT be reflected in the persistence until explicitly stored 

    private List<string> _displayLines = new List<string>();
    private List<int> _skipIndexes = new List<int>();

    private bool _isNewCourse;

    private int _fieldEditStartPos;

    Dictionary<int, SubjectYr> _subjectByLine = new Dictionary<int, SubjectYr>();

    private DataStore _ds;

    public CourseDetailsUI(DataStore ds, Course course, bool isNewCourse = false) :
            base("Edit Course Details", "Edit Course Details", new List<char> { 'A', 'a', 'R', 'r' }) {
        Logger.Info($"CourseDetailsUI: Course Details UI initialised for course with code: {course.Code}");
        _ds = ds;
        _originalCourse = course;
        _course = course.Clone();
        _isNewCourse = isNewCourse;

        LoadCourseDetailsForDisplay(_course);

        //Need to ensure the ':' is aligned on all displayed lines!
         _fieldEditStartPos = _displayLines[0].IndexOf(':') + 2 + ITEM_PREFIX.Length;
    }

    private void LoadCourseDetailsForDisplay(Course course) {
        _displayLines.Clear();
        _skipIndexes.Clear();
        _subjectByLine.Clear();

        _displayLines.Add(GetDisplayLine("Code", _course.Code));
        _displayLines.Add(GetDisplayLine("Title", _course.Title));
        _displayLines.Add(GetDisplayLine("Description", _course.Description));
        foreach (int yr in _course.SubjectsByYear.Keys) {
            _displayLines.Add($"Year {yr} subjects:");
            _skipIndexes.Add(_displayLines.Count-1); // Skip the line for the year header
            _course.SubjectsByYear[yr].ForEach(subject => {
                _displayLines.Add(SubjectLine(subject));
                _subjectByLine[_displayLines.Count-1] = new SubjectYr(subject, yr) ;
            });
        }
    }

    protected override bool IsAcceptableUISpecificOption(ConsoleKeyInfo key) {
        return base.IsAcceptableUISpecificOption(key) || key.Key == ConsoleKey.Spacebar;
    }

    private string GetDisplayLine(string fieldName, Object contents) {
        return $"{fieldName.PadRight(11)} : {contents.ToString()}";
    }

    private string SubjectLine(Subject subject) => $"    {subject.Code} - {subject.Title}";

    protected override bool ShouldSkipLine(int lineIdx) {
        Logger.Trace($"CourseDetailsUI: Should skip line {lineIdx} (skipLines: [{string.Join(", ", _skipIndexes)}])? {_skipIndexes.Contains(lineIdx)}");
        return _skipIndexes.Contains(lineIdx);
    }
    

    protected override bool HandleUISpecificOption(ConsoleKeyInfo keyPressed, int selectedIdx) {
        Logger.Debug($"CourseDetailsUI: Handling UI Specific keypress {keyPressed.KeyChar} on index {selectedIdx}");
        bool changesMade = false;
        switch (keyPressed.KeyChar) {
            case 'A':   //Fall thru to handle lowercase 'a' as well
            case 'a':
                changesMade = AddSubjectToCourse(GetMenuLineNum());
                DisplayAvailableOptions();  //Redisplay the available options to the user
                if (changesMade) {
                    //Reload the course details (subject may have been in any year!)
                    LoadCourseDetailsForDisplay(_course);
                }
                // Add a subject to the course
                break;
            case 'R':   //Fall thru to handle lowercase 'r' as well
            case 'r':
                //Remove the selected subject from the course
                //First check if we have selected a subject line
                if (selectedIdx > 3) {   //Hard coded, code, title & Description, after that it's subject lines (Not 
                                         // worried about off-by-1 as next line is a skip line always)
                    Logger.Debug($"CourseDetailsUI: Removing subject at index {selectedIdx}");

                    // Now, remove a subject from the course
                    changesMade = RemoveSubject(selectedIdx);
                    if (changesMade) {
                        LoadCourseDetailsForDisplay(_course);
                    }
                } else {
                    Logger.Trace($"CourseDetailsUI: Index {selectedIdx} is not a subject line");
                }
                break;
            default:
                if (keyPressed.Key == ConsoleKey.Spacebar) {
                    Logger.Debug($"CourseDetailsUI: CourseDetailsUI: Save the course details - {_course.ToString()}");
                    _originalCourse.UpdateFrom(_course);
                }
                break;
        }
        return changesMade;
    }

    private bool RemoveSubject(int selectedIdx) {
        //Figure out the year and subject code
        int year = 0;
        string subjectCode = "";
        // Logic to determine the year and subject code based on selectedIdx goes here
        SubjectYr? sy = _subjectByLine[selectedIdx];
        if (sy != null) {
            year = sy.Year;
            subjectCode = sy.Subject.Code;
        }
        _course.RemoveSubjectFromYear(year, subjectCode);

        return true;
    }

    private bool AddSubjectToCourse(int inputEntryLineNum) {
        bool added = false;
        Subject? subject = null;

        Console.SetCursorPosition(0, inputEntryLineNum);
        ClearCurrentLine(); // Clear the current line for input
        Console.WriteLine("Year module should be studied:       Subject Code: ");

        Console.SetCursorPosition(31, inputEntryLineNum); // Move cursor to the input line for the year

        int yr = GetSubjectYear(inputEntryLineNum, 31); //From line above, year should be entered on col 31
        if (yr > 0) {
            subject = GetSubjectToAdd(inputEntryLineNum, 51);   // ...and the subject code on col 51
            Logger.Info($"CourseDetailsUI: Attempting to add subject {(subject?.Code ?? "null")} for year {yr}");
        }
        if (subject != null) {  //No need to check year as subject can only be non-empty if year was valid
            //Check if the subject exists for this year on the course (we will allow the same subject to be added on multiple years but NOT multiple times on the same year!)
            if (_course.SubjectsByYear.ContainsKey(yr) && _course.SubjectsByYear[yr].Contains(subject)) {
                WriteError($"Subject {subject.Code} is already on the list for year {yr}.");
                Logger.Debug($"CourseDetailsUI: Course {_course} already contains subject {subject.Code} already exists for year {yr} on ");
            } else {
                if (!_course.SubjectsByYear.ContainsKey(yr)) {
                    _course.SubjectsByYear[yr] = new List<Subject>();
                }
                _course.SubjectsByYear[yr].Add(subject);
                Logger.Debug($"CourseDetailsUI: Added subject. Course is now - {_course}");
                added = true;
            }
        }
        return added;
    }

    private int GetSubjectYear(int inputEntryLineNum, int dataEntryColumnNum) {
        int yr = 0;
        while (yr == 0) {
            Console.SetCursorPosition(dataEntryColumnNum, inputEntryLineNum);

            Console.CursorVisible = true;
            ConsoleKeyInfo key = Console.ReadKey(false);
            Console.CursorVisible = false;

            switch (key.Key) {
                case ConsoleKey.Escape:
                    yr = -1; // Indicate escape pressed
                    break;
                default:
                    yr = key.KeyChar - '0';
                    if (yr == 0) {
                        WriteError("Year cannot be 0.");
                        yr = 0;
                    } else if (yr > 9) {
                        WriteError("Invalid course year. Must enter a year between 1 and 9 (inclusive).");
                        yr = 0;
                    }
                    break;
            }
        }
        return yr;
    }

    private Subject? GetSubjectToAdd(int subjEntryLine, int dataEntryColumnNum) {
        string? code = null;
        while (code == null) {
            Console.SetCursorPosition(dataEntryColumnNum, subjEntryLine);
            ClearLineNum(subjEntryLine, dataEntryColumnNum);
            
            Console.CursorVisible = true;
            code = Console.ReadLine()?.Trim().ToUpper() ?? "";
            Console.CursorVisible = false;

            if (code != "" && !_ds.Subjects.ContainsKey(code)) {
                WriteError($"Subject {code} does not exist in the database.");
                code = null; // Reset code to prompt again
                ClearLineNum(subjEntryLine, dataEntryColumnNum);   //Clear out the incorrect code!
            }
        }
        return string.IsNullOrEmpty(code.Trim()) ? null : _ds.Subjects[code];  //We know this will always be non-null due to the 'ContainsKey'check above
    }

    protected override bool ExitUI(ConsoleKeyInfo keyPressed) {
        return keyPressed.Key == ConsoleKey.Escape || keyPressed.Key == ConsoleKey.Spacebar;
    }

    protected override void DisplayAvailableOptions() {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        Console.SetCursorPosition(0, _lastDisplayLineNum + OPTION_OFFSET_FROM_LASTLINE);
        Console.WriteLine($"++ 'A' - Add a subject, 'R' - Remove a subject, Up/Down to navigate, Enter to edit a field, Space to save, Esc to quit ++");

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    protected override List<string> GetItemsToDisplay() => _displayLines;

    //If it's an existing Course, we can not select the 'code'. Regardless, we cannot select any subject lines
    protected override bool AllowedToSelect(int selectedIdx) {
        // Left this as is instead of as a single line (`=> selectedIds == 0 && ....` instead of te block).
        // This allows me more easily to reason about it instead of going through convoluted logic tables
        if (selectedIdx == 0) {
            return _isNewCourse;
        }
        return selectedIdx <= 2; //Anything after the Description is not allowed to be editted
    }

    protected override void PerformSelectAction(int selectedIdx) {
        Logger.Trace($"CourseDetailsUI: Editing line {selectedIdx} - [{_displayLines[selectedIdx]}]");

        ClearLineNum(CurrentLineNum, _fieldEditStartPos);
        Console.SetCursorPosition(_fieldEditStartPos, CurrentLineNum);
        string newContents = GetNewFieldContents();

        if ("" != newContents) {
            switch (selectedIdx) {
                case 0:
                    //Make sure the course code is unique
                    if (_ds.Courses.ContainsKey(newContents)) {
                        Logger.Warning($"Course code {newContents} already exists on DB, not allowing");
                        WriteError("Course code already exists. Please enter a unique code.");
                    } else {
                        _course.Code = newContents;
                        _displayLines[selectedIdx] = GetDisplayLine("Code", newContents);
                    }
                    break;
                case 1:
                    _course.Title = newContents;
                    _displayLines[selectedIdx] = GetDisplayLine("Title", newContents);
                    break;
                case 2:
                    _course.Description = newContents;
                    _displayLines[selectedIdx] = GetDisplayLine("Description", newContents);
                    break;
            }
        } else {
            Logger.Debug($"CourseDetailsUI: No new contents entered for line {selectedIdx}. Course unchanged [{_course}]");
        }
    }

    private string GetNewFieldContents() {
        Console.CursorVisible = true;
        string input = Console.ReadLine() ?? "";
        Console.CursorVisible = false;
        return input;
    }
}
