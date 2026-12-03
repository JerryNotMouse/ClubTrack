-- Run on SQL Server using SSMS (Execute) or sqlcmd with -b.
-- The application validates the original password length and stores only the hash.
USE [master];
GO

IF DB_ID(N'ClubTrack') IS NULL
    CREATE DATABASE [ClubTrack];
GO

USE [ClubTrack];
GO

SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.Admin', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Admin (
        AdminID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT PK_Admin PRIMARY KEY,
        PhoneNum varchar(11) NOT NULL,
        Email varchar(50) NOT NULL CONSTRAINT UQ_Admin_Email UNIQUE,
        [Password] varchar(300) NOT NULL,
        CONSTRAINT CK_Admin_ID CHECK (
            AdminID COLLATE Latin1_General_100_BIN2 LIKE 'ADM[0-9][0-9][0-9]%'
            AND SUBSTRING(AdminID, 4, 7) COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'
            AND DATALENGTH(AdminID) = LEN(AdminID)
        ),
        CONSTRAINT CK_Admin_Phone CHECK (
            DATALENGTH(PhoneNum) IN (10, 11) AND DATALENGTH(PhoneNum) = LEN(PhoneNum)
            AND PhoneNum COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'
        ),
        CONSTRAINT CK_Admin_Email CHECK (
            Email LIKE '_%@_%._%' AND Email NOT LIKE '%@%@%'
            AND Email NOT LIKE '%[ ' + CHAR(9) + CHAR(10) + CHAR(13) + ']%'
            AND DATALENGTH(Email) = LEN(Email)
        ),
        CONSTRAINT CK_Admin_Password CHECK (LEN(LTRIM([Password])) > 0)
    );
END;

IF OBJECT_ID(N'dbo.Student', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Student (
        StudentID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT PK_Student PRIMARY KEY,
        AdminID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL,
        PhoneNum varchar(11) NOT NULL,
        StudentName varchar(50) NOT NULL,
        Email varchar(50) NOT NULL CONSTRAINT UQ_Student_Email UNIQUE,
        Programme varchar(5) NOT NULL,
        [Password] varchar(300) NOT NULL,
        CONSTRAINT FK_Student_Admin FOREIGN KEY (AdminID) REFERENCES dbo.Admin (AdminID),
        CONSTRAINT CK_Student_ID CHECK (
            DATALENGTH(StudentID) = 10 AND StudentID COLLATE Latin1_General_100_BIN2
                LIKE '2[0-9]PMD[0-9][0-9][0-9][0-9][0-9]'
        ),
        CONSTRAINT CK_Student_Phone CHECK (
            DATALENGTH(PhoneNum) IN (10, 11) AND DATALENGTH(PhoneNum) = LEN(PhoneNum)
            AND PhoneNum COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'
        ),
        CONSTRAINT CK_Student_Name CHECK (LEN(LTRIM(StudentName)) > 0),
        CONSTRAINT CK_Student_Email CHECK (
            Email LIKE '_%@_%._%' AND Email NOT LIKE '%@%@%'
            AND Email NOT LIKE '%[ ' + CHAR(9) + CHAR(10) + CHAR(13) + ']%'
            AND DATALENGTH(Email) = LEN(Email)
        ),
        CONSTRAINT CK_Student_Programme CHECK (
            Programme COLLATE Latin1_General_100_BIN2 LIKE '[A-Z]%'
            AND Programme COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^A-Z0-9]%'
            AND DATALENGTH(Programme) = LEN(Programme)
        ),
        CONSTRAINT CK_Student_Password CHECK (LEN(LTRIM([Password])) > 0)
    );
    CREATE INDEX IX_Student_AdminID ON dbo.Student (AdminID);
END;

IF OBJECT_ID(N'dbo.Club', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Club (
        ClubID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT PK_Club PRIMARY KEY,
        AdminID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL,
        ClubName varchar(100) NOT NULL CONSTRAINT UQ_Club_Name UNIQUE,
        SuperAdvisor varchar(50) NOT NULL,
        Email varchar(50) COLLATE Latin1_General_100_CI_AS NULL,
        [Description] varchar(300) NOT NULL,
        [Password] varchar(300) NOT NULL,
        CONSTRAINT FK_Club_Admin FOREIGN KEY (AdminID) REFERENCES dbo.Admin (AdminID),
        CONSTRAINT CK_Club_ID CHECK (
            ClubID COLLATE Latin1_General_100_BIN2 LIKE 'CLB[0-9][0-9][0-9]%'
            AND SUBSTRING(ClubID, 4, 7) COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'
            AND DATALENGTH(ClubID) = LEN(ClubID)
        ),
        CONSTRAINT CK_Club_Name CHECK (LEN(LTRIM(ClubName)) > 0),
        CONSTRAINT CK_Club_Advisor CHECK (LEN(LTRIM(SuperAdvisor)) > 0),
        CONSTRAINT CK_Club_Description CHECK (LEN(LTRIM([Description])) > 0),
        CONSTRAINT CK_Club_Password CHECK (LEN(LTRIM([Password])) > 0)
    );
    CREATE INDEX IX_Club_AdminID ON dbo.Club (AdminID);
END;

IF COL_LENGTH(N'dbo.Club', N'Email') IS NULL
    ALTER TABLE dbo.Club ADD Email varchar(50) COLLATE Latin1_General_100_CI_AS NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Club') AND name = N'IX_Club_Email')
    EXEC(N'CREATE UNIQUE INDEX IX_Club_Email ON dbo.Club (Email) WHERE Email IS NOT NULL;');

IF OBJECT_ID(N'dbo.ClubEvent', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ClubEvent (
        ClubEventID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT PK_ClubEvent PRIMARY KEY,
        ClubID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL,
        Title varchar(100) NOT NULL,
        Venue varchar(100) NOT NULL,
        EventDate date NOT NULL,
        EndDate date NULL,
        StartTime time(0) NOT NULL,
        EndTime time(0) NOT NULL,
        RegistrationDeadline date NOT NULL,
        Capacity int NOT NULL,
        [Description] varchar(300) NOT NULL,
        CONSTRAINT FK_ClubEvent_Club FOREIGN KEY (ClubID) REFERENCES dbo.Club (ClubID),
        CONSTRAINT CK_ClubEvent_ID CHECK (
            ClubEventID COLLATE Latin1_General_100_BIN2 LIKE 'EVT[0-9][0-9][0-9]%'
            AND SUBSTRING(ClubEventID, 4, 7) COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'
            AND DATALENGTH(ClubEventID) = LEN(ClubEventID)
        ),
        CONSTRAINT CK_ClubEvent_Title CHECK (LEN(LTRIM(Title)) > 0),
        CONSTRAINT CK_ClubEvent_Venue CHECK (LEN(LTRIM(Venue)) > 0),
        CONSTRAINT CK_ClubEvent_Deadline CHECK (RegistrationDeadline <= EventDate),
        CONSTRAINT CK_ClubEvent_Capacity CHECK (Capacity > 0),
        CONSTRAINT CK_ClubEvent_Description CHECK (LEN(LTRIM([Description])) > 0)
    );
    CREATE INDEX IX_ClubEvent_ClubID ON dbo.ClubEvent (ClubID);
END;

-- Existing events with no EndDate are same-day events.
IF COL_LENGTH(N'dbo.ClubEvent', N'EndDate') IS NULL
    ALTER TABLE dbo.ClubEvent ADD EndDate date NULL;

IF OBJECT_ID(N'dbo.CK_ClubEvent_Times', N'C') IS NOT NULL
    ALTER TABLE dbo.ClubEvent DROP CONSTRAINT CK_ClubEvent_Times;
EXEC(N'ALTER TABLE dbo.ClubEvent ADD CONSTRAINT CK_ClubEvent_Times CHECK (
    (COALESCE(EndDate, EventDate) > EventDate OR (COALESCE(EndDate, EventDate) = EventDate AND EndTime > StartTime))
    AND DATEPART(SECOND, StartTime) = 0 AND DATEPART(SECOND, EndTime) = 0
);');

IF OBJECT_ID(N'dbo.Registration', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Registration (
        RegistrationID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT PK_Registration PRIMARY KEY,
        StudentID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL,
        ClubEventID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL,
        RegisteredAt datetime2(0) NOT NULL CONSTRAINT DF_Registration_RegisteredAt DEFAULT CURRENT_TIMESTAMP,
        CONSTRAINT FK_Registration_Student FOREIGN KEY (StudentID) REFERENCES dbo.Student (StudentID),
        CONSTRAINT FK_Registration_ClubEvent FOREIGN KEY (ClubEventID) REFERENCES dbo.ClubEvent (ClubEventID),
        CONSTRAINT UQ_Registration_Event_Student UNIQUE (ClubEventID, StudentID),
        CONSTRAINT CK_Registration_ID CHECK (
            RegistrationID COLLATE Latin1_General_100_BIN2 LIKE 'REG[0-9][0-9][0-9]%'
            AND SUBSTRING(RegistrationID, 4, 7) COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'
            AND DATALENGTH(RegistrationID) = LEN(RegistrationID)
        )
    );
    CREATE INDEX IX_Registration_StudentID ON dbo.Registration (StudentID);
END;

IF OBJECT_ID(N'dbo.Attendance', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Attendance (
        AttendanceID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT PK_Attendance PRIMARY KEY,
        RegistrationID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT UQ_Attendance_Registration UNIQUE,
        [Status] varchar(7) NOT NULL,
        RecordedAt datetime2(0) NOT NULL CONSTRAINT DF_Attendance_RecordedAt DEFAULT CURRENT_TIMESTAMP,
        CONSTRAINT FK_Attendance_Registration FOREIGN KEY (RegistrationID) REFERENCES dbo.Registration (RegistrationID),
        CONSTRAINT CK_Attendance_ID CHECK (
            AttendanceID COLLATE Latin1_General_100_BIN2 LIKE 'ATT[0-9][0-9][0-9]%'
            AND SUBSTRING(AttendanceID, 4, 7) COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'
            AND DATALENGTH(AttendanceID) = LEN(AttendanceID)
        ),
        CONSTRAINT CK_Attendance_Status CHECK (
            [Status] COLLATE Latin1_General_100_BIN2 IN ('Present', 'Absent')
            AND DATALENGTH([Status]) = LEN([Status])
        )
    );
END;

IF OBJECT_ID(N'dbo.Feedback', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Feedback (
        FeedbackID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT PK_Feedback PRIMARY KEY,
        RegistrationID varchar(10) COLLATE Latin1_General_100_BIN2 NOT NULL CONSTRAINT UQ_Feedback_Registration UNIQUE,
        Rating int NOT NULL,
        Comment varchar(300) NULL,
        SubmittedAt datetime2(0) NOT NULL CONSTRAINT DF_Feedback_SubmittedAt DEFAULT CURRENT_TIMESTAMP,
        CONSTRAINT FK_Feedback_Registration FOREIGN KEY (RegistrationID) REFERENCES dbo.Registration (RegistrationID),
        CONSTRAINT CK_Feedback_ID CHECK (
            FeedbackID COLLATE Latin1_General_100_BIN2 LIKE 'FDB[0-9][0-9][0-9]%'
            AND SUBSTRING(FeedbackID, 4, 7) COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9]%'
            AND DATALENGTH(FeedbackID) = LEN(FeedbackID)
        ),
        CONSTRAINT CK_Feedback_Rating CHECK (Rating BETWEEN 1 AND 5)
    );
END;
GO

CREATE OR ALTER TRIGGER dbo.TR_ClubEvent_Validate
ON dbo.ClubEvent
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1 FROM inserted AS e
        LEFT JOIN deleted AS old ON old.ClubEventID = e.ClubEventID
        WHERE old.ClubEventID IS NULL
          AND (e.EventDate < CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'Singapore Standard Time' AS date)
            OR e.RegistrationDeadline < CAST(SYSDATETIMEOFFSET() AT TIME ZONE 'Singapore Standard Time' AS date))
    )
        THROW 51001, 'New events and their registration deadlines cannot be in the past.', 1;

    IF EXISTS (
        SELECT 1 FROM inserted AS e
        CROSS APPLY (
            SELECT COUNT_BIG(*) AS Total, MAX(r.RegisteredAt) AS LastRegisteredAt
            FROM dbo.Registration AS r WITH (HOLDLOCK)
            WHERE r.ClubEventID = e.ClubEventID
        ) AS registrations
        WHERE registrations.Total > e.Capacity
           OR CAST(registrations.LastRegisteredAt AS date) > e.RegistrationDeadline
    )
        THROW 51002, 'Existing registrations exceed the event capacity or deadline.', 1;

    IF EXISTS (
        SELECT 1 FROM inserted AS e
        JOIN dbo.Registration AS r WITH (HOLDLOCK) ON r.ClubEventID = e.ClubEventID
        LEFT JOIN dbo.Attendance AS a WITH (HOLDLOCK) ON a.RegistrationID = r.RegistrationID
        LEFT JOIN dbo.Feedback AS f WITH (HOLDLOCK) ON f.RegistrationID = r.RegistrationID
        WHERE a.RecordedAt < DATEADD(SECOND, DATEDIFF(SECOND, '00:00:00', e.StartTime), CAST(e.EventDate AS datetime2(0)))
           OR f.SubmittedAt < DATEADD(SECOND, DATEDIFF(SECOND, '00:00:00', e.EndTime), CAST(COALESCE(e.EndDate, e.EventDate) AS datetime2(0)))
    )
        THROW 51003, 'The event schedule conflicts with existing attendance or feedback.', 1;
END;
GO

CREATE OR ALTER TRIGGER dbo.TR_Registration_Validate
ON dbo.Registration
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Lock the parent event while evaluating the deadline and remaining capacity.
    IF EXISTS (
        SELECT 1 FROM inserted AS r
        JOIN dbo.ClubEvent AS e WITH (UPDLOCK, HOLDLOCK) ON e.ClubEventID = r.ClubEventID
        WHERE CAST(r.RegisteredAt AS date) > e.RegistrationDeadline
    )
        THROW 51004, 'The registration deadline has passed.', 1;

    IF EXISTS (
        SELECT 1
        FROM (SELECT DISTINCT ClubEventID FROM inserted) AS affected
        JOIN dbo.ClubEvent AS e WITH (UPDLOCK, HOLDLOCK) ON e.ClubEventID = affected.ClubEventID
        WHERE e.Capacity < (
            SELECT COUNT_BIG(*) FROM dbo.Registration AS r WITH (HOLDLOCK)
            WHERE r.ClubEventID = e.ClubEventID
        )
    )
        THROW 51005, 'The event capacity has been reached.', 1;

    IF UPDATE(ClubEventID) AND EXISTS (
        SELECT 1 FROM inserted AS r
        JOIN dbo.ClubEvent AS e ON e.ClubEventID = r.ClubEventID
        LEFT JOIN dbo.Attendance AS a WITH (HOLDLOCK) ON a.RegistrationID = r.RegistrationID
        LEFT JOIN dbo.Feedback AS f WITH (HOLDLOCK) ON f.RegistrationID = r.RegistrationID
        WHERE a.RecordedAt < DATEADD(SECOND, DATEDIFF(SECOND, '00:00:00', e.StartTime), CAST(e.EventDate AS datetime2(0)))
           OR f.SubmittedAt < DATEADD(SECOND, DATEDIFF(SECOND, '00:00:00', e.EndTime), CAST(COALESCE(e.EndDate, e.EventDate) AS datetime2(0)))
    )
        THROW 51006, 'The registration conflicts with existing attendance or feedback.', 1;
END;
GO

CREATE OR ALTER TRIGGER dbo.TR_Attendance_Validate
ON dbo.Attendance
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1 FROM inserted AS a
        JOIN dbo.Registration AS r WITH (HOLDLOCK) ON r.RegistrationID = a.RegistrationID
        JOIN dbo.ClubEvent AS e WITH (HOLDLOCK) ON e.ClubEventID = r.ClubEventID
        WHERE a.RecordedAt < DATEADD(SECOND, DATEDIFF(SECOND, '00:00:00', e.StartTime), CAST(e.EventDate AS datetime2(0)))
    )
        THROW 51007, 'Attendance can only be recorded at or after the start of the event.', 1;

    IF EXISTS (
        SELECT 1 FROM deleted AS old
        JOIN dbo.Feedback AS f WITH (HOLDLOCK) ON f.RegistrationID = old.RegistrationID
        LEFT JOIN dbo.Attendance AS a ON a.RegistrationID = old.RegistrationID
        WHERE a.RegistrationID IS NULL OR a.[Status] <> 'Present'
    )
        THROW 51008, 'Existing feedback requires attendance marked Present.', 1;
END;
GO

CREATE OR ALTER TRIGGER dbo.TR_Feedback_Validate
ON dbo.Feedback
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1 FROM inserted AS f
        JOIN dbo.Registration AS r WITH (HOLDLOCK) ON r.RegistrationID = f.RegistrationID
        JOIN dbo.ClubEvent AS e WITH (HOLDLOCK) ON e.ClubEventID = r.ClubEventID
        LEFT JOIN dbo.Attendance AS a WITH (HOLDLOCK) ON a.RegistrationID = r.RegistrationID
        WHERE a.RegistrationID IS NULL OR a.[Status] <> 'Present'
           OR f.SubmittedAt < DATEADD(SECOND, DATEDIFF(SECOND, '00:00:00', e.EndTime), CAST(COALESCE(e.EndDate, e.EventDate) AS datetime2(0)))
    )
        THROW 51009, 'Feedback requires attendance marked Present and can only be submitted after the event ends.', 1;
END;
GO

COMMIT TRANSACTION;
GO
