# StreamGuard – Real-Time Live-Stream Chat Moderation Platform

## 1. Project Overview

StreamGuard is a C#-based real-time live-stream chat moderation application developed to monitor and moderate chat messages across multiple live streams.

The system applies moderation rules to identify inappropriate messages, controls viewer activity, detects repeat offenders, and escalates suspicious messages for human moderator review.

It also provides stream health analytics, concurrent message processing, database integration, and automated testing.

## 2. Technologies Used

| Technology | Purpose |
|---|---|
| C# | Application development |
| .NET 10 | Application framework |
| Microsoft SQL Server | Database management |
| ADO.NET | Database connectivity |
| NUnit | Unit testing |
| Moq | Mocking dependencies in tests |
| Tasks and async/await | Asynchronous processing |
| System.Threading.Channels | Producer-consumer processing |
| Visual Studio 2026 | Development environment |
| Git and GitHub | Version control |

## 3. Project Features

- Real-time chat message moderation.
- Keyword-based moderation using KeywordRule.
- Rate-limit-based moderation using RateLimitRule.
- Automatic hiding of inappropriate messages.
- Escalation of messages to human moderators.
- Viewer banning and ban removal.
- Repeat offender detection and automated ban sweep.
- Stream health monitoring and analytics.
- Concurrent message processing using bounded channels.
- Producer-consumer architecture.
- Escalation fan-out to moderator queues and streamer events.
- SQL Server database integration.
- Live console dashboard.
- NUnit unit testing and performance testing.

## 4. Project Structure

```text
StreamGuide/
│
├── StreamGuide/
│   │
│   ├── Dao/
│   │   ├── IStreamGuardDao.cs
│   │   ├── IStreamGuardService.cs
│   │   ├── StreamGuardDatabaseService.cs
│   │   └── StreamGuardServiceImpl.cs
│   │
│   ├── Entity/
│   │   ├── BannedTerm.cs
│   │   ├── ChatMessage.cs
│   │   ├── ModerationAction.cs
│   │   ├── Stream.cs
│   │   ├── Streamer.cs
│   │   └── Viewer.cs
│   │
│   ├── Exceptions/
│   │   ├── StreamNotLiveException.cs
│   │   └── ViewerBannedException.cs
│   │
│   ├── Main/
│   │   └── MainModule.cs
│   │
│   ├── Rules/
│   │   ├── KeywordRule.cs
│   │   ├── ModerationRule.cs
│   │   └── RateLimitRule.cs
│   │
│   ├── Services/
│   │   ├── ChatMessageConsumer.cs
│   │   ├── ChatMessageProducer.cs
│   │   ├── ChatSimulation.cs
│   │   ├── EscalationFanOut.cs
│   │   ├── RepeatOffenderSweep.cs
│   │   ├── StreamAnalytics.cs
│   │   └── StreamHealthAggregator.cs
│   │
│   ├── Tests/
│   │   └── DatabaseServiceTest.cs
│   │
│   ├── Util/
│   │   ├── DBConnection.cs
│   │   └── PropertyUtil.cs
│   │
│   ├── appsettings.json
│   ├── Program.cs
│   └── StreamGuide.csproj
│
├── StreamGuide.NUnitTests/
│   ├── UnitTest1.cs
│   └── StreamGuide.NUnitTests.csproj
│
└── README.md
```

## 5. Architecture Overview

The application follows a layered architecture.

### Entity Layer
Contains the domain models used throughout the application, including Stream, Streamer, Viewer, ChatMessage, ModerationAction, and BannedTerm.

### DAO Layer
Contains the service interfaces and implementations responsible for moderation operations and SQL Server database access.

### Rules Layer
Contains the moderation rule hierarchy. KeywordRule and RateLimitRule implement moderation logic through the common ModerationRule abstraction.

### Services Layer
Handles message production and consumption, chat simulation, escalation fan-out, repeat offender detection, and stream analytics.

### Exceptions Layer
Contains custom exceptions for invalid stream activity and banned viewer operations.

### Main Layer
Contains MainModule, which handles the console menu and application interaction.

### Util Layer
Contains DBConnection and PropertyUtil for database connection management and configuration access.

### Tests
Contains database integration test execution.

### NUnit Test Project
Contains automated unit and performance tests for the application's business logic.

## 6. Database Configuration

The application uses Microsoft SQL Server.

**Database name:** StreamGuide

**Authentication:** Windows Integrated Authentication

The connection string is configured in `appsettings.json`.

Example connection string:

```text
Server=localhost;Database=StreamGuide;Integrated Security=True;TrustServerCertificate=True;
```

### Database Tables

The database contains the following tables:

- Streamer
- Viewer
- StreamTable
- ChatMessage
- ModerationAction
- BannedTerm
- ViewerBan

Before running the application:

1. Install and start Microsoft SQL Server.
2. Create the StreamGuide database.
3. Create the required tables and relationships.
4. Insert the required sample data.
5. Configure the connection string in appsettings.json.
6. Ensure the Windows account has permission to access the database.

## 7. Prerequisites

- .NET 10 SDK
- Microsoft SQL Server
- Visual Studio 2026
- Required NuGet packages
- NUnit test dependencies

## 8. Running the Application

Open a terminal in the solution root directory:

```powershell
cd "D:\HEXAWARE TRAINING\C#\StreamGuide"
```

Restore the dependencies:

```powershell
dotnet restore
```

Build the application:

```powershell
dotnet build .\StreamGuide\StreamGuide.csproj
```

Run the application:

```powershell
dotnet run --project .\StreamGuide\StreamGuide.csproj
```

The application connects to SQL Server, executes its configured simulations and tests, and displays the StreamGuard main menu.

## 9. Running NUnit Tests

Run the automated test project from the solution root:

```powershell
dotnet test .\StreamGuide.NUnitTests\StreamGuide.NUnitTests.csproj
```

The NUnit test suite covers moderation rules, service methods, exception handling, database-related behavior, and performance requirements.

## 10. Performance Testing

The performance testing simulates multiple live streams and concurrent message processing.

The test configuration includes:

- 50 live streams.
- 10 consumer workers.
- Multiple messages from each stream.
- Bounded-channel producer-consumer processing.
- End-to-end latency measurement.

### Sample Performance Results

| Metric | Result |
|---|---:|
| Total Streams | 50 |
| Consumer Workers | 10 |
| Total Messages | 1,639 |
| Messages Per Second | 287.40 |
| Average End-to-End Latency | 0.71 ms |
| Maximum End-to-End Latency | 14.17 ms |
| Messages Below 1 Second | 1,639 |
| Messages Above 1 Second | 0 |

All messages in this recorded run were processed within the one-second latency requirement.

## 11. Console Application Menu

The application provides the following menu options:

1. View Live Dashboard
2. Resolve Escalated Message
3. Verify Viewer Ban
4. Exit
5. Lift Viewer Ban

### Live Dashboard

Displays stream-wise message counts, message rates, hide rates, latest escalations, and moderation action statistics.

### Resolve Escalated Message

Allows a moderator to review an escalated message and choose an appropriate action.

### Verify Viewer Ban

Checks whether a viewer is currently banned from a specified stream.

### Lift Viewer Ban

Removes an active viewer ban from the database.

## 12. Testing and Validation

The project includes:

- NUnit unit tests.
- Parameterized tests for validation and moderation thresholds.
- Exception type and message validation.
- Mock-based DAO testing.
- Database integration tests.
- Performance and latency testing.
- Console menu integration testing.

The database integration workflow verifies stream creation, message posting, message scoring, message hiding, stream termination, viewer banning, ban validation, ban removal, and message escalation.

## 13. Screenshots

The following screenshots can be included as project evidence:

1. SQL Server connection success.
2. Concurrent performance test results.
3. Repeat offender sweep.
4. Escalation fan-out.
5. Database integration test results.
6. Live dashboard.
7. Moderator escalation and ban action.
8. Viewer ban verification.
9. Successful ban removal.
10. NUnit test execution results.

## 14. Conclusion

StreamGuard demonstrates the implementation of a real-time chat moderation platform using C#, .NET, SQL Server, object-oriented programming, asynchronous processing, concurrency, and automated testing.

The application combines moderation rules, database operations, stream analytics, repeat offender detection, and human moderator escalation to provide a complete live-stream moderation workflow.