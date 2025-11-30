-- Script to create Admin account
-- Run this script in SQL Server Management Studio (SSMS)
-- Server: localhost\SQLEXPRESS
-- Database: MyStore

USE MyStore;
GO

-- Create Admin User
-- Username: admin
-- Password: admin123
-- Role: A (Admin)

-- Check if admin user already exists
IF NOT EXISTS (SELECT * FROM [User] WHERE Username = 'admin')
BEGIN
    INSERT INTO [User] (Username, Password, UserRole)
    VALUES ('admin', 'admin123', 'A');
    
    PRINT 'Admin account created successfully!';
    PRINT 'Username: admin';
    PRINT 'Password: admin123';
END
ELSE
BEGIN
    PRINT 'Admin account already exists!';
END
GO

-- Verify the admin account was created
SELECT Username, Password, UserRole, 
       CASE 
           WHEN UserRole = 'A' THEN 'Admin'
           WHEN UserRole = 'U' THEN 'User'
           ELSE 'Unknown'
       END AS RoleName
FROM [User]
WHERE Username = 'admin';
GO

