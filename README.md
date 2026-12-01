# ChatRoom Legacy Code Exam

Starter project for a Software Engineering exam on maintaining legacy code.
The source is taken from the supplied SoftUni exam skeleton. This repository
contains the starting point, not a completed solution.

Read the [exam instructions](docs/05.Working-with-Legacy-Code-Exam.docx).

## Get your own working copy

1. Fork [this repository](https://github.com/Nik-Sun/ChatRoom-Legacy-Code-Exam)
   to your GitHub account.
2. Clone your fork to your computer and open `ChatRoom.sln`.
3. Keep your changes in your own repository and submit its GitHub URL.

## Starting point and environment

- The five projects currently target **.NET 6**. Upgrading all of them to
  **.NET 10 LTS** is part of the exam and has not been done for you.
- Install the .NET 10 SDK and an IDE that supports it, or use the .NET CLI.
- The web application uses SQL Server. Its default connection string targets
  SQL Server Express LocalDB on Windows; configure a local SQL Server instance
  if you use a different environment.
- Tests have an Entity Framework Core InMemory setup in
  `ChatRoom.Tests.Common`. They must not require a running SQL Server instance.
- Service interfaces, service implementations and test bodies are incomplete.
  Some service files refer to model namespaces that are not yet present.
  Completing the model organization, project references and namespaces is
  part of extracting the service layer.
- The initial Entity Framework Core package versions are inconsistent between
  projects. Align compatible versions during the upgrade.
- Make database operations asynchronous where appropriate and complete the
  room-owner functionality for adding and removing members.

After completing the required upgrade and project changes, verify from the
solution directory:

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

Use the development URL printed by the application. The supplied launch
profile uses `https://localhost:13369` and `http://localhost:13370`.

## Application overview

ChatRoom provides registration, login, chat rooms, room membership and messages.
The existing controllers contain database operations and business logic that
must be extracted into services. The exam also requires completing room-owner
actions for adding and removing members.

The supplied seed contains these demonstration accounts, with the username
also used as the password:

| Username | Password |
| --- | --- |
| guest | guest |
| guest2 | guest2 |
| maria | maria |

## Submission

Submit the URL of your own GitHub repository containing the complete solution,
implemented tests and updated README. Include your name and class, required
SDK version, local database setup, run/test instructions and a short description
of your changes in the README. Ensure the teacher can access the repository.

Do not commit build outputs, IDE caches, database files or personal credentials.
Passing empty test methods does not meet the testing requirement.

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The original ChatRoom project
is at <https://github.com/SoftUni/ChatRoom>. Existing third-party license files
are retained in `ChatRoom.WebApp/wwwroot/lib`.
