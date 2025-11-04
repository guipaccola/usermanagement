# UserManagement API — Final Project (Coursera)

This repository is the final project for the Coursera course:
Back-End Development with .NET — Peer-graded Assignment Project: Building a Simple API with Copilot  
Course link: https://www.coursera.org/learn/back-end-development-with-dotnet

Summary
- Small minimal API built with .NET 8 / C# 12 that demonstrates CRUD operations for a simple in-memory user store.
- Includes middleware examples (authorization, global error handling, security headers, rate limiting), basic validation, and Swagger/OpenAPI documentation.
- Intended for peer grading. See the "Submission checklist" section below.

Important notes for reviewers
- This is an exercise project — the in-memory `List<User>` is used instead of a database on purpose.
- The API uses a simple authorization middleware for the exercise:
  - Header required: `Authorization: Bearer my-secret-token`
  - This is a demonstration only — replace with proper authentication for production.

Project structure
- `Program.cs` — main minimal API with endpoints, middleware and comments for evaluation.
- `UserManagement.http` — example HTTP requests for local testing (use VS Code REST client, Thunder Client, Postman, etc).
- `Properties/launchSettings.json` — contains application URLs/ports used when running the app from Visual Studio.
- `UserManagement.csproj` — project file (targets net8.0).

Requirements (used in this project)
- .NET SDK 8.x
- Visual Studio 2022 (recommended) or `dotnet` CLI
- Swashbuckle.AspNetCore (already included) for Swagger UI

How to run locally (Visual Studio)
1. Open the solution in Visual Studio 2022.
2. Ensure the startup profile / application URL in `Properties\launchSettings.json` is the one you want to use.
3. Build and run the project (F5 or __Debug > Start Debugging__).
4. Open Swagger UI (when running in Development): `https://localhost:<port>/swagger` or `http://localhost:<port>/swagger` depending on your profile.

How to run locally (dotnet CLI)
1. From project folder:
2. Note the listening URL printed in the console (or check `Properties/launchSettings.json`).

Swagger / Authorization
- Open Swagger UI and click the "Authorize" button.
- Paste the token including the `Bearer ` prefix:
- After authorization, Swagger UI will include the header in requests.

Testing with the provided HTTP file
- `UserManagement.http` contains example requests. Update the `{{UserManagement_HostAddress}}` variable if your port differs.
- Example request headers: (Use `Accept` for GET, `Content-Type` for POST/PUT bodies, and always include the `Authorization` header.)

Sample endpoints
- GET /users — list users (supports `page` and `pageSize`)
- GET /users/{id} — get by id
- POST /users — create user (JSON body: `name`, `email`)
- PUT /users/{id} — update user
- DELETE /users/{id} — delete user
- GET /users/search?name={name} — search existence by name

Testing notes
- The app includes rate limiting (5 requests per 10 seconds with a small queue). Excess requests return HTTP 429.
- HTTPS redirection is commented out in `Program.cs` for easier local testing. Re-enable for production.

Submission checklist (map to grading rubric)
- [x] GitHub repository created and public (5 pts)
- [x] CRUD endpoints implemented: GET, POST, PUT, DELETE (5 pts)
- [x] Copilot used during development and debugging (documented below) (5 pts)
- [x] Input validation in endpoints (email validation + required checks) (5 pts)
- [x] Middleware implemented: authorization, logging, global exception handler, rate limiting (5 pts)

Note about Copilot usage
- Copilot assisted in writing and debugging code, adding middleware examples, and creating Swagger/OpenAPI configuration.