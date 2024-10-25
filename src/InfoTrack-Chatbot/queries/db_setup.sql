/*
-- Connect to the 'master' database to run this snippet
USE master
GO
-- Create the new database if it does not exist already
IF NOT EXISTS (
    SELECT name
        FROM sys.databases
        WHERE name = 'KnowledgeBaseDB'
)
CREATE DATABASE KnowledgeBaseDB
GO

-- Use the new database
USE KnowledgeBaseDB
GO

GRANT CONNECT TO lucas
GRANT SELECT, INSERT, UPDATE, DELETE TO lucas
GO

*/

USE KnowledgeBaseDB
GO

-- Select FAQs
SELECT * FROM dbo.FAQ