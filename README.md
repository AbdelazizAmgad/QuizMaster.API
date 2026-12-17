# QuizMaster API

QuizMaster is a university project for creating and taking timed quizzes. I developed both the ASP.NET Core backend and the Android app in Kotlin. This repository contains the backend.

- **Admin** manages user roles and account status.
- **Instructor** creates courses, schedules quizzes, and views results.
- **Student** joins courses with a code, takes quizzes, and views scores.

## Tech stack

- ASP.NET Core Web API and .NET 10
- Entity Framework Core and SQL Server
- ASP.NET Core Identity and JWT authentication
- OpenAPI and Scalar
- Kotlin for the Android app

## Run the backend locally

You need the **.NET 10 SDK** and a **SQL Server** instance. Run the commands from the repository root.

### 1. Start SQL Server

Use an existing SQL Server instance, or start one with Docker:

```sh
docker run --name quizmaster-sql -e ACCEPT_EULA=Y -e MSSQL_PID=Developer -e "MSSQL_SA_PASSWORD=LocalQuizSql2026#" -p 127.0.0.1:1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
```

Run `docker logs quizmaster-sql` and wait until SQL Server reports that it is ready for client connections.

### 2. Set local configuration

The following values are examples for local development. Use your SQL Server credentials, choose an admin password, and set a random JWT signing key of at least 32 bytes.

```sh
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=QuizMaster;User Id=sa;Password=LocalQuizSql2026#;Encrypt=True;TrustServerCertificate=True" --project QuizMaster.API
dotnet user-secrets set "Jwt:Key" "Replace-this-example-with-your-own-local-signing-key" --project QuizMaster.API
dotnet user-secrets set "AdminAccount:Email" "admin@quizmaster.test" --project QuizMaster.API
dotnet user-secrets set "AdminAccount:Password" "LocalQuizAdmin2026#" --project QuizMaster.API
```

### 3. Apply migrations and run the API

If `dotnet-ef` is not installed, install it first:

```sh
dotnet tool install --global dotnet-ef --version 10.0.16
```

```sh
dotnet ef database update --project QuizMaster.API -- --environment Development
dotnet run --project QuizMaster.API --launch-profile http
```

Open [Scalar](http://localhost:5281/scalar/v1) to try the API. On startup, the backend seeds the roles and creates the configured admin account if it does not already exist.

## Connect the Kotlin app

- Use `http://10.0.2.2:5281/` as the API base URL in the Android Studio Emulator. `10.0.2.2` points to the computer running the emulator.
- Add the `INTERNET` permission to the Android app. If Android blocks local HTTP, allow it in the debug build and use HTTPS for release.
- Attach the login token as `Authorization: Bearer <token>` on protected requests.
- After an admin changes a user's role, sign in again to get a token with the new role.

## Demo flow

1. Register two users using `POST /api/auth/register`. New users start with the `Student` role.
2. Sign in as the seeded admin. Use `GET /api/auth/users` to find one user, then call `PUT /api/auth/users/{id}/role` with `{"newRole":"Instructor"}`. Sign in again as that user.
3. As the instructor, create a course and save its join code. Create a quiz with a time window that includes the current time, and add at least one question.
4. As the student, join the course using its code. Start the quiz, save an answer, and submit the attempt to see the score.
5. Switch back to the instructor and open the quiz results to see the class report. In Scalar, update the bearer token each time you switch accounts.
