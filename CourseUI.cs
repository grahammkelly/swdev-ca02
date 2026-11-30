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
            base("Course", "Select a Course", new List<char> { 'N', 'D'},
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
        _courseLines.RemoveAt(selectedIdx);
        _courseCodes.RemoveAt(selectedIdx);
    }

    protected override List<string> GetItemsToDisplay() => _courseLines;

    // Handles menu selection. Returns a bool as to whether the course list wss changed or not (whether to reload it!)
    protected override void HandleUISpecificOption(ConsoleKeyInfo keyPressed, int selectedIdx) {
        Logger.Debug($"CourseSelectionUI: Handling UI Specific keypress {keyPressed.KeyChar} on index {selectedIdx}");
        switch (keyPressed.KeyChar) {
            case 'N':
                // Create a new Course and allow the user to edit it's details
                Logger.Debug("CourseSelectionUI: Adding new course");
                Course newCourse = new Course("", "", "");
                bool escPressed = (new CourseDetailsUI(newCourse, true).Display());
                if (!escPressed) {
                    _ds.AddUpdateCourse(newCourse);
                    _ds.Save();
                    AddCourseToLists(newCourse);
                }
                break;
            case 'D':
                // Delete the currently selected course
                Logger.Info($"CourseSelectionUI: Deleting course with code: {_courseCodes[selectedIdx]}");

                //Danger - Not asking for confirmation here!!!!!
                RemoveCourseFromLists(selectedIdx);
                _ds.RemoveCourse(_courseCodes[selectedIdx]);
                _ds.Save();

                //TODO - What if we remove the last item in the list? How to handle the selected index afterwards?

                break;
            default:

                break;
        }
    }

    protected override void PerformSelectAction(int selectedIdx) {
        bool escPressed = false;
        Course c = _ds.Courses[_courseCodes[selectedIdx]];
        Logger.Trace($"CourseSelectionUI: Opening Course details UI for course {c}");
        escPressed = new CourseDetailsUI(c).Display();
        Logger.Trace($"CourseSelectionUI: Course details UI escPressed={escPressed} - Course state now: {c}");

        if (!escPressed) {
            _ds.AddUpdateCourse(c); //Make sure changes are sent to the u derlying database
            _courseLines[selectedIdx] = GetDisplayLine(_ds.Courses[_courseCodes[selectedIdx]]);
            _ds.Save();
        }
    }
}

public class CourseDetailsUI : UI {
    private Course _originalCourse; //Reference to the original course
    private Course _course; //Deep clone of the course we're acting on. Any changes will NOT be reflected in the persistence until explicitly stored 

    private List<string> _displayLines = new List<string>();
    private List<int> _skipIndexes = new List<int>();

    private bool _isNewCourse;

    private int _fieldEditStartPos;

    public CourseDetailsUI(Course course, bool isNewCourse = false) :
            base("Edit Course Details", "Edit Course Details", new List<char> { 'A', 'R' }) {
        Logger.Info($"CourseDetailsUI: Course Details UI initialised for course with code: {course.Code}");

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

        _displayLines.Add(GetDisplayLine("Code", _course.Code));
        _displayLines.Add(GetDisplayLine("Title", _course.Title));
        _displayLines.Add(GetDisplayLine("Description", _course.Description));
        foreach (int yr in _course.SubjectsByYear.Keys) {
            _displayLines.Add($"Year {yr} subjects:");
            _skipIndexes.Add(_displayLines.Count-1); // Skip the line for the year header
            _course.SubjectsByYear[yr].ForEach(subject => _displayLines.Add(SubjectLine(subject)));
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
        Logger.Trace($"CourseDetailsUI: Skip check for line {lineIdx} - {_skipIndexes.Contains(lineIdx)} [SkipLines: {string.Join(",", _skipIndexes)} ]");
        return _skipIndexes.Contains(lineIdx);
    }

    protected override void HandleUISpecificOption(ConsoleKeyInfo keyPressed, int selectedIdx) {
        Logger.Debug($"CourseDetailsUI: Handling UI Specific keypress {keyPressed.KeyChar} on index {selectedIdx}");
        switch (keyPressed.KeyChar) {
            case 'A':
                // bool added = AddSubjectToCourse();
                // if (added) {
                //     //Reload the course details (subject may have been in any year!)
                //     LoadCourseDetailsForDisplay(_course);
                // }
                // Add a subject to the course
                break;
            case 'R':
                //Remove the selected subject from the course
                //First check if we have selected a subject line
                if (selectedIdx > 3) {   //Hard coded, code, title & Description, after that it's subject lines (Not 
                                         // worried about off-by-1 as next line is a skip line always)
                    Logger.Debug($"Removing subject at index {selectedIdx}");

                    // Now, remove a subject from the course
                } else {
                    Logger.Trace($"Index {selectedIdx} is not a subject line");
                }
                break;
            default:
                if (keyPressed.Key == ConsoleKey.Spacebar) {
                    Logger.Debug($"CourseDetailsUI: Save the course details - {_course.ToString()}");
                    _originalCourse.UpdateFrom(_course);
                }
                break;
        }
    }

    //Generally hate to commit code that is commented out (that's what source control is for), but in this case 
    // indicating what I will be implementing.
    // private bool AddSubjectToCourse() {
    //     bool added = false;
    //     Subject? subject = null;
    //     int yr = GetSubjectYear(subjEntryLine);
    //     if (yr > 0) {
    //         subject = GetSubjectToAdd(subjEntryLine+1);
    //         Logger.Debug($"Attempting to add subject {(subject?.Code ?? "null")} for year {yr}");
    //     }
    //     if (subject != null) {  //No need to check year as subject can only be non-empty if year was valid
    //         //Check if the subject exists for this year on the course (we will allow the same subject to be added on multiple years but NOT multiple times on the same year!)
    //         if (_course.SubjectsByYear.ContainsKey(yr) && _course.SubjectsByYear[yr].Contains(subject)) {
    //             WriteUIErrorToConsole($"Subject {subject.Code} is already on the list for year {yr}.");
    //         } else {
    //             if (!_course.SubjectsByYear.ContainsKey(yr)) {
    //                 _course.SubjectsByYear[yr] = new List<Subject>();
    //             }
    //             _course.SubjectsByYear[yr].Add(subject);
    //             Logger.Debug($"Added subject. Course is now - {_course}");
    //             added = true;
    //         }
    //     }
    //     return added;
    // }

    // private int GetSubjectYear(int subjEntryLine) {
    //     int yr = 0;
    //     while (yr == 0) {
    //         Console.SetCursorPosition(0, subjEntryLine);
    //         Console.Write("Adding a subject for the course. What year of the course? ");
    //         ConsoleKeyInfo key = Console.ReadKey();
    //         switch (key.Key) {
    //             case ConsoleKey.Escape:
    //                 yr = -1; // Indicate escape pressed
    //                 break;
    //             default:
    //                 yr = key.KeyChar - '0';
    //                 if (yr == 0) {
    //                     WriteError("Year cannot be 0.");
    //                     yr = 0;
    //                 } else if (yr > 9) {
    //                     WriteError("Invalid course year. Must enter a year between 1 and 9 (inclusive).");
    //                     yr = 0;
    //                 }
    //                 break;
    //         }
    //     }
    //     return yr;
    // }

    // private Subject? GetSubjectToAdd(int subjEntryLine) {
    //     string? code = null;
    //     while (code == null) {
    //         Console.SetCursorPosition(0, subjEntryLine);
    //         Console.Write("Enter the subject code: ");
    //         code = Console.ReadLine().ToUpper();
    //         if (code != "" && !_db.Subjects.ContainsKey(code)) {
    //             WriteUIErrorToConsole($"Subject {code} does not exist in the database.");
    //             code = null; // Reset code to prompt again
    //             ClearToEndOfLineFrom(24, subjEntryLine);   //Clear out the incorrect code!
    //         }
    //     }
    //     return string.IsNullOrEmpty(code.Trim()) ? null : _db.Subjects[code];  //We know this will always be non-null due to the 'ContainsKey'check above
    // }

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
                    _course.Code = newContents;
                    _displayLines[selectedIdx] = GetDisplayLine("Code", newContents);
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
