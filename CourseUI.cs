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
    private List<string> _courseLines = new List<string>();
    private List<string> _courseCodes = new List<string>(); //MUST be in the same order as the courseLines (line 1 should corespond to the code for line 1, etc.)

    private DataStore _ds;

    public CourseSelectionUI() : 
            base("Course", "Select a Course", new List<char> { 'A', '2', '3' }, 
                    "'N' - New Course, 'D' - Delete selected Course") {
        Logger.Info("CourseSelectionUI: Course Selection UI initialising");
        _ds = DataFactory.GetDatastore();
        foreach (string courseCode in _ds.Courses.Keys) {
            AddCourseToLists(_ds.Courses[courseCode]);
        }
        Logger.Debug($"CourseSelectionUI: Course Selection UI initialised for {_courseLines.Count} courses");
    }
    

    private void AddCourseToLists(Course course) {
        _courseLines.Add($"{course.Code, -10} - {TrimToLength(course.Title, Console.WindowWidth - 15)}");
        _courseCodes.Add(course.Code);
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
                bool escPressed = (new CourseDetailsUI(newCourse).Display());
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
            AddCourseToLists(_ds.Courses[_courseCodes[selectedIdx]]);
            _ds.Save();
        }
    }
}

public class CourseDetailsUI : UI {
    private Course _course;
    private List<string> _displayLines = new List<string>();
    private List<int> _skipIndexes = new List<int>();

    public CourseDetailsUI(Course course) : 
            base("Edit Course Details", "Edit Course Details", new List<char> { 'A', 'R' }) {
        Logger.Info($"Course Details UI initialised for course with code: {course.Code}");

        _course = course;

        _displayLines.Add($"Code: {_course.Code}");
        _displayLines.Add($"Title: {_course.Title}");
        _displayLines.Add($"Description: {_course.Description}");
        foreach (int yr in _course.SubjectsByYear.Keys) {
            _displayLines.Add($"Subjects for Year {yr}:");
            _skipIndexes.Add(_displayLines.Count-1); // Skip the line for the year header
            _course.SubjectsByYear[yr].ForEach(subject => _displayLines.Add(SubjectLine(subject)));
        }        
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
                // Add a subject to the course
                break;
            case 'R':
                // Remove a subject from the course
                break;
            default:
                break;
        }
    }

    protected override void DisplayAvailableOptions() {
        int currentLine = Console.CursorTop;
        int currentColumn = Console.CursorLeft;

        Console.SetCursorPosition(0, _lastDisplayLineNum + OPTION_OFFSET_FROM_LASTLINE);
        Console.WriteLine($"++ 'A' - Add a subject, 'R' - Remove a subject, Up/Down to navigate, Enter to edit a field, Space to save, Esc to quit ++");

        Console.SetCursorPosition(currentColumn, currentLine);  //Reset cursor position to original location
    }

    protected override List<string> GetItemsToDisplay() {
        return _displayLines;
    }

    protected override void PerformSelectAction(int selectedIdx) {
        throw new NotImplementedException();
    }
}

