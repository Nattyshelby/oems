/* ============================================================================
   Online Examination Management System (OEMS) - Haramaya University
   Department of Software Engineering - Event-Driven Programming project
   SQL Server database script: schema (Deliverable 2) + seed data

   Run in SSMS / sqlcmd on SQL Server 2019 or later. Safe to re-run: it drops
   and recreates the database OemsDb.

   SEED LOGINS (change before any real use; hashes are BCrypt, work factor 11)
     Administrator : admin       / Admin@123
     Instructors   : instructor1 / Instr@123      instructor2 / Instr@123
     Students      : student1 ... student6 / Student@123
   ============================================================================ */
USE master;
GO
IF DB_ID(N'OemsDb') IS NOT NULL
BEGIN
    ALTER DATABASE OemsDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE OemsDb;
END
GO
CREATE DATABASE OemsDb;
GO
USE OemsDb;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

/* ---------------------------------- TABLES ---------------------------------- */
CREATE TABLE dbo.Role (
    RoleId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Role PRIMARY KEY,
    RoleName NVARCHAR(20) NOT NULL CONSTRAINT UQ_Role_RoleName UNIQUE,
    CONSTRAINT CK_Role_RoleName CHECK (RoleName IN ('Student','Instructor','Administrator'))
);

CREATE TABLE dbo.Users (
    UserId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    RoleId       INT NOT NULL CONSTRAINT FK_Users_Role REFERENCES dbo.Role(RoleId),
    Username     NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    UserCode     NVARCHAR(30)  NOT NULL CONSTRAINT UQ_Users_UserCode UNIQUE,
    FullName     NVARCHAR(100) NOT NULL,
    Email        NVARCHAR(150) NOT NULL CONSTRAINT UQ_Users_Email UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    IsActive     BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CreatedAt    DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_Users_Email CHECK (Email LIKE '%_@_%._%')
);

CREATE TABLE dbo.Exam (
    ExamId             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Exam PRIMARY KEY,
    InstructorId       INT NOT NULL CONSTRAINT FK_Exam_Instructor REFERENCES dbo.Users(UserId),
    Title              NVARCHAR(150) NOT NULL,
    Description        NVARCHAR(1000) NULL,
    DurationMinutes    INT NOT NULL CONSTRAINT CK_Exam_Duration CHECK (DurationMinutes > 0),
    StartTime          DATETIME2(0) NOT NULL,
    Deadline           DATETIME2(0) NOT NULL,
    PassingMark        DECIMAL(6,2) NOT NULL CONSTRAINT CK_Exam_PassingMark CHECK (PassingMark >= 0),
    Status             NVARCHAR(10) NOT NULL CONSTRAINT DF_Exam_Status DEFAULT 'Draft',
    IsResultsPublished BIT NOT NULL CONSTRAINT DF_Exam_ResultsPub DEFAULT 0,
    CreatedAt          DATETIME2(0) NOT NULL CONSTRAINT DF_Exam_CreatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_Exam_Status CHECK (Status IN ('Draft','Published')),
    CONSTRAINT CK_Exam_Deadline CHECK (Deadline > StartTime)
);

CREATE TABLE dbo.Question (
    QuestionId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Question PRIMARY KEY,
    ExamId       INT NOT NULL CONSTRAINT FK_Question_Exam REFERENCES dbo.Exam(ExamId) ON DELETE CASCADE,
    QuestionText NVARCHAR(1000) NOT NULL,
    QuestionType NVARCHAR(10) NOT NULL,
    Marks        DECIMAL(5,2) NOT NULL CONSTRAINT DF_Question_Marks DEFAULT 1,
    DisplayOrder INT NOT NULL,
    CONSTRAINT CK_Question_Type  CHECK (QuestionType IN ('MCQ','TrueFalse')),
    CONSTRAINT CK_Question_Marks CHECK (Marks > 0),
    CONSTRAINT UQ_Question_Order UNIQUE (ExamId, DisplayOrder)
);

CREATE TABLE dbo.QuestionOption (
    OptionId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_QuestionOption PRIMARY KEY,
    QuestionId   INT NOT NULL CONSTRAINT FK_Option_Question REFERENCES dbo.Question(QuestionId) ON DELETE CASCADE,
    OptionText   NVARCHAR(500) NOT NULL,
    IsCorrect    BIT NOT NULL CONSTRAINT DF_Option_IsCorrect DEFAULT 0,
    DisplayOrder INT NOT NULL,
    CONSTRAINT UQ_Option_Pair  UNIQUE (QuestionId, OptionId),
    CONSTRAINT UQ_Option_Order UNIQUE (QuestionId, DisplayOrder)
);
-- at most one correct option per question
CREATE UNIQUE INDEX UX_Option_OneCorrect ON dbo.QuestionOption(QuestionId) WHERE IsCorrect = 1;

CREATE TABLE dbo.ExamAssignment (
    ExamId     INT NOT NULL CONSTRAINT FK_Assign_Exam REFERENCES dbo.Exam(ExamId) ON DELETE CASCADE,
    StudentId  INT NOT NULL CONSTRAINT FK_Assign_Student REFERENCES dbo.Users(UserId),
    AssignedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Assign_At DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_ExamAssignment PRIMARY KEY (ExamId, StudentId)
);

CREATE TABLE dbo.Attempt (
    AttemptId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Attempt PRIMARY KEY,
    ExamId         INT NOT NULL,
    StudentId      INT NOT NULL,
    StartedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_Attempt_Started DEFAULT SYSUTCDATETIME(),
    SubmittedAt    DATETIME2(0) NULL,
    SubmissionType NVARCHAR(10) NULL,
    CONSTRAINT UQ_Attempt_OnePerStudent UNIQUE (ExamId, StudentId),
    CONSTRAINT FK_Attempt_Assignment FOREIGN KEY (ExamId, StudentId) REFERENCES dbo.ExamAssignment(ExamId, StudentId),
    CONSTRAINT CK_Attempt_Times CHECK (SubmittedAt IS NULL OR SubmittedAt >= StartedAt),
    CONSTRAINT CK_Attempt_Type  CHECK (SubmissionType IS NULL OR SubmissionType IN ('Manual','Automatic')),
    CONSTRAINT CK_Attempt_TypeMatches CHECK ((SubmittedAt IS NULL AND SubmissionType IS NULL) OR (SubmittedAt IS NOT NULL AND SubmissionType IS NOT NULL))
);

CREATE TABLE dbo.Answer (
    AttemptId        INT NOT NULL CONSTRAINT FK_Answer_Attempt REFERENCES dbo.Attempt(AttemptId) ON DELETE CASCADE,
    QuestionId       INT NOT NULL CONSTRAINT FK_Answer_Question REFERENCES dbo.Question(QuestionId),
    SelectedOptionId INT NOT NULL,
    SavedAt          DATETIME2(0) NOT NULL CONSTRAINT DF_Answer_SavedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_Answer PRIMARY KEY (AttemptId, QuestionId),
    CONSTRAINT FK_Answer_Option FOREIGN KEY (QuestionId, SelectedOptionId) REFERENCES dbo.QuestionOption(QuestionId, OptionId)
);

CREATE TABLE dbo.Result (
    ResultId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Result PRIMARY KEY,
    AttemptId     INT NOT NULL CONSTRAINT FK_Result_Attempt REFERENCES dbo.Attempt(AttemptId) ON DELETE CASCADE,
    ObtainedMarks DECIMAL(7,2) NOT NULL CONSTRAINT CK_Result_Obtained CHECK (ObtainedMarks >= 0),
    TotalMarks    DECIMAL(7,2) NOT NULL CONSTRAINT CK_Result_Total CHECK (TotalMarks > 0),
    IsPassed      BIT NOT NULL,
    GradedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_Result_GradedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_Result_Attempt UNIQUE (AttemptId),
    CONSTRAINT CK_Result_Range CHECK (ObtainedMarks <= TotalMarks)
);

CREATE TABLE dbo.ActivityLog (
    ActivityLogId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ActivityLog PRIMARY KEY,
    UserId        INT NOT NULL CONSTRAINT FK_Activity_User REFERENCES dbo.Users(UserId),
    AttemptId     INT NULL CONSTRAINT FK_Activity_Attempt REFERENCES dbo.Attempt(AttemptId),
    ActivityType  NVARCHAR(30) NOT NULL,
    Details       NVARCHAR(500) NULL,
    OccurredAt    DATETIME2(0) NOT NULL CONSTRAINT DF_Activity_At DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_Activity_Type CHECK (ActivityType IN ('Login','Logout','ExamStarted','ExamSubmitted','FocusLost','FocusRegained','AccountCreated','AccountUpdated','AccountDeactivated','RoleChanged'))
);

CREATE TABLE dbo.ErrorLog (
    ErrorLogId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ErrorLog PRIMARY KEY,
    UserId       INT NULL CONSTRAINT FK_Error_User REFERENCES dbo.Users(UserId),
    Source       NVARCHAR(200) NOT NULL,
    ErrorMessage NVARCHAR(1000) NOT NULL,
    StackTrace   NVARCHAR(MAX) NULL,
    OccurredAt   DATETIME2(0) NOT NULL CONSTRAINT DF_Error_At DEFAULT SYSUTCDATETIME()
);

-- Helpful indexes on foreign keys that are queried often
CREATE INDEX IX_Users_RoleId        ON dbo.Users(RoleId);
CREATE INDEX IX_Exam_InstructorId   ON dbo.Exam(InstructorId);
CREATE INDEX IX_Assign_StudentId    ON dbo.ExamAssignment(StudentId);
CREATE INDEX IX_Activity_User       ON dbo.ActivityLog(UserId, OccurredAt DESC);
CREATE INDEX IX_Activity_Attempt    ON dbo.ActivityLog(AttemptId) WHERE AttemptId IS NOT NULL;
CREATE INDEX IX_Error_OccurredAt    ON dbo.ErrorLog(OccurredAt DESC);
GO

/* Integrity rule: an answer's question must belong to the same exam as its attempt.
   (Two independent foreign keys cannot express this, so a trigger enforces it.) */
CREATE TRIGGER dbo.TR_Answer_SameExam ON dbo.Answer
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN dbo.Attempt a ON a.AttemptId = i.AttemptId
        JOIN dbo.Question q ON q.QuestionId = i.QuestionId
        WHERE a.ExamId <> q.ExamId)
    BEGIN
        THROW 50001, 'The question does not belong to the exam of this attempt.', 1;
    END
END;
GO

/* --------------------------------- SEED DATA --------------------------------- */
SET NOCOUNT ON;
INSERT dbo.Role(RoleName) VALUES (N'Student'),(N'Instructor'),(N'Administrator');   -- 1,2,3

SET IDENTITY_INSERT dbo.Users ON;
INSERT dbo.Users(UserId,RoleId,Username,UserCode,FullName,Email,PasswordHash) VALUES
(1,3,N'admin',N'ADM-001',N'System Administrator',N'admin@haramaya.edu.et',N'$2b$11$4hi9mCQ5lZHAOdN5P0y/3u/7Xa.vTPdRNP9njsuo0jpCqzkmTHjsW'),
(2,2,N'instructor1',N'STF-1001',N'Dr. Gizachew Belayneh',N'gizachew.belayneh@haramaya.edu.et',N'$2b$11$0mUX1hFnGpYkRSklfh/nDOvGYPkjQTf5ILArcv0NMCor77L1LnGH2'),
(3,2,N'instructor2',N'STF-1002',N'Ms. Hana Tadesse',N'hana.tadesse@haramaya.edu.et',N'$2b$11$6igSQNMmcK3i/RBDdsh38e9Xa2.miDuokOdnd7cZkGWNBAy5yj1F2'),
(4,1,N'student1',N'0842/15',N'Natnael Abera',N'student1@student.haramaya.edu.et',N'$2b$11$b03VBU55ICf0oUCrYSW.pu7hkL2tkHQLbrebqqx7E6LoxNTTKpZA.'),
(5,1,N'student2',N'0861/15',N'Osama Dawud',N'student2@student.haramaya.edu.et',N'$2b$11$gGZfHcqbiUo5cvfvIvghd.4S/bxWIn.PULWSZnH9R7LCIjK0yjhqy'),
(6,1,N'student3',N'1779/15',N'Obsa Alemayehu',N'student3@student.haramaya.edu.et',N'$2b$11$n7MDIU.s7e0azN9MrgkJ3O7fNfYOCL.Ve1F1YXA9ohPcD9erLwAdS'),
(7,1,N'student4',N'0967/15',N'Surafel Mekonen',N'student4@student.haramaya.edu.et',N'$2b$11$H1krogxYdmr64mGGoiHpUuMjWaDN3WpzB37KA30WGkhqLifB1zp9u'),
(8,1,N'student5',N'0872/15',N'Ramadan Yusuf',N'student5@student.haramaya.edu.et',N'$2b$11$vqn0TMpZWtuz0.AbswYOV.YIYl2YtMbBG3At3c38iYHAnXNHO6lb6'),
(9,1,N'student6',N'1072/15',N'Yohannes Getaneh',N'student6@student.haramaya.edu.et',N'$2b$11$QNznTZwicL.hxs7Dhkz5VOwW1I7nmBfA4rJ.3a8L1VaE.EuCJWd7y');
SET IDENTITY_INSERT dbo.Users OFF;

SET IDENTITY_INSERT dbo.Exam ON;
INSERT dbo.Exam(ExamId,InstructorId,Title,Description,DurationMinutes,StartTime,Deadline,PassingMark,Status,IsResultsPublished) VALUES
(1,2,N'Event-Driven Programming Midterm',N'Covers events, delegates, handlers and the ASP.NET Core request pipeline. Answer all questions. You have one attempt.',45,DATEADD(DAY,-1,SYSUTCDATETIME()),DATEADD(DAY,30,SYSUTCDATETIME()),3,N'Published',0),
(2,2,N'Introduction to Databases Quiz',N'Short quiz on keys, normalization and SQL basics.',20,DATEADD(DAY,-14,SYSUTCDATETIME()),DATEADD(DAY,-7,SYSUTCDATETIME()),3,N'Published',1),
(3,3,N'Web Programming Practice Test',N'Draft exam on HTML, CSS and JavaScript fundamentals.',30,DATEADD(DAY,7,SYSUTCDATETIME()),DATEADD(DAY,14,SYSUTCDATETIME()),2,N'Draft',0);
SET IDENTITY_INSERT dbo.Exam OFF;

SET IDENTITY_INSERT dbo.Question ON;
INSERT dbo.Question(QuestionId,ExamId,QuestionText,QuestionType,Marks,DisplayOrder) VALUES
(1,1,N'In event-driven programming, what normally decides which code runs next?',N'MCQ',1,1),
(2,1,N'A C# delegate can be described as:',N'MCQ',1,2),
(3,1,N'An event handler is executed when the matching event is raised.',N'TrueFalse',1,3),
(4,1,N'Which ASP.NET Core component runs before a controller action and can short-circuit the request?',N'MCQ',1,4),
(5,1,N'In React, which hook is used to keep local component state?',N'MCQ',1,5),
(6,1,N'An HTTP 401 response means the request was authenticated and allowed.',N'TrueFalse',1,6),
(7,2,N'A primary key may contain NULL values.',N'TrueFalse',1,1),
(8,2,N'Which normal form removes transitive dependencies?',N'MCQ',1,2),
(9,2,N'Which SQL keyword combines rows from two tables on a related column?',N'MCQ',1,3),
(10,2,N'A foreign key enforces referential integrity.',N'TrueFalse',1,4),
(11,2,N'Which statement removes all rows that match a condition?',N'MCQ',1,5),
(12,3,N'HTML stands for HyperText Markup Language.',N'TrueFalse',1,1),
(13,3,N'Which CSS property changes text colour?',N'MCQ',1,2);
SET IDENTITY_INSERT dbo.Question OFF;

SET IDENTITY_INSERT dbo.QuestionOption ON;
INSERT dbo.QuestionOption(OptionId,QuestionId,OptionText,IsCorrect,DisplayOrder) VALUES
(1,1,N'The order of lines in the file',0,1),
(2,1,N'An event raised by a user or the system',1,2),
(3,1,N'A random scheduler',0,3),
(4,1,N'The compiler',0,4),
(5,2,N'A type-safe reference to a method',1,1),
(6,2,N'A database table',0,2),
(7,2,N'A CSS selector',0,3),
(8,2,N'A kind of loop',0,4),
(9,3,N'True',1,1),
(10,3,N'False',0,2),
(11,4,N'Middleware',1,1),
(12,4,N'A SQL index',0,2),
(13,4,N'A CSS file',0,3),
(14,4,N'The DNS server',0,4),
(15,5,N'useState',1,1),
(16,5,N'useRoute',0,2),
(17,5,N'useTable',0,3),
(18,5,N'useQuery()',0,4),
(19,6,N'True',0,1),
(20,6,N'False',1,2),
(21,7,N'True',0,1),
(22,7,N'False',1,2),
(23,8,N'First normal form',0,1),
(24,8,N'Second normal form',0,2),
(25,8,N'Third normal form',1,3),
(26,8,N'None of these',0,4),
(27,9,N'JOIN',1,1),
(28,9,N'SORT',0,2),
(29,9,N'MERGEALL',0,3),
(30,9,N'LINK',0,4),
(31,10,N'True',1,1),
(32,10,N'False',0,2),
(33,11,N'DELETE',1,1),
(34,11,N'DROP COLUMN',0,2),
(35,11,N'TRUNCATE DATABASE',0,3),
(36,11,N'REMOVE',0,4),
(37,12,N'True',1,1),
(38,12,N'False',0,2),
(39,13,N'color',1,1),
(40,13,N'font-weight',0,2),
(41,13,N'margin',0,3),
(42,13,N'display',0,4);
SET IDENTITY_INSERT dbo.QuestionOption OFF;

INSERT dbo.ExamAssignment(ExamId,StudentId) VALUES (1,4),(1,5),(1,6),(1,7),(1,8),(1,9),(2,4),(2,5),(2,6),(2,7);

SET IDENTITY_INSERT dbo.Attempt ON;
INSERT dbo.Attempt(AttemptId,ExamId,StudentId,StartedAt,SubmittedAt,SubmissionType) VALUES
(1,2,4,DATEADD(DAY,-10,SYSUTCDATETIME()),DATEADD(MINUTE,12,DATEADD(DAY,-10,SYSUTCDATETIME())),N'Manual'),
(2,2,5,DATEADD(DAY,-10,SYSUTCDATETIME()),DATEADD(MINUTE,12,DATEADD(DAY,-10,SYSUTCDATETIME())),N'Manual'),
(3,2,6,DATEADD(DAY,-10,SYSUTCDATETIME()),DATEADD(MINUTE,20,DATEADD(DAY,-10,SYSUTCDATETIME())),N'Automatic');
SET IDENTITY_INSERT dbo.Attempt OFF;

INSERT dbo.Answer(AttemptId,QuestionId,SelectedOptionId) VALUES
(1,7,22),
(1,8,25),
(1,9,27),
(1,10,31),
(1,11,33),
(2,7,22),
(2,8,25),
(2,9,27),
(2,10,32),
(2,11,34),
(3,7,21),
(3,8,25),
(3,9,28),
(3,10,32),
(3,11,33);

SET IDENTITY_INSERT dbo.Result ON;
INSERT dbo.Result(ResultId,AttemptId,ObtainedMarks,TotalMarks,IsPassed) VALUES
(1,1,5,5,1),
(2,2,3,5,1),
(3,3,2,5,0);
SET IDENTITY_INSERT dbo.Result OFF;

INSERT dbo.ActivityLog(UserId,AttemptId,ActivityType,Details) VALUES
(1,NULL,N'Login',N'Seed: administrator signed in'),
(2,NULL,N'Login',N'Seed: instructor signed in'),
(4,1,N'ExamStarted',N'Introduction to Databases Quiz'),
(4,1,N'ExamSubmitted',N'Manual submission'),
(6,3,N'FocusLost',N'Student left the exam window'),
(6,3,N'ExamSubmitted',N'Automatic submission when time expired');
INSERT dbo.ErrorLog(UserId,Source,ErrorMessage) VALUES
(NULL,N'POST /api/auth/login',N'Seed: example failed login attempt for unknown user');
GO

-- Quick checks (should return 3 roles, 9 users, 3 exams, 13 questions)
SELECT (SELECT COUNT(*) FROM dbo.Role) AS Roles, (SELECT COUNT(*) FROM dbo.Users) AS Users,
       (SELECT COUNT(*) FROM dbo.Exam) AS Exams, (SELECT COUNT(*) FROM dbo.Question) AS Questions;
GO
