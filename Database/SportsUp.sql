/* =====================================================================
   SPORTS-UP database (SQL Server). Run this whole file once in SSMS or
   Visual Studio's SQL Server Object Explorer. It is safe to re-run.
   The demo student login is created automatically when the app starts
   (the app hashes the password, so it cannot be inserted from this script):
     student: juan.delacruz@sportsup.edu.ph / Student@123
   ===================================================================== */
IF DB_ID('SportsUPDb') IS NULL CREATE DATABASE SportsUPDb;
GO
USE SportsUPDb;
GO

IF OBJECT_ID('dbo.Houses') IS NULL
CREATE TABLE dbo.Houses (
    Id    INT IDENTITY(1,1) PRIMARY KEY,
    Name  NVARCHAR(60) NOT NULL UNIQUE,
    Color NVARCHAR(9)  NOT NULL DEFAULT '#6D4FE0'
);

IF OBJECT_ID('dbo.Users') IS NULL
CREATE TABLE dbo.Users (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    Username     NVARCHAR(60)  NOT NULL UNIQUE,
    Email        NVARCHAR(120) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(400) NOT NULL,
    Role         NVARCHAR(20)  NOT NULL      -- 'Admin' or 'Student'
);

IF OBJECT_ID('dbo.Students') IS NULL
CREATE TABLE dbo.Students (
    Id         INT IDENTITY(1,1) PRIMARY KEY,
    UserId     INT NULL REFERENCES dbo.Users(Id),   -- null = student has no login yet
    StudentId  NVARCHAR(20)  NOT NULL UNIQUE,       -- school ID number
    FirstName  NVARCHAR(60)  NOT NULL,
    MiddleName NVARCHAR(60)  NOT NULL DEFAULT '',
    LastName   NVARCHAR(60)  NOT NULL,
    Course     NVARCHAR(100) NOT NULL,              -- shown as "Program"
    Department NVARCHAR(100) NOT NULL DEFAULT '',
    YearLevel  INT NOT NULL DEFAULT 1,
    HouseId    INT NOT NULL REFERENCES dbo.Houses(Id)
);

IF OBJECT_ID('dbo.Sports') IS NULL
CREATE TABLE dbo.Sports (
    Id       INT IDENTITY(1,1) PRIMARY KEY,
    Name     NVARCHAR(80) NOT NULL UNIQUE,
    Type     NVARCHAR(20) NOT NULL DEFAULT 'Team',  -- 'Team' or 'Individual'
    IsEsport BIT NOT NULL DEFAULT 0,
    IsActive BIT NOT NULL DEFAULT 1
);

IF OBJECT_ID('dbo.SportCategories') IS NULL
CREATE TABLE dbo.SportCategories (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Name        NVARCHAR(60)  NOT NULL UNIQUE,
    Description NVARCHAR(200) NOT NULL DEFAULT '',
    IsActive    BIT NOT NULL DEFAULT 1
);

IF OBJECT_ID('dbo.Teams') IS NULL
CREATE TABLE dbo.Teams (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    Name            NVARCHAR(100) NOT NULL,
    SportId         INT NOT NULL REFERENCES dbo.Sports(Id),
    SportCategoryId INT NOT NULL REFERENCES dbo.SportCategories(Id),
    HouseId         INT NOT NULL REFERENCES dbo.Houses(Id),
    CONSTRAINT UQ_Teams UNIQUE (SportId, SportCategoryId, HouseId)
);

IF OBJECT_ID('dbo.TeamMembers') IS NULL
CREATE TABLE dbo.TeamMembers (
    Id        INT IDENTITY(1,1) PRIMARY KEY,
    TeamId    INT NOT NULL REFERENCES dbo.Teams(Id),
    StudentId INT NOT NULL REFERENCES dbo.Students(Id),
    Role      NVARCHAR(20) NOT NULL DEFAULT 'Member',   -- 'Captain' or 'Member'
    CONSTRAINT UQ_TeamMembers UNIQUE (TeamId, StudentId)
);

IF OBJECT_ID('dbo.Registrations') IS NULL
CREATE TABLE dbo.Registrations (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    StudentId       INT NOT NULL REFERENCES dbo.Students(Id),
    SportId         INT NOT NULL REFERENCES dbo.Sports(Id),
    SportCategoryId INT NOT NULL REFERENCES dbo.SportCategories(Id),
    TeamId          INT NULL REFERENCES dbo.Teams(Id),
    Status          NVARCHAR(20) NOT NULL DEFAULT 'Pending'
                    CHECK (Status IN ('Pending','Approved','Rejected')),
    Remarks         NVARCHAR(200) NULL,
    CreatedAt       DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);

IF OBJECT_ID('dbo.MatchSchedules') IS NULL
CREATE TABLE dbo.MatchSchedules (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    SportId         INT NOT NULL REFERENCES dbo.Sports(Id),
    SportCategoryId INT NOT NULL REFERENCES dbo.SportCategories(Id),
    HomeHouseId     INT NOT NULL REFERENCES dbo.Houses(Id),
    AwayHouseId     INT NOT NULL REFERENCES dbo.Houses(Id),
    ScheduledAt     DATETIME2 NOT NULL,
    Venue           NVARCHAR(100) NOT NULL,
    Round           NVARCHAR(40) NULL,
    Status          NVARCHAR(20) NOT NULL DEFAULT 'Upcoming'   -- 'Upcoming' or 'Completed'
);

IF OBJECT_ID('dbo.MatchResults') IS NULL
CREATE TABLE dbo.MatchResults (
    Id              INT IDENTITY(1,1) PRIMARY KEY,
    MatchScheduleId INT NOT NULL UNIQUE REFERENCES dbo.MatchSchedules(Id),
    HomeScore       INT NOT NULL,
    AwayScore       INT NOT NULL
);

IF OBJECT_ID('dbo.HouseStandings') IS NULL
CREATE TABLE dbo.HouseStandings (
    Id      INT IDENTITY(1,1) PRIMARY KEY,
    HouseId INT NOT NULL UNIQUE REFERENCES dbo.Houses(Id),
    Gold    INT NOT NULL DEFAULT 0,
    Silver  INT NOT NULL DEFAULT 0,
    Bronze  INT NOT NULL DEFAULT 0,
    Points  INT NOT NULL DEFAULT 0
);

IF OBJECT_ID('dbo.Announcements') IS NULL
CREATE TABLE dbo.Announcements (
    Id          INT IDENTITY(1,1) PRIMARY KEY,
    Title       NVARCHAR(150) NOT NULL,
    Content     NVARCHAR(MAX) NOT NULL,
    Status      NVARCHAR(20)  NOT NULL DEFAULT 'Published',   -- 'Published' or 'Archived'
    PublishedAt DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
GO

/* ---------------------------- SAMPLE DATA ---------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.Houses)
BEGIN
    DECLARE @d DATETIME2 = CAST(CAST(SYSDATETIME() AS DATE) AS DATETIME2);   -- today at 00:00

    SET IDENTITY_INSERT dbo.Houses ON;
    INSERT dbo.Houses (Id, Name, Color) VALUES
        (1, 'Red Phoenix',    '#E11D48'),
        (2, 'Blue Sharks', '#2563EB'),
        (3, 'Green Vipers',  '#16A34A'),
        (4, 'Yellow Lions',  '#EAB308');
    SET IDENTITY_INSERT dbo.Houses OFF;

    SET IDENTITY_INSERT dbo.Sports ON;
    INSERT dbo.Sports (Id, Name, Type, IsEsport) VALUES
        (1, 'Basketball',                 'Team',       0),
        (2, 'Volleyball',                 'Team',       0),
        (3, 'Badminton',                  'Individual', 0),
        (4, 'Table Tennis',               'Individual', 0),
        (5, 'Athletics',                  'Individual', 0),
        (6, 'Mobile Legends (MLBB)',      'Team',       1),
        (7, 'Call of Duty: Mobile (CODM)','Team',       1);
    SET IDENTITY_INSERT dbo.Sports OFF;

    SET IDENTITY_INSERT dbo.SportCategories ON;
    INSERT dbo.SportCategories (Id, Name, Description) VALUES
        (1, 'Men''s',     'For male participants'),
        (2, 'Women''s',   'For female participants'),
        (3, 'Mixed',      'Open to all genders'),
        (4, 'Team',       'Group/team-based sports'),
        (5, 'Individual', 'Single participant events');
    SET IDENTITY_INSERT dbo.SportCategories OFF;

    SET IDENTITY_INSERT dbo.Students ON;
    INSERT dbo.Students (Id, StudentId, FirstName, MiddleName, LastName, Course, Department, YearLevel, HouseId) VALUES
        (1, '202310456', 'Juan',   '', 'Dela Cruz', 'BSN', 'College of Nursing', 3, 1),
        (2, '202310112', 'Carlo',  '', 'Mendoza',   'BSN', 'College of Nursing', 3, 1),
        (3, '202310245', 'Mark',   '', 'Reyes',     'BSN', 'College of Nursing', 2, 1),
        (4, '202310378', 'Luis',   '', 'Santiago',  'BSN', 'College of Nursing', 3, 1),
        (5, '202310501', 'Paolo',  '', 'Garcia',    'BSN', 'College of Nursing', 1, 1),
        (6, '202310620', 'Miguel', '', 'Ramos',     'BSN', 'College of Nursing', 4, 1),
        (7, '202310733', 'Althea', '', 'Cruz',      'BSN', 'College of Nursing', 2, 1);
    SET IDENTITY_INSERT dbo.Students OFF;

    SET IDENTITY_INSERT dbo.Teams ON;
    INSERT dbo.Teams (Id, Name, SportId, SportCategoryId, HouseId) VALUES
        (1, 'Red Phoenix - Men''s Volleyball',    2, 1, 1),
        (2, 'Blue Sharks - Men''s Volleyball', 2, 1, 2),
        (3, 'Green Vipers - Men''s Volleyball',  2, 1, 3),
        (4, 'Yellow Lions - Men''s Volleyball',  2, 1, 4),
        (5, 'Red Phoenix - Men''s Basketball',    1, 1, 1),
        (6, 'Blue Sharks - Men''s Basketball', 1, 1, 2),
        (7, 'Green Vipers - Men''s Basketball',  1, 1, 3),
        (8, 'Yellow Lions - Men''s Basketball',  1, 1, 4),
        (9, 'Red Phoenix - Mixed Badminton',      3, 3, 1);
    SET IDENTITY_INSERT dbo.Teams OFF;

    INSERT dbo.TeamMembers (TeamId, StudentId, Role) VALUES
        (1, 2, 'Captain'), (1, 1, 'Member'), (1, 3, 'Member'),
        (1, 4, 'Member'),  (1, 5, 'Member'), (1, 6, 'Member'),
        (5, 3, 'Captain'), (5, 1, 'Member'), (5, 2, 'Member'), (5, 6, 'Member'),
        (9, 7, 'Captain');

    INSERT dbo.Registrations (StudentId, SportId, SportCategoryId, TeamId, Status, Remarks, CreatedAt) VALUES
        (1, 2, 1, 1,    'Approved', 'Assigned to Red Phoenix.',  DATEADD(DAY, -9, @d)),
        (1, 1, 1, 5,    'Approved', 'Assigned to Red Phoenix.',  DATEADD(DAY, -8, @d)),
        (1, 3, 3, NULL, 'Pending',  NULL,                        DATEADD(DAY, -2, @d)),
        (1, 5, 1, NULL, 'Rejected', 'Slots are already full.',   DATEADD(DAY, -6, @d));

    -- Upcoming matches (Status defaults to 'Upcoming')
    INSERT dbo.MatchSchedules (SportId, SportCategoryId, HomeHouseId, AwayHouseId, ScheduledAt, Venue, Round) VALUES
        (2, 1, 1, 2, DATEADD(HOUR,  9, DATEADD(DAY, 1, @d)), 'CvSU Gymnasium',  'Round 1'),
        (1, 2, 3, 4, DATEADD(HOUR, 13, DATEADD(DAY, 1, @d)), 'Court 1',         'Round 1'),
        (3, 3, 2, 3, DATEADD(HOUR,  9, DATEADD(DAY, 2, @d)), 'Court 2',         'Round 1'),
        (1, 1, 1, 3, DATEADD(HOUR, 15, DATEADD(DAY, 2, @d)), 'CvSU Gymnasium',  'Semifinals'),
        (2, 1, 3, 4, DATEADD(HOUR, 10, DATEADD(DAY, 3, @d)), 'CvSU Gymnasium',  'Round 1'),
        (3, 3, 1, 4, DATEADD(HOUR, 14, DATEADD(DAY, 3, @d)), 'Court 2',         'Round 1'),
        (2, 1, 1, 4, DATEADD(HOUR,  9, DATEADD(DAY, 4, @d)), 'CvSU Gymnasium',  'Semifinals'),
        (1, 1, 2, 4, DATEADD(HOUR, 13, DATEADD(DAY, 4, @d)), 'Court 1',         'Semifinals');

    -- Completed matches and their results
    INSERT dbo.MatchSchedules (SportId, SportCategoryId, HomeHouseId, AwayHouseId, ScheduledAt, Venue, Round, Status) VALUES
        (2, 1, 1, 2, DATEADD(HOUR,  9, DATEADD(DAY, -1, @d)), 'CvSU Gymnasium', 'Group stage', 'Completed'),
        (1, 2, 3, 4, DATEADD(HOUR, 13, DATEADD(DAY, -1, @d)), 'Court 1',        'Group stage', 'Completed'),
        (3, 3, 2, 1, DATEADD(HOUR, 10, DATEADD(DAY, -2, @d)), 'Court 2',        'Group stage', 'Completed'),
        (1, 1, 1, 3, DATEADD(HOUR, 15, DATEADD(DAY, -3, @d)), 'CvSU Gymnasium', 'Group stage', 'Completed');

    INSERT dbo.MatchResults (MatchScheduleId, HomeScore, AwayScore)
    SELECT Id, CASE ROW_NUMBER() OVER (ORDER BY Id) WHEN 1 THEN 2 WHEN 2 THEN 56 WHEN 3 THEN 1 ELSE 78 END,
               CASE ROW_NUMBER() OVER (ORDER BY Id) WHEN 1 THEN 0 WHEN 2 THEN 48 WHEN 3 THEN 2 ELSE 72 END
    FROM dbo.MatchSchedules WHERE Status = 'Completed';

    INSERT dbo.HouseStandings (HouseId, Gold, Silver, Bronze, Points) VALUES
        (1, 12, 6, 4, 320), (2, 10, 8, 3, 300), (3, 8, 5, 6, 275), (4, 6, 7, 5, 260);

    INSERT dbo.Announcements (Title, Content, Status, PublishedAt) VALUES
        ('Intramurals Opening Ceremony',
         'The opening ceremony will be held at 8:00 AM at the CvSU Gymnasium. All participants are required to attend.',
         'Published', DATEADD(DAY, -2, @d)),
        ('Registration Deadline Extension',
         'The sport registration deadline is extended. Submit your registration before 5:00 PM on the new deadline.',
         'Published', DATEADD(DAY, -4, @d)),
        ('Schedule Update: Volleyball',
         'Some volleyball matches were moved. Please check the Match Schedules page for the latest times.',
         'Published', DATEADD(DAY, -5, @d)),
        ('Uniform Guidelines',
         'All players must wear their official house jersey during matches.',
         'Archived', DATEADD(DAY, -9, @d));
END
GO
