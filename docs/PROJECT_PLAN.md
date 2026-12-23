# OEMS Project Plan: Work Split, Branches and Rules

Online Examination Management System, Haramaya University, Department of Software Engineering.
Course: Event-Driven Programming. Final demo: **Wednesday 6 January 2027**.

This file is the team's agreement on who builds what, how we use Git, and when things are due. Update it by pull request when something changes.

## 1. Approach

We split the work **by user story**, not by technology layer. Each member owns one workstream and builds it through all layers (SQL, ASP.NET Core API, React screens). Reasons:

- Marks are given for user stories that work end to end (6 of 12 scope marks) and are correct (4 marks).
- Every member must be able to explain their part of the database, API and interface at the demo.
- Every member's commit history will show real work.

The database schema and seed script already exist (`database/OEMS_Database_Script.sql`). Change them only through a pull request that the whole team can see, and keep `docs/` in sync.

## 2. Workstreams and owners

| # | Workstream | User stories | Owner | Branch prefix |
|---|---|---|---|---|
| 1 | Authentication, shared foundation, user administration | US-01, US-10, US-17, US-18, US-19 | Natnael Abera | `feature/auth-` |
| 2 | Exam management | US-11, US-13 | TBD | `feature/exams-` |
| 3 | Question management | US-12 | TBD | `feature/questions-` |
| 4 | Student exam taking | US-02, US-03, US-04, US-05 | TBD | `feature/taking-` |
| 5 | Submission and grading | US-07, US-08, US-16, US-09 | TBD | `feature/grading-` |
| 6 | Monitoring, reports and logs | US-06, US-14, US-15, US-20 | TBD | `feature/monitoring-` |

Remaining members: Osama Dawud (0861/15), Obsa Alemayehu (1779/15), Surafel Mekonen (0967/15), Ramadan Yusuf (0872/15), Yohannes Getaneh (1072/15). Fill in the owner column at the first team meeting and commit the change.

### Dependencies
- Workstream 1 provides login, JWT, role checks, the app layout and shared components. Everyone else depends on it, so it ships first (milestone M1).
- Workstreams 2 and 3 work closely together (questions belong to exams). Agree on the exam endpoints early.
- Workstreams 4 and 5 work closely together (attempt, submit, grade, result). Agree on the attempt endpoints early.
- Workstream 6 reads data created by the other workstreams. Its logging helper (ActivityLog) is shared and is created in workstream 1.

## 3. What each workstream must deliver

Each item needs: database access (queries or EF Core), a service, a controller endpoint visible in Swagger, server-side validation, a React screen from the Figma design, and loading, error and empty states. Screen names in Figma carry the user-story IDs.

### Workstream 1: Authentication, foundation, user administration
- **US-01, US-10, US-17 Login (all roles):** `POST /api/auth/login`. Verify the BCrypt hash, reject deactivated users, return a JWT that contains the user id and role. Write a `Login` row to `ActivityLog`. Show clear errors for wrong credentials and deactivated accounts. Role-based redirect after login.
- **US-18 Manage user accounts:** list, register, edit and deactivate users. Username, user code and email must be unique. Passwords are stored only as hashes. A deactivated user cannot log in or use protected endpoints.
- **US-19 Roles and permissions:** change a user's role. Authorization is enforced on the server with `[Authorize(Roles = ...)]`, not only hidden in the interface.
- **Foundation for everyone:** solution and project skeletons, EF Core setup and entity classes, JWT configuration, Swagger with a bearer-token button, global exception middleware that writes to `ErrorLog` and returns consistent error responses, CORS, an `ActivityLog` helper, the React app shell (router, auth context, protected routes, API helper that attaches the token), the role sidebars and shared components (buttons, badges, tables, form fields, alerts).

### Workstream 2: Exam management
- **US-11 Create and configure exams:** create, edit and delete draft exams (title, description, duration, start time, deadline, passing mark). Deadline must be after start time, duration above 0. Publishing requires at least five questions and a passing mark that does not exceed the total marks. Published exams cannot be edited in ways that break attempts.
- **US-13 Schedule and assign:** assign an exam to individual students (`ExamAssignment`). Students cannot start an exam after the deadline.
- Screens: instructor exam list, create/edit exam form, assign students.

### Workstream 3: Question management
- **US-12 Manage questions:** add, edit, delete and reorder MCQ and true/false questions with options. Exactly one correct option per question. True/false questions have exactly two options. Marks above 0. Questions of a published exam must not be changed once attempts exist.
- Screen: question editor inside an exam.

### Workstream 4: Student exam taking
- **US-02 Available exams:** list the exams assigned to the logged-in student with status (not started, open, submitted, closed).
- **US-03 Take an exam:** start an attempt (only assigned students, only one attempt per student, only between start time and deadline). Show instructions, then questions one at a time or all together. Never send the correct answers to the student.
- **US-04 Automatic saving:** save the selected option when it changes (`Answer`), so a refresh does not lose answers.
- **US-05 Countdown:** timer based on the server's `StartedAt` and the earlier of duration and deadline, not on the browser clock alone.
- Screens: my exams, instructions, taking the exam (desktop and mobile).

### Workstream 5: Submission and grading
- **US-07 Manual submission:** confirmation step, then lock the attempt (`SubmittedAt`, `SubmissionType = Manual`). No answer changes after submission.
- **US-08 Automatic submission:** when time expires the attempt is submitted automatically (`SubmissionType = Automatic`), including when the student has closed the browser (server-side check, not only a front-end timer).
- **US-16 Automatic grading:** compare answers with the answer key on submission and store a `Result` (obtained, total, passed). Unanswered questions score 0.
- **US-09 View results:** students see their result only after the instructor publishes results for the exam (`IsResultsPublished`). Instructor action to publish results.
- Screens: confirm submission, submitted, my results.

### Workstream 6: Monitoring, reports and logs
- **US-06 Focus-loss monitoring:** the front end reports when the exam tab loses and regains focus; the API stores `FocusLost` / `FocusRegained` in `ActivityLog`, and never for an already submitted attempt.
- **US-14 Monitor exam activity:** the instructor sees live status per student (not started, in progress, submitted) and focus-loss counts for an exam.
- **US-15 Reports:** per-exam report with student code, name, marks, percentage and pass/fail, plus summary statistics (average, highest, lowest, pass rate).
- **US-20 System monitoring:** administrator views the activity log and error log with filters.
- Screens: monitor activity, results and report, system monitoring.

## 4. Branches and Git workflow

- `main` is always working. Nobody commits to it directly. Protect it in GitHub settings (require a pull request and one approval).
- Branch names: `<prefix><short-description>`, for example `feature/auth-login-api`, `feature/exams-create-form`, `fix/timer-offset`, `docs/update-plan`.
- Create branches from the latest `main`. Pull `main` into your branch regularly.
- Keep pull requests small (one feature or fix). Describe what changed and how to test it.
- Every pull request needs **one review from a teammate who did not write it**. The reviewer reads the code and must be able to explain it.
- Commit messages: short, in the imperative, saying what changed ("Add exam publish validation"). No "update" or "fix stuff".
- Commit with your own name and your own GitHub-linked email. Each person commits only their own work. Do not commit under another person's name.
- Never commit secrets (connection strings with passwords, JWT keys). Use `appsettings.Development.json` (git-ignored) or user-secrets, and keep `appsettings.Example.json` in the repo.

### Who touches which folders
- Backend code is organised by feature inside layers (`Controllers`, `Services`, `Data`, `Dtos`). Create new files for your feature instead of editing someone else's.
- Shared files (the DbContext, the Program/startup file, the React router, shared components, `database/OEMS_Database_Script.sql`) are owned by workstream 1. Ask for changes there through the owner or open a small, focused pull request.

## 5. Conventions

**API**
- RESTful routes under `/api/...`, JSON, DTOs (never expose entities directly), proper status codes (200, 201, 400, 401, 403, 404, 409), consistent error body (`{ "error": "...", "details": [...] }`).
- Every endpoint is authorized by role on the server and visible in Swagger.
- Times are stored in UTC; the front end formats them for the user.

**Front end**
- Follow the Figma design: https://www.figma.com/design/rshGjmQgicmlpvQsIPpTxA (colours, fonts, spacing, components).
- Reusable components, client-side routing, role-based navigation, form validation with clear messages, loading, error and empty states, labelled form fields, keyboard-usable forms.
- Differences from the design are allowed only when they improve usability. Mention them in the pull request.

**Database**
- The schema in the script and the data dictionary must stay identical. If the schema changes, update the script, the SRS or dictionary documents, and tell the team.

**Seed logins:** see README.

## 6. Timeline (today is 23 December 2026)

| Dates | Milestone |
|---|---|
| 23 to 24 Dec | Owners assigned. Everyone clones the repo, installs tools (.NET 8 SDK, SQL Server, Node) and runs the database script. Workstream 1 pushes API and React skeletons. |
| **by 26 Dec (M1)** | Login API, JWT, role checks, app shell and sidebars on `main`. Others rebase onto it. |
| 26 Dec to 31 Dec | Feature development in each workstream (API and screens). Daily 10-minute check-in. |
| **by 31 Dec (M2)** | Every workstream has its main flow working locally and merged to `main`. |
| 1 to 2 Jan | Integration, business rules and validation, reports. Fix merge problems. |
| 3 to 4 Jan | Testing each user story against its acceptance criteria. Record results per story. Bug fixing. |
| **5 Jan** | Code freeze. Demo script, rehearsal, final README, final documents. |
| **6 Jan** | Final demo (about 15 minutes plus 5 for questions). |

If a milestone is missed, tell the team the same day and re-plan; do not wait.

## 7. Definition of done (per user story)
- Works end to end: screen, API, database.
- Every acceptance criterion in the SRS is met, including business and validation rules.
- Role permissions are enforced on the server.
- Loading, error and empty states exist, with clear messages.
- Reviewed and merged to `main` through a pull request.
- Tested manually; the result is recorded in `docs/TEST_RESULTS.md` (one row per user story).

## 8. Demo preparation
- One person writes the demo script; everyone rehearses it. Walk through the user stories by role and show at least one business rule being enforced (for example: a student cannot start an exam after the deadline, or publishing is refused with fewer than five questions).
- Each member presents the workstream they built and must be able to answer questions about its code, API and SQL.
- Submission package: repository link with README, the database script with seed data, login details for each role (README), final SRS, schema and data dictionary, and the Figma link.
- Reset the database with the script shortly before the demo, because the seed exam dates are relative to the run time.

## 9. Risks and how we handle them
| Risk | Response |
|---|---|
| Login and layout (M1) are late and block others | Workstream 1 pushes a minimal working login first; polish later. Others start with their API and database work meanwhile. |
| Merge conflicts in shared files | Small, frequent pull requests; ask the owner before editing shared files. |
| A member falls behind | Say so early; reassign or pair up. Scope is reduced rather than leaving a story half-built. |
| Scope too big for the time | Core flow first: login, assigned exams, take exam, submit, grade, result. Then exam setup, reports and monitoring. |
| Someone cannot explain their part | Reviews and pair sessions during development; each member walks the team through their workstream before 5 Jan. |

## 10. Communication
- One team chat group and a short daily check-in: what I did, what I will do, what blocks me.
- Use GitHub Issues (one per user story, labelled with the workstream) to track status.
