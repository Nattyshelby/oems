# Test results

One row per user story, filled in by the story's owner. A story is **Pass** only when every acceptance criterion in the SRS has been tried in the running system (screen, API and database) and worked. Record failures too: write what failed and link the fix.

Status values: `Not tested`, `Partly tested`, `Pass`, `Fail`.

## Summary

| Story | Title | Workstream | Owner | Status | Last tested |
|---|---|---|---|---|---|
| US-01 | Student Login | 1 | Natnael Abera | Pass | 27 Dec 2026 |
| US-02 | View Available Examinations | 4 | Obsa Alemayehu | Not tested |  |
| US-03 | Participate in an Online Examination | 4 | Obsa Alemayehu | Not tested |  |
| US-04 | Automatic Answer Saving | 4 | Obsa Alemayehu | Not tested |  |
| US-05 | Monitor Examination Countdown | 4 | Obsa Alemayehu | Not tested |  |
| US-06 | Examination Focus-Loss Monitoring | 6 | Osama Dawud | Not tested |  |
| US-07 | Manual Examination Submission | 5 | Surafel Mekonen | Not tested |  |
| US-08 | Automatic Examination Submission | 5 | Surafel Mekonen | Not tested |  |
| US-09 | View Examination Results | 5 | Surafel Mekonen | Not tested |  |
| US-10 | Instructor Login | 1 | Natnael Abera | Pass | 27 Dec 2026 |
| US-11 | Create and Configure Examinations | 2 | Ramadan Yusuf | Not tested |  |
| US-12 | Manage Examination Questions | 3 | Yohannes Getaneh | Not tested |  |
| US-13 | Schedule and Assign Examinations | 2 | Ramadan Yusuf | Not tested |  |
| US-14 | Monitor Examination Activities | 6 | Osama Dawud | Not tested |  |
| US-15 | View and Generate Examination Reports | 6 | Osama Dawud | Not tested |  |
| US-16 | Automatic Grading | 5 | Surafel Mekonen | Not tested |  |
| US-17 | Administrator Login | 1 | Natnael Abera | Pass | 27 Dec 2026 |
| US-18 | Manage User Accounts | 1 | Natnael Abera | Partly tested (API passed, screens not yet tested) | 29 Dec 2026 |
| US-19 | Manage User Roles and Permissions | 1 | Natnael Abera | Partly tested (API passed, screens not yet tested) | 29 Dec 2026 |
| US-20 | Monitor System Activities | 6 | Osama Dawud | Not tested |  |

## Workstream 1: Authentication, foundation, user administration (Natnael Abera)

Tester: Natnael Abera. Environment: .NET 10 API (`https://localhost:7227`), SQL Server LocalDB `OemsDb` with the seed data, React app on `http://localhost:5173`.

### US-01, US-10, US-17: Login (Student, Instructor, Administrator)

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | Student logs in | Log in as `student1` / `Student@123` | 200 with token, role `Student`; screen opens My exams | Pass |
| 2 | Instructor logs in | Log in as `instructor1` / `Instr@123` | Role `Instructor`; screen opens the instructor My exams | Pass |
| 3 | Administrator logs in | Log in as `admin` / `Admin@123` | Role `Administrator`; screen opens User accounts | Pass |
| 4 | Wrong password | `student1` with a wrong password | 401, "Invalid username or password."; red "Sign-in failed" box | Pass |
| 5 | Empty fields | Press Sign in with empty username and password | Field messages "Enter your username." and "Enter your password." (API: 400) | Pass |
| 6 | Current user | Authorize with a token, `GET /api/auth/me` | 200 with the user's details; without a token 401 | Pass |
| 7 | Login is logged | After logins, open `dbo.ActivityLog` | New `Login` rows for the users who signed in | Pass |
| 8 | Role pages are protected | Student opens `/instructor/exams` | "You do not have access to this page" screen | Pass |
| 9 | Signed-out user | Sign out, then open a protected address | Redirected to the login page | Pass |
| 10 | Session survives refresh | Refresh a signed-in page | Stays signed in | Pass |
| 11 | Deactivated user cannot sign in | Deactivate a user, then log in as them | 403, "This account has been deactivated." | Pass (API) |

### US-18: Manage user accounts

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | List users | `GET /api/users` as administrator | 200, 9 seed users, no password hash | Pass (API) |
| 2 | Register a user | `POST /api/users` with student7 data | 201 with the new user | Pass (API) |
| 3 | Duplicate data | Send the same registration again | 409 listing username, user code and e-mail clashes | Pass (API) |
| 4 | Deactivate | `PUT /api/users/{id}/deactivate`, then log in as that user | 403 "This account has been deactivated." | Pass (API) |
| 5 | Self protection | Administrator deactivates their own account | 409 "You cannot deactivate your own account." | Pass (API) |
| 6 | Audit trail | Open `dbo.ActivityLog` | `AccountCreated`, `AccountDeactivated` rows for the administrator's actions | Pass (API) |
| 7 | Screens: register, edit, deactivate, reactivate, search and filter | Use the User accounts and Register user screens | See the SRS acceptance criteria | Not tested |

### US-19: Manage user roles and permissions

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | Change role | `PUT /api/users/{id}/role` with `Instructor` | 200 with the new role | Pass (API) |
| 2 | Students cannot use admin endpoints | Log in as `student1`, call `GET /api/users` | 403 | Pass (API) |
| 3 | Role change is logged | Open `dbo.ActivityLog` | `RoleChanged` row | Pass (API) |
| 4 | Screen: change a role on the edit page | Edit a user, pick another role, save | Role changes; list shows new badge | Not tested |

## Other workstreams

Owners add their test tables below (or in a section of their own) when they test. Copy this template:

```markdown
### US-XX: Title

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | ... | ... | ... | Pass / Fail / Not tested |
```

Include at least one test for each acceptance criterion in the SRS, and one for each business rule the demo will show (for example: a student cannot start an exam after the deadline).
