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

## How to run (will be completed as the code is added)
1. **Database:** open `database/OEMS_Database_Script.sql` in SSMS (SQL Server 2019+) and run it. It creates the `OemsDb` database with seed data.
2. **Back end:** set the connection string and JWT key in `backend/.../appsettings.Development.json` (not committed), then `dotnet run`. Swagger opens at `/swagger`.
3. **Front end:** `cd frontend`, `npm install`, `npm start`.

## Seed logins
| Role | Username | Password |
|---|---|---|
| Administrator | admin | Admin@123 |
| Instructor | instructor1, instructor2 | Instr@123 |
| Student | student1 to student6 | Student@123 |

## Team workflow
- Never commit to `main` directly. Work on a branch (`feature/<name>`), open a pull request, get one teammate to review it.
- Write clear commit messages. Commit often.
- No secrets in the repository.
