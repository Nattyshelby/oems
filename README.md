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

## Team workflow
- Never commit to `main` directly. Work on a branch (`feature/<name>`), open a pull request, get one teammate to review it.
- Write clear commit messages. Commit often.
- No secrets in the repository.
