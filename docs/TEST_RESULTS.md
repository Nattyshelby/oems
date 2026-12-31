# Test results

One row per user story, filled in by the story's owner. A story is **Pass** only when every acceptance criterion in the SRS has been tried in the running system (screen, API and database) and worked. Record failures too: write what failed and link the fix.

Status values: `Not tested`, `Partly tested`, `Pass`, `Fail`.

## Summary

| Story | Title | Workstream | Owner | Status | Last tested |
|---|---|---|---|---|---|
| US-01 | Student Login | 1 | Natnael Abera | Pass | 27 Dec 2026 |
| US-02 | View Available Examinations | 4 | Obsa Alemayehu | Pass | 31 Dec 2026 |
| US-03 | Participate in an Online Examination | 4 | Obsa Alemayehu | Pass | 31 Dec 2026 |
| US-04 | Automatic Answer Saving | 4 | Obsa Alemayehu | Pass | 31 Dec 2026 |
| US-05 | Monitor Examination Countdown | 4 | Obsa Alemayehu | Partly tested | 31 Dec 2026 |
| US-06 | Examination Focus-Loss Monitoring | 6 | Osama Dawud | Not tested |  |
| US-07 | Manual Examination Submission | 5 | Surafel Mekonen | Not tested |  |
| US-08 | Automatic Examination Submission | 5 | Surafel Mekonen | Not tested |  |
| US-09 | View Examination Results | 5 | Surafel Mekonen | Not tested |  |
| US-10 | Instructor Login | 1 | Natnael Abera | Pass | 27 Dec 2026 |
| US-11 | Create and Configure Examinations | 2 | Ramadan Yusuf | Pass | 30 Dec 2026 |
| US-12 | Manage Examination Questions | 3 | Yohannes Getaneh | Pass | 30 Dec 2026 |
| US-13 | Schedule and Assign Examinations | 2 | Ramadan Yusuf | Partly tested | 30 Dec 2026 |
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

### US-11: Create and configure examinations

Tested 30 Dec 2026 by Ramadan Yusuf as `instructor1`.

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | Invalid schedule is rejected | `POST /api/exams` with a deadline before the start time | 400 with "The deadline must be later than the start time." | Pass (API) |
| 2 | Create an exam | `POST /api/exams` with valid data | 201, status Draft | Pass (API) |
| 3 | Publish without enough questions | `POST /api/exams/{id}/publish` on an exam with no questions | 409 with the "at least 5 valid questions" message | Pass (API) |
| 4 | List my exams | `GET /api/exams` | The instructor's exams, with question and student counts | Pass (API) |
| 5 | Exams of other instructors are hidden | As `instructor2`, `GET` an exam of `instructor1` | 404 | Pass (API) |
| 6 | Students cannot use exam endpoints | As `student1`, call any `/api/exams` endpoint | 403 | Pass (API) |
| 7 | Screens: My exams list, filter, delete | Use My exams | List, filter and delete with confirmation work | Pass |
| 8 | Screen: create exam with field errors | Save an empty form, then a bad date | Red field messages; a valid exam is saved | Pass |
| 9 | Publish an exam with 5 or more valid questions | Add 5 questions (workstream 3), then publish | Status Published, shown as Scheduled or Open | Pass (after US-12 was merged, 30 Dec 2026) |

### US-13: Schedule and assign examinations

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | Deadline earlier than start is rejected | See US-11 test 1 | 400 | Pass (API) |
| 2 | Assign students | `PUT /api/exams/{id}/assignments` with `{"studentIds":[4,5]}` | Returns the two students | Pass (API) |
| 3 | Screen: student picker | Tick students, Save students, refresh the page | Ticks are kept and the count is shown | Pass |
| 4 | A student who already started cannot be removed | Remove a student who has an attempt | 409 | Not tested (needs attempts from US-02 to US-05) |
| 5 | Only assigned students can start the exam; no start after the deadline | Student side of the exam | Access denied for others and after the deadline | Not tested (workstream 4) |

### US-12: Manage examination questions

Tested 30 Dec 2026 by Yohannes Getaneh as `instructor1`, on exam 3.

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | List questions | `GET /api/exams/3/questions` | 2 questions with options and the correct answer | Pass (API) |
| 2 | Add a question | `POST` a valid multiple-choice question | 201, added at the end | Pass (API) |
| 3 | Invalid options are rejected | `POST` with two correct options, or a true/false with three options | 400 with a message | Pass (API) |
| 4 | Edit a question | `PUT` a question with a different correct answer, then `GET` | The change is stored | Pass (API) |
| 5 | Reorder questions | `PUT /api/exams/3/questions/order` with a new order | Questions come back in that order | Pass (API) |
| 6 | Delete a question | `DELETE` a question | 204; it no longer appears | Pass (API) |
| 7 | Locked exam | `POST` or `DELETE` on exam 2 (has attempts) | 409 | Pass (API) |
| 8 | Other instructor's exam is hidden | As `instructor2`, `GET` the questions of exam 3 | 404 | Pass (API) |
| 9 | Students cannot use question endpoints | As `student1`, call any questions endpoint | 403 | Pass (API) |
| 10 | Screen: add, edit, delete, reorder | Use Manage questions on exam 3 | All four actions work; delete asks for confirmation | Pass |
| 11 | Screen: editor validation | Save with empty text, empty options and no correct answer | Messages are shown; nothing is saved | Pass |
| 12 | Publish after adding questions | Add questions to reach 5 or more, then Publish exam | Exam is published | Pass |

### US-02: View available examinations

Tested 31 Dec 2026 by Obsa Alemayehu as a student.

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | Only assigned exams are listed | `GET /api/student/exams` as `student1` | Exams assigned to the student, each with a status; no draft exams | Pass (API) |
| 2 | Exam that has not started | Assign an exam that starts tomorrow, open the list and try to start it | Status Scheduled; the Start button is disabled; `POST` attempt returns 403 | Pass |
| 3 | Exam past its deadline | Open an exam whose deadline has passed | Status Closed; starting it returns 403 | Pass |
| 4 | Exam assigned to someone else | `GET /api/student/exams/{id}` for an exam not assigned to the student | 403 | Pass (API) |
| 5 | Empty state | Log in as a student with no assigned exams | "No exams have been assigned to you yet" message | Pass |
| 6 | Screen: My exams | Open My exams as a student | Cards with status badges and the right button (Start, Continue or View) | Pass |

### US-03: Participate in an online examination

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | Start an exam | `POST /api/exams/1/attempts` as `student1` | 201; questions are returned and the countdown starts | Pass (API) |
| 2 | Second attempt is prevented | Start the same exam again | 409 | Pass (API) |
| 3 | No answer key is sent | `GET /api/attempts/{id}` | No `isCorrect` field anywhere in the response | Pass (API) |
| 4 | Not started or past the deadline | Start an exam that is Scheduled or Closed | 403 with a message | Pass (API) |
| 5 | Draft exam | `POST /api/exams/3/attempts` | Refused (404) | Pass (API) |
| 6 | Another student's attempt | Open `student1`'s attempt as another student | 404 | Pass (API) |
| 7 | Screens: instructions and exam page | Start an exam from the instructions page | Questions are shown with the timer; Continue returns to the same attempt | Pass |

### US-04: Automatic answer saving

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | Save an answer | `PUT /api/attempts/{id}/answers/{questionId}` with a valid option | 200 with the saved option | Pass (API) |
| 2 | Change an answer | Save a different option for the same question | The saved answer is updated (this exposed the trigger and OUTPUT bug, fixed in `OemsDbContext.cs`) | Pass (API) |
| 3 | Option of another question | Save an option that belongs to a different question | 400 | Pass (API) |
| 4 | Screen: saved confirmation | Select and change answers | "Saving..." then "Saved"; answers are kept after a refresh | Pass |
| 5 | Screen: failed save | Stop the API, then select an answer | Red "Not saved" message and the error box | Pass |

### US-05: Monitor examination countdown

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | Server end time | `GET /api/attempts/{id}` | `endsAt` is the earlier of start + duration and the deadline; `serverTime` is returned | Pass (API) |
| 2 | Countdown ticks every second | Open the exam page | Remaining time decreases by one second; continues after a refresh | Pass |
| 3 | Time reaches zero | Let the countdown end | Answers lock and "Time is over" is shown | Pass |
| 4 | Automatic submission at zero | Let the countdown end | The exam is submitted automatically | Not tested (needs US-08, workstream 5) |
| 5 | No changes after submission | Try to change an answer of a submitted attempt | 409 | Not tested (needs US-07, workstream 5) |

## Other workstreams

Owners add their test tables below (or in a section of their own) when they test. Copy this template:

```markdown
### US-XX: Title

| # | Test case | Steps | Expected result | Result |
|---|---|---|---|---|
| 1 | ... | ... | ... | Pass / Fail / Not tested |
```

Include at least one test for each acceptance criterion in the SRS, and one for each business rule the demo will show (for example: a student cannot start an exam after the deadline).
