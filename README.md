# Online Examination Management System (OEMS)

Event-Driven Programming course project, Department of Software Engineering, Haramaya University.

| Layer | Technology |
|---|---|
| Back end | ASP.NET Core Web API (C#), Entity Framework Core, Swagger |
| Front end | React |
| Database | SQL Server |
| Design | Figma: https://www.figma.com/design/rshGjmQgicmlpvQsIPpTxA |

## Team
Natnael Abera (0842/15), Osama Dawud (0861/15), Obsa Alemayehu (1779/15), Surafel Mekonen (0967/15), Ramadan Yusuf (0872/15), Yohannes Getaneh (1072/15)

## Repository layout
```
backend/    ASP.NET Core Web API
frontend/   React application
database/   OEMS_Database_Script.sql (schema + seed data)
docs/       Mini SRS, schema and data dictionary, UI design guide
```

## How to run
1. **Database:** open `database/OEMS_Database_Script.sql` in SSMS or Visual Studio (SQL Server 2019+ or LocalDB) and run it. It creates the `OemsDb` database with seed data.
2. **Back end** (.NET 10 SDK, Visual Studio):
   - Copy `backend/Oems/Oems.Api/appsettings.Example.json` to `appsettings.Development.json` (same folder, not committed). Set `Jwt:Key` to any text of at least 32 characters, and change the connection string if you do not use `(localdb)\MSSQLLocalDB`.
   - Open `backend/Oems/Oems.slnx`, run `Oems.Api` (Ctrl+F5) and open `https://localhost:7227/swagger`.
3. **Front end** (Node 20 or newer):
   - `cd frontend`, then `npm install`, then `npm run dev`. It opens on `http://localhost:5173`.
   - If the API runs on another address, copy `frontend/.env.example` to `frontend/.env.local` and change `VITE_API_URL`.
   - The first time, open `https://localhost:7227/swagger` once in the browser and accept the development certificate, otherwise the browser blocks calls from the React app.

## Seed logins
| Role | Username | Password |
|---|---|---|
| Administrator | admin | Admin@123 |
| Instructor | instructor1, instructor2 | Instr@123 |
| Student | student1 to student6 | Student@123 |

## Testing the login and user administration

Start the database, the API (Ctrl+F5 on `Oems.Api`) and the front end (`npm run dev` in `frontend`). Test results are recorded in `docs/TEST_RESULTS.md`.

**Login (US-01, US-10, US-17)** in the React app at `http://localhost:5173`
- `student1` / `Student@123` opens "My exams". `instructor1` / `Instr@123` opens the instructor "My exams". `admin` / `Admin@123` opens "User accounts".
- A wrong password shows the red "Sign-in failed" box. Empty fields show "Enter your username." and "Enter your password.".
- While signed in as a student, open `http://localhost:5173/instructor/exams`: the "You do not have access to this page" screen appears.
- Sign out returns to the login page; refreshing a signed-in page keeps the session.

**Login and current user in Swagger** (`https://localhost:7227/swagger`)
1. `POST /api/auth/login` with `{"username":"student1","password":"Student@123"}` returns 200 and a token. A wrong password returns 401, an empty username returns 400.
2. Copy the token, click **Authorize**, paste it, then `GET /api/auth/me` returns the user (401 without a token).
3. In SQL Server Object Explorer, view the data of `dbo.ActivityLog`: each successful login adds a `Login` row.

**User administration (US-18, US-19)**: log in to Swagger as `admin`, click **Authorize**, then:
1. `GET /api/users` returns 200 with the 9 seed users.
2. `POST /api/users` with `{"username":"student7","userCode":"0001/15","fullName":"Test Student","email":"s7@student.haramaya.edu.et","password":"Student@123","role":"Student"}` returns 201. Sending it again returns 409 listing what is already taken.
3. `PUT /api/users/{id}/role` with `{"role":"Instructor"}` returns 200.
4. `PUT /api/users/{id}/deactivate`, then log in as `student7`: 403 "This account has been deactivated."
5. `PUT /api/users/1/deactivate` as the administrator returns 409 "You cannot deactivate your own account."
6. Log in as `student1`, authorize with that token and call `GET /api/users`: 403.
7. `ActivityLog` now has `AccountCreated`, `RoleChanged` and `AccountDeactivated` rows.

In the React app, the same actions are available under **User accounts** (search, filter, Register user, Edit, Deactivate and Reactivate).

## Team workflow
- Never commit to `main` directly. Work on a branch (`feature/<name>`), open a pull request, get one teammate to review it.
- Write clear commit messages. Commit often.
- No secrets in the repository.
