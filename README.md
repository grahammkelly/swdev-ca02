# Lecture Management System

This repository contains the code for the Software Development second continuous assessment project.

Generally (excepting test code) the code will follow Uncle Bob's 'Clean Code' principles. This includes;

- Writing clear and readable code.
- Using meaningful names for methods and classes (variables too, but less critically).
- Keeping functions and methods small and focused on a single task (_note_ I'm not as excessive as Bob on method length,
but I do aim for clarity and maintainability).
- Avoiding deep nesting (no more than 2 levels deep [e.g., loops within loops, etc.]).
- Reducing the need for excessive comments by making the code self-explanatory (a clear method name, or a method doing
a single thing, should not need a comment except where a specific implementation detail, or a decision that could have
gone either way,requires explanation.)

## Methods

The software was;
* written on Mac (M1 Max, OS: Tahoe v26.6.2)
* compiled and run against Microsoft .NET SDK 10.0.403
* generated within [Visual Studio Code](https://code.visualstudio.com/) 1.145.0 (Editor) and
[JetBrains Rider](https://www.jetbrains.com/rider/) 2026.2.4.1 (IDE)

# System requirements

The requirements are covered in detail in the included [`Brief.pdf`](./Brief.pdf)

In summary;

- design and implement a **C# Lecture Management System**
    - design and implement an appropriate class hierarchy to represent different types of lecture subjects
        - solution must demonstrate your understanding of object-oriented programming and the C# functionality
    - system should allow users to add, view, list, edit and delete lecture subjects

- The system must allow users to perform the following operations:
    - **Add**: Create a new lecture subject.
    - **View**: Display the details of a selected lecture subject.
    - **List**: Display all lecture subjects stored in the system.
    - **Edit**: Modify the details of an existing lecture subject.
    - **Delete**: Remove a lecture subject from the system.

## Assessment requirements

The solution must demonstrate:

- Inheritance between classes.
- Appropriate use of constructors.
- Method overriding, using virtual and override where appropriate.
- Appropriate use of fields, properties and methods.
- The use of at least one static field, property or method.
- The solution must save lecture subject information to a file so that the data is not lost when the application closes.
    - Saving lecture subject data to a file.
    - Loading saved data when the application starts.
    - Retaining changes made when subjects are added, edited or deleted.
    - Handling situations where the data file does not yet exist.
- The system should validate user input and handle common errors appropriately;
    - Preventing duplicate subject codes.
    - Handling invalid menu selections.
    - Ensuring that required fields are entered.
    - Validating numeric values e.g. lecture hours.
    - Handling attempts to view, edit or delete a subject that does not exist.
    - Handling missing or invalid data files.

## Meeting the requirements

Demonstration of programming concepts;

- Inheritance is demonstrated in the (very contrived) class hierarchy for lecture subjects, where there is a
`ContinuousAssessmentSubject` and a `TestedSubject` that both inherit from a common base `Subject` class.
    - Also demonstrated in the class hierarch of the User interfaces. Generic UI logic is in the `UI` base class,
    with menus, and the selectable courses and subjects UIs ()and the edit UIs) inheriting from that.
- Methods overrides are demonstrated in the `Database` interface and derived `FileBasedInMemoryDatabase` class (and
child of _that_, the `TestDatabase` class which overrides the 'Save' method to ensure test DBs cannot save their data).
- Static fields and methods are demonstrated in the `DataFactory` and `DatastoreFactory` classes, which both use static
members to simulate a Singleton pattern. I also used static methods in helper classes in conversion between the DAO
and display data models

Demonstration of meeting the usage requirements (must save data, must validate input, etc.) should be evident in usage
of the application itself.

# Project Overview

## Software requirements

* .NET SDK 10.0+

## Building

To build the project, navigate to the project directory in your terminal and run:

```bash
$ dotnet build
```

## Running

To run the project, navigate to the project directory in your terminal and run:

```bash
$ dotnet run
```

### Running tests

The tests are triggered from the `Tests.cs` file. To run the tests, navigate to the project directory in your terminal

and run:

```bash
$ dotnet run Tests.cs
```

## Usage of the application

_Some default data is created on startup, which can be used to explore the application's features and test its
functionality. **If you do not want this, remove the `PrepopulateDatabase` call from the application's startup code.**_

Navigation on each screen is through standard keys such as arrow keys for movement, Enter for selection, and Esc for
going back/cancelling. Some screens (`UI`s) may have additional specific key bindings, which will be indicated on the
screen itself.

All screens follow a consistent layout and navigation pattern to ensure a smooth user experience.

- Error messages for the user are presented at the bottom of the screen
- Available options are shown to the user _near_ the bottom of the screen (above the error messages).

The `Enter` key is used for selection and to enter edit mode on _Detail_ screens (screens that display detailed
information about a specific item). The 'Enter' action differs depending upon the context, but _should_ be the expected
behaviour (on a menu or item sleection screen, should select the highlighted item and progress to another screen, on a
detail screen, should allow the user to edit the selected field, etc.)

For some items (such as subjects for a course, assignments against a subject), there will be additional key bindings to
allow other actions. These should be described on the 'Available options' part ofg the screen.

The `Escape` key is used to go abandon an action (move back to a previous UI or abandon changes without saving).

For some screens, where edit mode is available, the `Space` key is used to store the current changes. Screens/UIs where
this is applicable will show the 'spece' key as an option.

Data changes are stored immediately AND on normal exit of the application (i.e. when you do NOT forcefully terminate
it). _This may become time consuming if a lot of data is being persisted but ius a consequence of the custom data
persistence method implemented.

### Potential immprovements

Some shortcuts were taken to meet the Assignment deadline.

- **Data persistence** - This is implemented in a custom manner. _This was part of the aim of the CA_, but much better
to use a standard persistence framework or database system. This _will_ lead to inefficiences if a large amount of data
is being persisted.
- **UI class hierarchy** - The '...DetailUI' classes have a lot of common funcitonality. TODO - Refactored into a base
class and only override or implement specific logic for the type being edited in the derived classes.
- **Logging** - The logging system is a kludge. MUCH better to use a standard logging system. TODO - Investigate using a proper
logging framework for .NET. There seems to be a Logging extension for .NET but I did not have time to investigate it
fully.
- **User input** - User input is handled through `Console.ReadLine()`. This means that I cannot pre-seed field contents
in input fields, and 'Esc' cannot be used to cancel input mid-entry. TODO - invesigate a better framework for handling
user input in console applications.
- **Input validation** - Input validation is made to check for duplicate codes, but no validation is made on cosmetic 
aspects (field length, etc.). I omitted this to focus on the core functionality required for the assignment, but should
really be addressed.
- **General cleanup** - A lot of code was added where I needed it, not in a logical manner to maintain. TODO - Refactor
the methods in _almost all_ code files into a _story_ (logical sequence of operations and responsibilities).
    - I tried to keep the code clean when writing/committing it, but it needs a deep read and further cleanup to ensure
    maintainability and logical structure.


# License

This project is licensed under the GNU General Public License v3.0 - see the LICENSE file for details.
