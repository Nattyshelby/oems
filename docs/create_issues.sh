#!/usr/bin/env bash
# Creates one GitHub issue per user story. Run from the repo folder after `gh auth login`.
# Fill in the GitHub usernames below (people must already be collaborators who accepted the invitation).
# Leave a name empty to create that person's issues unassigned.
NATNAEL="Nattyshelby"
RAMADAN=""
YOHANNES=""
OBSA=""
SURAFEL=""
OSAMA=""
set -e

for l in workstream-1 workstream-2 workstream-3 workstream-4 workstream-5 workstream-6 priority-high priority-medium; do gh label create "$l" --force >/dev/null; done

A=(); [ -n "$NATNAEL" ] && A=(--assignee "$NATNAEL")
gh issue create "${A[@]}" --title "US-01: Student Login" --label "workstream-1, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a student, I want log in using my registered credentials, so that I can securely access my examination dashboard.
**Priority:** High  |  **Owner:** Natnael Abera  |  **Branch:** `feature/auth-<short-name>`
**Figma screens:** L1 Login, L2 Login errors

### Acceptance criteria
- [ ] Given a registered student account, When the student enters valid username and password credentials, Then the system authenticates the student and displays the student dashboard.
- [ ] Given an empty username or password field, When the student submits the login form, Then the system displays a validation message and rejects the request.
- [ ] Given invalid login credentials, When the student attempts to log in, Then the system denies access and displays an appropriate error message.

### Tasks
- [ ] Database: Users, Role tables already exist; check seed users log in
- [ ] API: POST /api/auth/login (BCrypt check, reject deactivated, JWT with role); write Login row to ActivityLog
- [ ] API: server-side validation for empty fields, 401 for wrong credentials
- [ ] UI: login page with validation and error messages; store token; redirect student to My exams

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$NATNAEL" ] && A=(--assignee "$NATNAEL")
gh issue create "${A[@]}" --title "US-10: Instructor Login" --label "workstream-1, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a instructor, I want authenticate using my registered credentials, so that I can access examination management functions.
**Priority:** High  |  **Owner:** Natnael Abera  |  **Branch:** `feature/auth-<short-name>`
**Figma screens:** L1 Login, L2 Login errors

### Acceptance criteria
- [ ] Given a registered instructor account, When valid credentials are submitted, Then the system authenticates the instructor and displays the instructor dashboard.
- [ ] Given empty login fields, When the instructor submits the form, Then the system displays validation messages.
- [ ] Given invalid credentials, When the instructor attempts to log in, Then the system rejects the authentication request.

### Tasks
- [ ] Reuse the same login endpoint as US-01 (role comes from the token)
- [ ] UI: redirect instructor to the instructor exam list
- [ ] Test with instructor1 and instructor2

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$NATNAEL" ] && A=(--assignee "$NATNAEL")
gh issue create "${A[@]}" --title "US-17: Administrator Login" --label "workstream-1, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a system administrator, I want authenticate using administrator credentials, so that I can securely manage the overall application.
**Priority:** High  |  **Owner:** Natnael Abera  |  **Branch:** `feature/auth-<short-name>`
**Figma screens:** L1 Login, L2 Login errors, E1 Access denied

### Acceptance criteria
- [ ] Given a registered administrator account, When valid administrator credentials are entered, Then the system grants access to the administrator dashboard.
- [ ] Given empty or invalid credentials, When the administrator attempts to log in, Then the system denies access.
- [ ] Given a student or instructor account, When its owner attempts to access administrator-only functions, Then the system denies unauthorized access.

### Tasks
- [ ] Reuse the same login endpoint; redirect administrator to User accounts
- [ ] API: [Authorize(Roles = "Administrator")] on all admin endpoints; 403 for other roles
- [ ] UI: Access denied screen (E1) for wrong-role navigation

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$NATNAEL" ] && A=(--assignee "$NATNAEL")
gh issue create "${A[@]}" --title "US-18: Manage User Accounts" --label "workstream-1, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a system administrator, I want register, update, and deactivate user accounts, so that I can control access to the examination system.
**Priority:** High  |  **Owner:** Natnael Abera  |  **Branch:** `feature/auth-<short-name>`
**Figma screens:** A1 User accounts, A2 Register user

### Acceptance criteria
- [ ] Given an authenticated administrator, When valid user information is submitted, Then the system creates a new account with the selected role.
- [ ] Given an existing user account, When the administrator updates its information, Then the system saves the changes.
- [ ] Given an existing user account, When the administrator deactivates it, Then the system prevents that account from accessing protected functions.
- [ ] Given incomplete required registration fields or an already registered username, When the administrator submits the form, Then the system rejects the request and displays validation messages.

### Tasks
- [ ] API: GET/POST/PUT /api/users and PUT /api/users/{id}/deactivate (Administrator only)
- [ ] Validation: required fields, unique username, user code and email (return 409 with a clear message)
- [ ] Hash passwords with BCrypt; never return the hash
- [ ] Deactivated users are blocked at login and on every protected endpoint
- [ ] ActivityLog rows: AccountCreated, AccountUpdated, AccountDeactivated
- [ ] UI: user list with search, register form, edit form, deactivate with confirmation

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$NATNAEL" ] && A=(--assignee "$NATNAEL")
gh issue create "${A[@]}" --title "US-19: Manage User Roles and Permissions" --label "workstream-1, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a system administrator, I want assign roles and control user permissions, so that each user accesses only authorized system functions.
**Priority:** High  |  **Owner:** Natnael Abera  |  **Branch:** `feature/auth-<short-name>`
**Figma screens:** A1 User accounts, A2 Register user, E1 Access denied

### Acceptance criteria
- [ ] Given an existing user account, When the administrator assigns a student, instructor, or administrator role, Then the system stores the assigned role.
- [ ] Given a student account, When the student attempts to access instructor-only functions, Then the system denies access.
- [ ] Given an instructor account, When the instructor attempts to access administrator-only functions, Then the system denies access.
- [ ] Given a role modification, When the updated permissions are applied, Then subsequent authorization requests use the new role.

### Tasks
- [ ] API: PUT /api/users/{id}/role (Administrator only); log RoleChanged
- [ ] Make sure authorization reads the current role (re-check from the database or use short-lived tokens)
- [ ] Test: student calling an instructor endpoint gets 403; instructor calling an admin endpoint gets 403
- [ ] UI: role dropdown in the edit-user screen

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$RAMADAN" ] && A=(--assignee "$RAMADAN")
gh issue create "${A[@]}" --title "US-11: Create and Configure Examinations" --label "workstream-2, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a instructor, I want create and configure examinations, so that I can prepare online assessments for students.
**Priority:** High  |  **Owner:** Ramadan Yusuf  |  **Branch:** `feature/exams-<short-name>`
**Figma screens:** I1 My exams, I2 Exam details

### Acceptance criteria
- [ ] Given an authenticated instructor, When the instructor enters an examination title, description, duration, start time, and deadline, Then the system validates and stores the examination information.
- [ ] Given an examination containing fewer than five valid questions, When the instructor attempts to publish it, Then the system rejects publication and displays a minimum-question validation message.
- [ ] Given an examination with five or more valid questions, When the instructor publishes it, Then the system makes it available according to its configured schedule.
- [ ] Given an invalid examination configuration, When the instructor submits the examination form, Then the system identifies invalid fields and prevents publication.

### Tasks
- [ ] API: CRUD for exams owned by the logged-in instructor (Draft status)
- [ ] Validation: title required, duration above 0, deadline after start time, passing mark not negative
- [ ] API: POST /api/exams/{id}/publish refuses with fewer than five questions or passing mark above total marks
- [ ] UI: My exams list (I1), create/edit form (I2) with field-level validation messages

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$RAMADAN" ] && A=(--assignee "$RAMADAN")
gh issue create "${A[@]}" --title "US-13: Schedule and Assign Examinations" --label "workstream-2, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a instructor, I want schedule examinations and assign them to students, so that only eligible students can participate during the permitted period.
**Priority:** High  |  **Owner:** Ramadan Yusuf  |  **Branch:** `feature/exams-<short-name>`
**Figma screens:** I2 Exam details (schedule and assign)

### Acceptance criteria
- [ ] Given a valid examination, When the instructor defines its start time and deadline, Then the system stores the examination schedule.
- [ ] Given an examination with a deadline earlier than its start time, When the instructor attempts to save it, Then the system rejects the invalid schedule.
- [ ] Given an examination, When the instructor assigns it to selected students, Then only those students can access it.
- [ ] Given an examination whose deadline has passed, When a student attempts to start it, Then the system denies access.

### Tasks
- [ ] API: save start time and deadline; reject deadline earlier than start time
- [ ] API: assign/unassign students (ExamAssignment); only assigned students may see or start the exam
- [ ] API/Service: block starting an exam after its deadline
- [ ] UI: student picker and schedule fields in I2

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$YOHANNES" ] && A=(--assignee "$YOHANNES")
gh issue create "${A[@]}" --title "US-12: Manage Examination Questions" --label "workstream-3, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a instructor, I want add, edit, and delete examination questions, so that I can maintain accurate examination content.
**Priority:** High  |  **Owner:** Yohannes Getaneh  |  **Branch:** `feature/questions-<short-name>`
**Figma screens:** I3 Questions

### Acceptance criteria
- [ ] Given an existing examination, When the instructor adds a valid question with answer options and a correct answer, Then the system stores the question.
- [ ] Given an existing question, When the instructor edits its content or correct answer, Then the system updates the question information.
- [ ] Given an existing question before the examination becomes active, When the instructor deletes it, Then the system removes it from the examination.
- [ ] Given an active examination, When the instructor attempts to modify questions or answer keys, Then the system prevents changes that could affect an ongoing attempt.

### Tasks
- [ ] API: add, edit, delete, reorder questions and options for an exam the instructor owns
- [ ] Validation: exactly one correct option; true/false has two options; marks above 0; unique display order
- [ ] Block changes to questions of an exam that is open or has attempts (return 409)
- [ ] UI: question editor (I3) with add/edit/delete and a clear message when changes are blocked

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$OBSA" ] && A=(--assignee "$OBSA")
gh issue create "${A[@]}" --title "US-02: View Available Examinations" --label "workstream-4, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a student, I want view examinations assigned to me, so that I can identify examinations available for participation.
**Priority:** High  |  **Owner:** Obsa Alemayehu  |  **Branch:** `feature/taking-<short-name>`
**Figma screens:** S1 My exams, E2 empty dashboard, E1

### Acceptance criteria
- [ ] Given an authenticated student, When the student opens the examination dashboard, Then the system displays examinations assigned to that student.
- [ ] Given an examination that has not reached its start time, When the student views the examination list, Then the system displays its scheduled status and does not allow the student to start it.
- [ ] Given an examination whose deadline has passed, When the student attempts to access it, Then the system denies access.
- [ ] Given an examination assigned to another student, When the current student attempts to access it, Then the system rejects the unauthorized request.

### Tasks
- [ ] API: GET /api/student/exams returns only exams assigned to the logged-in student with a computed status (Scheduled, Open, Submitted, Closed)
- [ ] API: 403/404 for an exam assigned to someone else; denied after the deadline
- [ ] UI: My exams list (S1) with status badges, disabled Start button when not open, empty state (E2)

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$OBSA" ] && A=(--assignee "$OBSA")
gh issue create "${A[@]}" --title "US-03: Participate in an Online Examination" --label "workstream-4, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a student, I want answer examination questions through the online interface, so that I can complete my assigned examination electronically.
**Priority:** High  |  **Owner:** Obsa Alemayehu  |  **Branch:** `feature/taking-<short-name>`
**Figma screens:** S2 Exam instructions, S3 Taking the exam (+S3m mobile)

### Acceptance criteria
- [ ] Given an eligible student and an available examination, When the student starts the examination, Then the system displays the examination questions and starts the countdown timer.
- [ ] Given a student who has already completed an examination attempt, When the student attempts to start the same examination again, Then the system prevents another attempt.
- [ ] Given an active examination, When the student selects or changes an answer, Then the system records the selected answer and displays a save confirmation.
- [ ] Given an examination that has not started or has passed its deadline, When the student requests access, Then the system denies participation.

### Tasks
- [ ] API: POST /api/exams/{id}/attempts creates the single attempt (409 if one exists; 403 if not assigned, not started or past deadline)
- [ ] API: GET questions without revealing which option is correct
- [ ] UI: instructions page (S2) and exam page (S3) incl. mobile layout

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$OBSA" ] && A=(--assignee "$OBSA")
gh issue create "${A[@]}" --title "US-04: Automatic Answer Saving" --label "workstream-4, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a student, I want have my answers saved automatically whenever I select or change an answer, so that I do not lose my examination progress.
**Priority:** High  |  **Owner:** Obsa Alemayehu  |  **Branch:** `feature/taking-<short-name>`
**Figma screens:** S3 Taking the exam

### Acceptance criteria
- [ ] Given an active examination, When the student selects an answer, Then the system triggers an answer-selection event and saves the response.
- [ ] Given a previously selected answer, When the student selects a different answer, Then the system updates the saved response to the latest selection.
- [ ] Given a successful save operation, When the server confirms the update, Then the interface displays a saved confirmation.
- [ ] Given a failed save operation, When the server rejects or cannot complete the save request, Then the system displays an error and indicates that the answer has not been confirmed as saved.

### Tasks
- [ ] API: PUT /api/attempts/{id}/answers/{questionId} stores or updates the selected option; reject if submitted or time is over
- [ ] Validate that the option belongs to the question and the question to the attempt's exam
- [ ] UI: save on select, show Saved confirmation, show an error if the save fails

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$OBSA" ] && A=(--assignee "$OBSA")
gh issue create "${A[@]}" --title "US-05: Monitor Examination Countdown" --label "workstream-4, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a student, I want see a continuously updated countdown timer, so that I can manage my examination time effectively.
**Priority:** High  |  **Owner:** Obsa Alemayehu  |  **Branch:** `feature/taking-<short-name>`
**Figma screens:** S3 Taking the exam (timer)

### Acceptance criteria
- [ ] Given an examination that has started, When the timer event is triggered, Then the system displays the remaining examination time.
- [ ] Given an active countdown timer, When one second passes, Then the displayed remaining time decreases by one second.
- [ ] Given the remaining examination time reaching zero, When the timeout event occurs, Then the system automatically submits the examination.
- [ ] Given an examination that has been submitted, When the timer event occurs again, Then the system does not permit additional answer modifications.

### Tasks
- [ ] API: return server time and the attempt's end time (earlier of start + duration and deadline)
- [ ] UI: countdown that ticks each second and is based on the server end time, not only the browser clock
- [ ] UI: when it reaches zero, trigger the automatic submission (US-08)

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$SURAFEL" ] && A=(--assignee "$SURAFEL")
gh issue create "${A[@]}" --title "US-07: Manual Examination Submission" --label "workstream-5, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a student, I want submit my examination manually, so that I can finish before the allocated time expires.
**Priority:** High  |  **Owner:** Surafel Mekonen  |  **Branch:** `feature/grading-<short-name>`
**Figma screens:** S4 Confirm submission, S5 Submitted

### Acceptance criteria
- [ ] Given an active examination, When the student clicks the submit button, Then the system requests submission confirmation.
- [ ] Given a submission confirmation, When the student confirms submission, Then the system saves the final answers and records the submission timestamp.
- [ ] Given a submitted examination, When the student attempts to change an answer, Then the system rejects the modification.
- [ ] Given an already submitted examination, When the student clicks submit again, Then the system does not create another submission.

### Tasks
- [ ] API: POST /api/attempts/{id}/submit (SubmissionType = Manual, SubmittedAt set); idempotent (no second submission)
- [ ] API: reject answer changes after submission
- [ ] UI: confirmation dialog (S4) and submitted page (S5)

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$SURAFEL" ] && A=(--assignee "$SURAFEL")
gh issue create "${A[@]}" --title "US-08: Automatic Examination Submission" --label "workstream-5, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a student, I want have my examination submitted automatically when the countdown expires, so that my completed answers are not lost because of a missed submission.
**Priority:** High  |  **Owner:** Surafel Mekonen  |  **Branch:** `feature/grading-<short-name>`
**Figma screens:** S5 Submitted (automatic variant)

### Acceptance criteria
- [ ] Given an active examination with saved answers, When the countdown reaches zero, Then the system triggers a timeout event and submits the examination automatically.
- [ ] Given an automatic submission event, When the system processes it, Then all successfully saved answers are included in the submission.
- [ ] Given an automatically submitted examination, When the student attempts to modify an answer, Then the system prevents the modification.
- [ ] Given an automatically submitted examination, When the submission is completed, Then the system records the submission status as automatic.

### Tasks
- [ ] API: submit automatically when time is over, also server-side (for example when the attempt is read or answered after its end time, or by a background job), SubmissionType = Automatic
- [ ] Include every answer already saved
- [ ] UI: automatic submission variant of S5; answers locked

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$SURAFEL" ] && A=(--assignee "$SURAFEL")
gh issue create "${A[@]}" --title "US-16: Automatic Grading" --label "workstream-5, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a instructor, I want have submitted objective examination answers graded automatically, so that examination evaluation is accurate and efficient.
**Priority:** High  |  **Owner:** Surafel Mekonen  |  **Branch:** `feature/grading-<short-name>`
**Figma screens:** No screen (server-side event); result shown in S6 and I5

### Acceptance criteria
- [ ] Given a submitted examination containing multiple-choice or true/false questions, When the grading event is triggered, Then the system compares submitted answers with the predefined answer key.
- [ ] Given a correct answer, When the grading process evaluates it, Then the system awards the configured marks.
- [ ] Given an incorrect or unanswered question, When grading is completed, Then the system awards zero marks unless a different marking rule has been configured.
- [ ] Given a completed grading operation, When the system calculates the final score, Then it stores obtained marks, total marks, and pass/fail status.

### Tasks
- [ ] Service: on submission compare answers with the key, award question marks, 0 for wrong or unanswered
- [ ] Store Result (ObtainedMarks, TotalMarks, IsPassed using the exam's PassingMark)
- [ ] Make grading run exactly once per attempt (Result.AttemptId is unique)
- [ ] Unit-test the grading calculation

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$SURAFEL" ] && A=(--assignee "$SURAFEL")
gh issue create "${A[@]}" --title "US-09: View Examination Results" --label "workstream-5, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a student, I want view my published examination results, so that I can understand my academic performance.
**Priority:** High  |  **Owner:** Surafel Mekonen  |  **Branch:** `feature/grading-<short-name>`
**Figma screens:** S6 My results, E2 empty

### Acceptance criteria
- [ ] Given a student with a graded examination, When the student opens the results section, Then the system displays obtained marks and total examination marks.
- [ ] Given an examination that has not yet been graded or published, When the student requests its result, Then the system does not display an unpublished score.
- [ ] Given a student attempting to view another student's result, When the request is processed, Then the system denies access.

### Tasks
- [ ] API: GET /api/student/results returns only the student's own published results; 403 for others
- [ ] API: instructor action to publish results for an exam (IsResultsPublished); students cannot see unpublished scores
- [ ] UI: My results (S6) with an empty state

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$OSAMA" ] && A=(--assignee "$OSAMA")
gh issue create "${A[@]}" --title "US-06: Examination Focus-Loss Monitoring" --label "workstream-6, priority-medium" --body-file - <<'ISSUE_BODY'
**User story:** As a student, I want have examination focus changes recorded, so that examination activity can be monitored transparently.
**Priority:** Medium  |  **Owner:** Osama Dawud  |  **Branch:** `feature/monitoring-<short-name>`
**Figma screens:** S3 Taking the exam (no visible UI; events only)

### Acceptance criteria
- [ ] Given an active examination, When the student switches to another browser tab or moves focus away from the examination page, Then the system triggers a focus-loss event.
- [ ] Given a focus-loss event, When the event is processed, Then the system records the event and its timestamp.
- [ ] Given the student returning to the examination page, When the browser focus event is detected, Then the system resumes the examination interface without resetting the timer.
- [ ] Given a completed examination, When a focus-loss event occurs afterward, Then the system does not associate that event with the completed attempt.

### Tasks
- [ ] UI: listen for window blur/focus and visibilitychange during an exam; send events to the API
- [ ] API: POST /api/attempts/{id}/events stores FocusLost / FocusRegained in ActivityLog with a timestamp; ignore events for a submitted attempt
- [ ] UI: timer must keep running when focus returns

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$OSAMA" ] && A=(--assignee "$OSAMA")
gh issue create "${A[@]}" --title "US-14: Monitor Examination Activities" --label "workstream-6, priority-medium" --body-file - <<'ISSUE_BODY'
**User story:** As a instructor, I want monitor students' examination activities, so that I can review participation and possible examination irregularities.
**Priority:** Medium  |  **Owner:** Osama Dawud  |  **Branch:** `feature/monitoring-<short-name>`
**Figma screens:** I4 Monitor activity

### Acceptance criteria
- [ ] Given an active examination, When a student starts or submits the examination, Then the system records the corresponding event.
- [ ] Given a student switching browser tabs during an examination, When a focus-loss event is detected, Then the system records the event with its timestamp.
- [ ] Given an instructor monitoring an examination, When the instructor opens the activity monitoring page, Then the system displays available student activity records.
- [ ] Given an instructor without responsibility for a particular examination, When the instructor attempts to access its restricted monitoring records, Then the system denies access.

### Tasks
- [ ] API: GET /api/exams/{id}/activity for the instructor who owns the exam (403 for other instructors)
- [ ] Log ExamStarted and ExamSubmitted (coordinate with workstreams 4 and 5 for the logging helper)
- [ ] UI: monitor page (I4) with student status and focus-loss counts

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$OSAMA" ] && A=(--assignee "$OSAMA")
gh issue create "${A[@]}" --title "US-15: View and Generate Examination Reports" --label "workstream-6, priority-high" --body-file - <<'ISSUE_BODY'
**User story:** As a instructor, I want view examination results and generate performance reports, so that I can evaluate student performance.
**Priority:** High  |  **Owner:** Osama Dawud  |  **Branch:** `feature/monitoring-<short-name>`
**Figma screens:** I5 Results and report, I6 Results empty

### Acceptance criteria
- [ ] Given an examination with graded submissions, When the instructor opens its results page, Then the system displays students' scores and examination statuses.
- [ ] Given an examination with multiple submitted attempts, When the instructor requests a performance summary, Then the system calculates and displays available performance statistics.
- [ ] Given a graded examination, When the instructor generates a report, Then the system produces a report containing student identifiers, obtained marks, total marks, and pass/fail status.
- [ ] Given an examination with no submitted attempts, When the instructor requests its performance report, Then the system displays an appropriate no-results message.

### Tasks
- [ ] API: GET /api/exams/{id}/report returns student code, name, obtained, total, pass/fail, plus average, highest, lowest and pass rate
- [ ] Return a clear no-results message when nothing is submitted
- [ ] UI: results and report page (I5), empty state (I6), export or print the report

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY


A=(); [ -n "$OSAMA" ] && A=(--assignee "$OSAMA")
gh issue create "${A[@]}" --title "US-20: Monitor System Activities" --label "workstream-6, priority-medium" --body-file - <<'ISSUE_BODY'
**User story:** As a system administrator, I want monitor system-wide examination and user activities, so that I can maintain system accountability and operational reliability.
**Priority:** Medium  |  **Owner:** Osama Dawud  |  **Branch:** `feature/monitoring-<short-name>`
**Figma screens:** A3 System monitoring

### Acceptance criteria
- [ ] Given an authenticated administrator, When the administrator opens the system monitoring dashboard, Then the system displays available examination and user activity summaries.
- [ ] Given recorded login, submission, and focus-loss events, When the administrator requests activity logs, Then the system displays the corresponding event records and timestamps.
- [ ] Given an application error, When the system records the error event, Then the administrator can review the available error log.
- [ ] Given an unauthorized user, When the user attempts to access system monitoring functions, Then the system denies the request.

### Tasks
- [ ] API: GET /api/admin/activity-log and /api/admin/error-log with filters and paging (Administrator only)
- [ ] API: summary counts for the dashboard
- [ ] UI: system monitoring page (A3); unauthorized users get access denied

### Definition of done
- [ ] Works end to end (screen, API, database)
- [ ] Role permissions enforced on the server
- [ ] Loading, error and empty states
- [ ] Reviewed by a teammate and merged to `main`
- [ ] Result recorded in docs/TEST_RESULTS.md
ISSUE_BODY

