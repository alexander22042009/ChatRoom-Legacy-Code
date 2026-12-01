# ChatRoom Legacy Code Exam

**Student:** Александър Игнатов, 12Г

Solution of the Software Engineering exam on maintaining legacy code. The
supplied ChatRoom ASP.NET Core application was upgraded to .NET 10 LTS, its
business logic was extracted into a service layer, the service tests were
implemented and room membership management was completed.

The exam instructions are in [docs/05.Working-with-Legacy-Code-Exam.docx](docs/05.Working-with-Legacy-Code-Exam.docx).

## Requirements

- **.NET 10 SDK** (developed and tested with SDK `10.0.401`).
- An IDE that supports .NET 10 (Visual Studio 2026 or JetBrains Rider), or
  only the .NET CLI.
- **SQL Server Express LocalDB** for running the web application. It is
  installed with the Visual Studio "ASP.NET and web development" workload.
  Any other SQL Server instance can be used instead (see below).
- The tests do **not** need SQL Server. They use the Entity Framework Core
  InMemory provider through `ChatRoom.Tests.Common/TestDb.cs`.

## Local database setup

The default connection string is in `ChatRoom.WebApp/appsettings.json`:

```text
Server=(localdb)\mssqllocaldb;Database=ChatRoom;Trusted_Connection=True;MultipleActiveResultSets=true
```

1. Check that LocalDB is available and running:

   ```text
   sqllocaldb info
   sqllocaldb start MSSQLLocalDB
   ```

2. Start the application. The `ChatRoom` database is created automatically
   on the first request (`Database.EnsureCreated()` in `ApplicationDbContext`)
   and is seeded with demonstration users, rooms and messages. No migrations
   have to be applied.

To use a different SQL Server instance, override the connection string
without committing it, for example with user secrets:

```text
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your connection string>" --project ChatRoom.WebApp
```

or with the environment variable `ConnectionStrings__DefaultConnection`.

If the very first request after creating a new database fails with
"Database 'ChatRoom' already exists", refresh the page. Two parallel
requests tried to create the database at the same moment.

## Run and test

Clone the repository and run these commands from the solution directory:

```text
git clone https://github.com/alexander22042009/ChatRoom-Legacy-Code.git
cd ChatRoom-Legacy-Code
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

The application listens on `https://localhost:13369` and
`http://localhost:13370`. In Visual Studio, open `ChatRoom.sln` and run the
`ChatRoom.WebApp` profile.

Demonstration accounts (the username is also the password):

| Username | Password |
| --- | --- |
| guest | guest |
| guest2 | guest2 |
| maria | maria |

## Changes

### Upgrade to .NET 10 LTS

All five projects were retargeted from `net6.0` to `net10.0`, and the NuGet
packages were updated to stable versions compatible with .NET 10.

| Package | Before | After |
| --- | --- | --- |
| Microsoft.EntityFrameworkCore | 6.0.11 | 10.0.15 |
| Microsoft.EntityFrameworkCore.SqlServer | 6.0.11 | 10.0.15 |
| Microsoft.EntityFrameworkCore.InMemory | 7.0.0 | 10.0.15 |
| Microsoft.EntityFrameworkCore.Tools | 6.0.11 | 10.0.15 |
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 6.0.11 | 10.0.15 |
| Microsoft.AspNetCore.Identity.UI | 6.0.11 | 10.0.15 |
| Microsoft.AspNetCore.Diagnostics.EntityFrameworkCore | 6.0.11 | 10.0.15 |
| Microsoft.NET.Test.Sdk | 17.1.0 | 18.12.0 |
| NUnit | 3.13.3 | 4.6.1 |
| NUnit3TestAdapter | 4.2.1 | 6.3.1 |
| NUnit.Analyzers | 3.3.0 | 4.15.0 |
| Moq | 4.18.3 | 4.20.72 |
| coverlet.collector | 3.1.2 | 10.1.1 |

Removed packages:

- `Microsoft.AspNetCore.Identity` 2.2.0: an obsolete ASP.NET Core 2.2
  package. The Identity types come from
  `Microsoft.AspNetCore.Identity.EntityFrameworkCore`.
- `Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation`: obsolete in .NET 10
  and not used by the application.
- `Microsoft.VisualStudio.Web.CodeGeneration.Design`: only needed for Visual
  Studio scaffolding, and it brought in `NuGet.Packaging` 6.12.1, which has a
  known vulnerability.

Code adapted for the upgrade:

- Removed an unused `Microsoft.AspNetCore.Razor.Language.Intermediate` using
  from the Register page. It is no longer available after the package cleanup.
- `UnitTestsBase` disposes its `DbContext` in a `[TearDown]` method, which
  NUnit.Analyzers 4 requires (rule NUnit1032).

No configuration changes are needed after the upgrade.

### Refactoring

- **Service layer:** the controllers no longer use `ApplicationDbContext`.
  They depend only on `IChatService`, `IHomeService`, `IMessageService` and
  `IUserService`, which are registered in dependency injection in
  `Program.cs`. Request handling, model validation, authorization checks and
  HTTP responses stay in the controllers.
- **Service models:** the view and form models were moved to
  `ChatRoom.Services/Models` (`ChatRoom`, `Message` and `Home` namespaces).
  The user selection pages receive a small `UserModel` (id and username)
  instead of the `ChatUser` entity.
- **Asynchronous database access:** every database operation uses the EF Core
  async APIs (`ToListAsync`, `FirstOrDefaultAsync`, `AnyAsync`, `FindAsync`,
  `SaveChangesAsync`), and the calls are awaited up to the controller actions.
- Chat room details are loaded with a split query, which removes the EF Core
  warning about loading several collections in one query.

### Room membership management

- The owner of a room can add users who are not members yet (**Add**) and
  remove members (**Remove**, with a new `RemoveUser` view). After a change
  the room page is shown with the updated member list.
- The rules are enforced on the server in `UserService`: the room and the
  selected user must exist, only the owner can manage members, a user cannot
  be added twice, and the owner cannot be removed from their own room.
- Invalid requests do not change membership data. A missing room or user
  returns 404, a non-owner gets 401, and other invalid changes return 400.
- Only members of a room can post messages in it.

### Tests

`ChatRoom.Tests` contains 24 NUnit tests. They inherit from `UnitTestsBase`,
use an isolated `TestDb` per test and await the service calls:

- `ChatServiceTests`: room details, creation, deletion, editing, room lookup
  and the existence, ownership and membership checks.
- `HomeServiceTests`: the rooms of a user, including a user without rooms.
- `MessageServiceTests`: message creation.
- `UserServiceTests`: users available to add or remove, successful addition
  and removal, duplicate additions, invalid room or user, removing the owner
  and non-owners trying to manage another user's room.

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The starter repository is
<https://github.com/Nik-Sun/ChatRoom-Legacy-Code-Exam> and the original
ChatRoom project is at <https://github.com/SoftUni/ChatRoom>. Existing
third-party license files are retained in `ChatRoom.WebApp/wwwroot/lib`.
