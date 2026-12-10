/* ============================================================
   SportsUpDb  -  SQL Server (SSMS) schema for Sports-Up
   Safe to run more than once: every object is created only if
   it does not exist yet. Run the whole script in SSMS.
   ============================================================ */
IF DB_ID(N'SportsUpDb') IS NULL
    CREATE DATABASE SportsUpDb;
GO
USE SportsUpDb;
GO

/* ---------- Academic years ---------- */
IF OBJECT_ID(N'dbo.AcademicYears') IS NULL
CREATE TABLE dbo.AcademicYears (
    AcademicYearId INT IDENTITY(1,1) CONSTRAINT PK_AcademicYears PRIMARY KEY,
    Label          NVARCHAR(20) NOT NULL CONSTRAINT UQ_AcademicYears_Label UNIQUE,   -- e.g. 2026-2027
    IsCurrent      BIT NOT NULL CONSTRAINT DF_AcademicYears_IsCurrent DEFAULT 0
);
GO

/* ---------- Houses (CONM, UNIFIED, MEDTECH, ...) ---------- */
IF OBJECT_ID(N'dbo.Houses') IS NULL
CREATE TABLE dbo.Houses (
    HouseId  INT IDENTITY(1,1) CONSTRAINT PK_Houses PRIMARY KEY,
    Name     NVARCHAR(80)  NOT NULL CONSTRAINT UQ_Houses_Name UNIQUE,
    Color    NVARCHAR(20)  NULL,
    LogoUrl  NVARCHAR(300) NULL,
    Status   NVARCHAR(10)  NOT NULL CONSTRAINT DF_Houses_Status DEFAULT 'Active'
             CONSTRAINT CK_Houses_Status CHECK (Status IN ('Active','Inactive'))
);
GO

/* ---------- Login accounts ---------- */
IF OBJECT_ID(N'dbo.Users') IS NULL
CREATE TABLE dbo.Users (
    UserId       INT IDENTITY(1,1) CONSTRAINT PK_Users PRIMARY KEY,
    Username     NVARCHAR(60)  NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    Email        NVARCHAR(120) NULL,
    PasswordHash NVARCHAR(400) NOT NULL,
    Role         NVARCHAR(20)  NOT NULL
                 CONSTRAINT CK_Users_Role CHECK (Role IN ('Admin','SportsCoordinator','Student')),
    Status       NVARCHAR(10)  NOT NULL CONSTRAINT DF_Users_Status DEFAULT 'Active'
                 CONSTRAINT CK_Users_Status CHECK (Status IN ('Active','Inactive','Pending')),
    CreatedAt    DATETIME2     NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT SYSDATETIME()
);
GO

/* If dbo.Users already existed from your earlier tests, add the columns the app now needs. */
IF COL_LENGTH('dbo.Users', 'Email') IS NULL
    ALTER TABLE dbo.Users ADD Email NVARCHAR(120) NULL;
IF COL_LENGTH('dbo.Users', 'Status') IS NULL
    ALTER TABLE dbo.Users ADD Status NVARCHAR(10) NOT NULL CONSTRAINT DF_Users_Status2 DEFAULT 'Active';
IF COL_LENGTH('dbo.Users', 'CreatedAt') IS NULL
    ALTER TABLE dbo.Users ADD CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt2 DEFAULT SYSDATETIME();
GO

/* ---------- Students ---------- */
IF OBJECT_ID(N'dbo.Students') IS NULL
CREATE TABLE dbo.Students (
    Id            INT IDENTITY(1,1) CONSTRAINT PK_Students PRIMARY KEY,
    StudentNumber NVARCHAR(30) NOT NULL CONSTRAINT UQ_Students_Number UNIQUE,
    FirstName     NVARCHAR(60) NOT NULL,
    MiddleName    NVARCHAR(60) NULL,
    LastName      NVARCHAR(60) NOT NULL,
    Course        NVARCHAR(80) NULL,
    Department    NVARCHAR(80) NULL,
    HouseId       INT NULL CONSTRAINT FK_Students_Houses REFERENCES dbo.Houses(HouseId),
    UserId        INT NULL CONSTRAINT FK_Students_Users  REFERENCES dbo.Users(UserId)
);
GO

/* ---------- Sport categories and sports ---------- */
IF OBJECT_ID(N'dbo.SportCategories') IS NULL
CREATE TABLE dbo.SportCategories (
    CategoryId  INT IDENTITY(1,1) CONSTRAINT PK_SportCategories PRIMARY KEY,
    Name        NVARCHAR(80)  NOT NULL CONSTRAINT UQ_SportCategories_Name UNIQUE,
    Description NVARCHAR(300) NULL,
    Status      NVARCHAR(10)  NOT NULL CONSTRAINT DF_SportCategories_Status DEFAULT 'Active'
                CONSTRAINT CK_SportCategories_Status CHECK (Status IN ('Active','Inactive'))
);
GO

IF OBJECT_ID(N'dbo.Sports') IS NULL
CREATE TABLE dbo.Sports (
    SportId    INT IDENTITY(1,1) CONSTRAINT PK_Sports PRIMARY KEY,
    Name       NVARCHAR(80) NOT NULL CONSTRAINT UQ_Sports_Name UNIQUE,
    CategoryId INT NOT NULL CONSTRAINT FK_Sports_Categories REFERENCES dbo.SportCategories(CategoryId),
    Format     NVARCHAR(40) NULL,                  -- e.g. 5 vs 5
    Platform   NVARCHAR(10) NULL CONSTRAINT CK_Sports_Platform CHECK (Platform IN ('Mobile','PC') OR Platform IS NULL),
    Status     NVARCHAR(10) NOT NULL CONSTRAINT DF_Sports_Status DEFAULT 'Active'
               CONSTRAINT CK_Sports_Status CHECK (Status IN ('Active','Inactive'))
);
GO

/* ---------- Sports coordinators ---------- */
IF OBJECT_ID(N'dbo.SportsCoordinators') IS NULL
CREATE TABLE dbo.SportsCoordinators (
    CoordinatorId INT IDENTITY(1,1) CONSTRAINT PK_SportsCoordinators PRIMARY KEY,
    UserId        INT NOT NULL CONSTRAINT UQ_SportsCoordinators_User UNIQUE
                  CONSTRAINT FK_SportsCoordinators_Users REFERENCES dbo.Users(UserId),
    Name          NVARCHAR(120) NOT NULL,
    Email         NVARCHAR(120) NULL,
    HouseId       INT NOT NULL CONSTRAINT FK_SportsCoordinators_Houses REFERENCES dbo.Houses(HouseId),
    Status        NVARCHAR(10) NOT NULL CONSTRAINT DF_SportsCoordinators_Status DEFAULT 'Active'
                  CONSTRAINT CK_SportsCoordinators_Status CHECK (Status IN ('Active','Inactive'))
);
GO

/* one ACTIVE coordinator per house */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_SportsCoordinators_ActiveHouse')
CREATE UNIQUE INDEX UX_SportsCoordinators_ActiveHouse
    ON dbo.SportsCoordinators(HouseId) WHERE Status = 'Active';
GO

IF OBJECT_ID(N'dbo.CoordinatorSports') IS NULL
CREATE TABLE dbo.CoordinatorSports (
    CoordinatorId INT NOT NULL CONSTRAINT FK_CoordinatorSports_Coordinators
                  REFERENCES dbo.SportsCoordinators(CoordinatorId) ON DELETE CASCADE,
    SportId       INT NOT NULL CONSTRAINT FK_CoordinatorSports_Sports REFERENCES dbo.Sports(SportId),
    CONSTRAINT PK_CoordinatorSports PRIMARY KEY (CoordinatorId, SportId)
);
GO

/* ---------- Registrations ---------- */
IF OBJECT_ID(N'dbo.Registrations') IS NULL
CREATE TABLE dbo.Registrations (
    RegistrationId INT IDENTITY(1,1) CONSTRAINT PK_Registrations PRIMARY KEY,
    StudentId      INT NOT NULL CONSTRAINT FK_Registrations_Students REFERENCES dbo.Students(Id),
    SportId        INT NOT NULL CONSTRAINT FK_Registrations_Sports   REFERENCES dbo.Sports(SportId),
    Category       NVARCHAR(10) NOT NULL CONSTRAINT DF_Registrations_Category DEFAULT 'Open'
                   CONSTRAINT CK_Registrations_Category CHECK (Category IN ('Boys','Girls','Mixed','Open')),
    Status         NVARCHAR(10) NOT NULL CONSTRAINT DF_Registrations_Status DEFAULT 'Pending'
                   CONSTRAINT CK_Registrations_Status CHECK (Status IN ('Pending','Approved','Declined')),
    RegisteredAt   DATETIME2 NOT NULL CONSTRAINT DF_Registrations_RegisteredAt DEFAULT SYSDATETIME(),
    ReviewedAt     DATETIME2 NULL,
    CONSTRAINT UQ_Registrations_StudentSport UNIQUE (StudentId, SportId)
);
GO

/* ---------- Match schedules and results ---------- */
IF OBJECT_ID(N'dbo.MatchSchedules') IS NULL
CREATE TABLE dbo.MatchSchedules (
    MatchId     INT IDENTITY(1,1) CONSTRAINT PK_MatchSchedules PRIMARY KEY,
    SportId     INT NOT NULL CONSTRAINT FK_MatchSchedules_Sports REFERENCES dbo.Sports(SportId),
    HomeHouseId INT NOT NULL CONSTRAINT FK_MatchSchedules_Home REFERENCES dbo.Houses(HouseId),
    AwayHouseId INT NOT NULL CONSTRAINT FK_MatchSchedules_Away REFERENCES dbo.Houses(HouseId),
    MatchDate   DATE NOT NULL,
    StartTime   TIME(0) NOT NULL,
    EndTime     TIME(0) NULL,
    Venue       NVARCHAR(80) NULL,
    Category    NVARCHAR(10) NULL,
    Status      NVARCHAR(10) NOT NULL CONSTRAINT DF_MatchSchedules_Status DEFAULT 'Scheduled'
                CONSTRAINT CK_MatchSchedules_Status CHECK (Status IN ('Scheduled','Ongoing','Completed','Cancelled')),
    CONSTRAINT CK_MatchSchedules_Teams CHECK (HomeHouseId <> AwayHouseId)
);
GO

IF OBJECT_ID(N'dbo.MatchResults') IS NULL
CREATE TABLE dbo.MatchResults (
    ResultId      INT IDENTITY(1,1) CONSTRAINT PK_MatchResults PRIMARY KEY,
    MatchId       INT NOT NULL CONSTRAINT UQ_MatchResults_Match UNIQUE
                  CONSTRAINT FK_MatchResults_Matches REFERENCES dbo.MatchSchedules(MatchId) ON DELETE CASCADE,
    HomeScore     INT NOT NULL CONSTRAINT CK_MatchResults_Home CHECK (HomeScore >= 0),
    AwayScore     INT NOT NULL CONSTRAINT CK_MatchResults_Away CHECK (AwayScore >= 0),
    WinnerHouseId INT NULL CONSTRAINT FK_MatchResults_Winner REFERENCES dbo.Houses(HouseId),
    Status        NVARCHAR(10) NOT NULL CONSTRAINT DF_MatchResults_Status DEFAULT 'Pending'
                  CONSTRAINT CK_MatchResults_Status CHECK (Status IN ('Pending','Confirmed','Rejected')),
    SubmittedById INT NULL CONSTRAINT FK_MatchResults_Coordinator REFERENCES dbo.SportsCoordinators(CoordinatorId),
    SubmittedAt   DATETIME2 NOT NULL CONSTRAINT DF_MatchResults_SubmittedAt DEFAULT SYSDATETIME(),
    ConfirmedAt   DATETIME2 NULL
);
GO

/* final standing per sport (1st, 2nd, 3rd ...) */
IF OBJECT_ID(N'dbo.SportPlacements') IS NULL
CREATE TABLE dbo.SportPlacements (
    SportId INT NOT NULL CONSTRAINT FK_SportPlacements_Sports REFERENCES dbo.Sports(SportId),
    HouseId INT NOT NULL CONSTRAINT FK_SportPlacements_Houses REFERENCES dbo.Houses(HouseId),
    Place   INT NOT NULL CONSTRAINT CK_SportPlacements_Place CHECK (Place BETWEEN 1 AND 10),
    CONSTRAINT PK_SportPlacements PRIMARY KEY (SportId, HouseId)
);
GO

/* ---------- Announcements (coordinators submit, admin reviews) ----------
   Matches the columns the existing AnnouncementService already queries,
   so the announcement pages keep working without code changes. */
IF OBJECT_ID(N'dbo.CoordinatorAnnouncements') IS NULL
CREATE TABLE dbo.CoordinatorAnnouncements (
    Id          INT IDENTITY(1,1) CONSTRAINT PK_CoordinatorAnnouncements PRIMARY KEY,
    Title       NVARCHAR(150) NOT NULL,
    Body        NVARCHAR(MAX) NOT NULL,
    Sport       NVARCHAR(80)  NOT NULL,
    Coordinator NVARCHAR(120) NOT NULL,
    House       NVARCHAR(80)  NOT NULL,
    Audience    NVARCHAR(30)  NOT NULL CONSTRAINT DF_CoordAnn_Audience DEFAULT 'All students',
    Status      NVARCHAR(30)  NOT NULL CONSTRAINT DF_CoordAnn_Status DEFAULT 'Pending review'
                CONSTRAINT CK_CoordAnn_Status CHECK (Status IN ('Pending review','Approved','Changes requested')),
    Feedback    NVARCHAR(500) NULL,
    CreatedAt   DATETIME2     NOT NULL CONSTRAINT DF_CoordAnn_CreatedAt DEFAULT SYSDATETIME(),
    EventDate   DATE          NULL,
    StartTime   TIME(0)       NULL,
    EndTime     TIME(0)       NULL,
    Venue       NVARCHAR(80)  NULL,
    Category    NVARCHAR(10)  NULL,
    EventType   NVARCHAR(20)  NULL,
    Home        NVARCHAR(80)  NULL,
    Away        NVARCHAR(80)  NULL
);
GO

/* ---------- System settings (key / value) ---------- */
IF OBJECT_ID(N'dbo.SystemSettings') IS NULL
CREATE TABLE dbo.SystemSettings (
    SettingKey   NVARCHAR(60)  NOT NULL CONSTRAINT PK_SystemSettings PRIMARY KEY,
    SettingValue NVARCHAR(300) NULL
);
GO

/* ---------- Starting data (lookups only; no fake students or matches) ---------- */
IF NOT EXISTS (SELECT 1 FROM dbo.AcademicYears)
    INSERT dbo.AcademicYears (Label, IsCurrent) VALUES (N'2026-2027', 1), (N'2025-2026', 0);

IF NOT EXISTS (SELECT 1 FROM dbo.Houses)
    INSERT dbo.Houses (Name) VALUES (N'CONM'), (N'UNIFIED'), (N'MEDTECH'), (N'CAMS'), (N'IS');

IF NOT EXISTS (SELECT 1 FROM dbo.SportCategories)
    INSERT dbo.SportCategories (Name, Description) VALUES
        (N'Team Sports', N'Basketball, volleyball and other team games'),
        (N'Individual Sports', N'Chess, athletics and other solo events'),
        (N'Esports', N'Mobile and PC competitive games');

/* The first Admin account is created by the app on first start
   (see Data/DbSeeder.cs) because the password must be hashed by ASP.NET. */
GO

/* ============================================================
   UPGRADE 2  -  student approval + result review workflow
   Safe to run more than once.
   ============================================================ */

/* ---- Users: full name and the new "Declined" status ---- */
IF COL_LENGTH('dbo.Users', 'FullName') IS NULL
    ALTER TABLE dbo.Users ADD FullName NVARCHAR(120) NULL;
GO
IF OBJECT_ID(N'dbo.CK_Users_Status') IS NOT NULL
    ALTER TABLE dbo.Users DROP CONSTRAINT CK_Users_Status;
GO
ALTER TABLE dbo.Users ADD CONSTRAINT CK_Users_Status
    CHECK (Status IN ('Pending','Active','Inactive','Declined'));
GO

/* ---- One-time fix: students that were already in the table could sign in
        without approval. Put them back to Pending so the Admin approves them.
        Admin and coordinator accounts are not touched. ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE SettingKey = N'Migration.StudentApproval')
BEGIN
    UPDATE dbo.Users SET Status = 'Pending' WHERE Role = 'Student';
    INSERT dbo.SystemSettings (SettingKey, SettingValue) VALUES (N'Migration.StudentApproval', N'done');
END
GO

/* ---- Match results: notes, admin feedback and the "Returned" status ---- */
IF COL_LENGTH('dbo.MatchResults', 'Notes') IS NULL
    ALTER TABLE dbo.MatchResults ADD Notes NVARCHAR(500) NULL;
IF COL_LENGTH('dbo.MatchResults', 'Feedback') IS NULL
    ALTER TABLE dbo.MatchResults ADD Feedback NVARCHAR(500) NULL;
GO
IF OBJECT_ID(N'dbo.CK_MatchResults_Status') IS NOT NULL
    ALTER TABLE dbo.MatchResults DROP CONSTRAINT CK_MatchResults_Status;
GO
UPDATE dbo.MatchResults SET Status = 'Returned' WHERE Status = 'Rejected';
ALTER TABLE dbo.MatchResults ADD CONSTRAINT CK_MatchResults_Status
    CHECK (Status IN ('Pending','Confirmed','Returned'));
GO

/* ---- Scoring rules used by the leaderboard (edit the values to change them) ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE SettingKey = N'Points.Win')
    INSERT dbo.SystemSettings (SettingKey, SettingValue) VALUES (N'Points.Win', N'3');
IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE SettingKey = N'Points.Draw')
    INSERT dbo.SystemSettings (SettingKey, SettingValue) VALUES (N'Points.Draw', N'1');
IF NOT EXISTS (SELECT 1 FROM dbo.SystemSettings WHERE SettingKey = N'Points.Loss')
    INSERT dbo.SystemSettings (SettingKey, SettingValue) VALUES (N'Points.Loss', N'0');
GO
