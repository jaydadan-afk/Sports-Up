/* Aligns existing data with the new UI design. Safe to re-run. Run in SSMS against SportsUPDb. */
USE SportsUPDb;
GO

UPDATE dbo.Houses SET Name = 'Blue Sharks'  WHERE Name = 'Blue Stallions';
UPDATE dbo.Houses SET Name = 'Green Vipers' WHERE Name = 'Green Archers';
UPDATE dbo.Houses SET Name = 'Yellow Lions' WHERE Name = 'Yellow Titans';

-- Team names embed the house name
UPDATE dbo.Teams SET Name = REPLACE(Name, 'Blue Stallions', 'Blue Sharks');
UPDATE dbo.Teams SET Name = REPLACE(Name, 'Green Archers',  'Green Vipers');
UPDATE dbo.Teams SET Name = REPLACE(Name, 'Yellow Titans',  'Yellow Lions');

UPDATE dbo.MatchSchedules SET Venue = 'CvSU Gymnasium' WHERE Venue = 'Main Gymnasium';
UPDATE dbo.Announcements  SET Content = REPLACE(Content, 'Main Gymnasium', 'CvSU Gymnasium');

-- Only the student login is needed: remove the admin account that was created earlier
DELETE FROM dbo.Users WHERE Email = 'admin@sportsup.edu.ph';
GO

SELECT Id, Name FROM dbo.Houses;
SELECT Id, Username, Email, Role FROM dbo.Users;   -- should list only juan.delacruz
