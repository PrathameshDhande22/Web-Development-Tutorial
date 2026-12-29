-- Create Database
CREATE DATABASE NotesManager;
GO

-- Drop the Database
DROP DATABASE NotesManager;
GO

-- Use the newly created Database
USE NotesManager;
GO

-- Insert dummy notes
INSERT INTO Notes(Title,Description,Status,CategoryId,CreatedAt) VALUES
('Dummy 1','Dummy one notes','Draft',2,SYSDATETIMEOFFSET()),
('Dummy 2','Dummy two notes','Completed',3,SYSDATETIMEOFFSET()),
('Dummy 3','Dummy three notes','Draft',4,SYSDATETIMEOFFSET());
GO

-- List all the tables 
EXEC sp_tables @table_type="'TABLE'";
GO

-- Select Query for All Tables
SELECT * FROM Category;
SELECT * FROM Notes;
SELECT * FROM NoteHistory;
SELECT * FROM NoteAttachments;
SELECT * FROM Roles;
SELECT * FROM Users;
SELECT * FROM UserClaims;
SELECT * FROM RoleClaims;
SELECT * FROM UserLogins;
SELECT * FROM UserRoles;
SELECT * FROM UserTokens;
SELECT * FROM Sessions;
SELECT * FROM RefreshTokens;
SELECT * FROM __EFMigrationsHistory;

-- Get Category by notes count
SELECT c.Name,c.Id,c.Color,c.CreatedAt,COUNT(n.Id) FROM Category c
JOIN Notes n
ON c.Id=n.CategoryId
GROUP BY c.Name,c.Id,c.Color,c.CreatedAt;

-- Get Counts by Status
SELECT COUNT(*) AS Count,Status
FROM Notes
GROUP BY Status;

-- Clear all the data from Notes and its relevant table
DELETE FROM Notes;
DELETE FROM Users;
DELETE FROM Sessions;