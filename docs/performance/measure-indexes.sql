/*
  Index measurements for the Requests Management System (task F3).

  For each index: the API scenario it serves is run without the index (ALTER INDEX ... DISABLE)
  and with it (ALTER INDEX ... REBUILD). The data in the tables does not change.

  The queries are the SQL that EF Core sends, copied from the API log in the Development environment,
  with the same parameter types. Each scenario is a temporary procedure (#...), so "before" and "after"
  run exactly the same statements.

  How to run, on the development database with the 100,000 seeded requests:
    - SSMS: open the file, turn on "Include Actual Execution Plan" (Ctrl+M) and execute.
      The plans are also returned by SET STATISTICS XML; click a plan to open it as a diagram.
    - sqlcmd: sqlcmd -S "(localdb)\MSSQLLocalDB" -d RequestsManagement -f 65001 -i measure-indexes.sql
  "GO 5" runs a batch five times; the best time of the five is reported, because time depends on the machine.
  Logical reads are the same in every run, so they are the main measure.

  The script ends with every index enabled. If it stops in the middle, run the last section
  ("Make sure every index is enabled") on its own.
*/

SET NOCOUNT ON;
GO

/* ---------- The scenarios: the SQL EF Core sends for each API call ---------- */

-- 1. GET /requests?status=Waiting  (the main list, filtered by status, newest first, first page)
CREATE OR ALTER PROCEDURE #ListByStatus AS
BEGIN
    EXEC sp_executesql N'SELECT COUNT(*)
FROM [Requests] AS [r]
WHERE [r].[Status] = @status', N'@status tinyint', @status = 2;

    EXEC sp_executesql N'SELECT [r].[Id], [r].[Title], [r].[OrganizationName], [r].[Status], [r].[Priority], [r].[AssignedTo], [r].[CreatedAt], [r].[UpdatedAt], [r].[RowVersion]
FROM [Requests] AS [r]
WHERE [r].[Id] IN (
    SELECT [r0].[Id]
    FROM [Requests] AS [r0]
    WHERE [r0].[Status] = @status
    ORDER BY [r0].[CreatedAt] DESC, [r0].[Id] DESC
    OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY
)
ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC', N'@status tinyint', @status = 2;
END
GO

-- 2. GET /requests/12/history  (the request exists check, then its history, newest first)
CREATE OR ALTER PROCEDURE #History AS
BEGIN
    EXEC sp_executesql N'SELECT CASE
    WHEN EXISTS (
        SELECT 1
        FROM [Requests] AS [r]
        WHERE [r].[Id] = @id) THEN CAST(1 AS bit)
    ELSE CAST(0 AS bit)
END', N'@id int', @id = 12;

    EXEC sp_executesql N'SELECT [s].[Id], [s].[PreviousStatus], [s].[NewStatus], [s].[ChangedAt], [s].[ChangedBy]
FROM [StatusHistory] AS [s]
WHERE [s].[RequestId] = @id
ORDER BY [s].[ChangedAt] DESC, [s].[Id] DESC', N'@id int', @id = 12;
END
GO

-- 3a. GET /requests  (the default list: no filter, newest first, first page)
CREATE OR ALTER PROCEDURE #ListDefault AS
BEGIN
    EXEC sp_executesql N'SELECT COUNT(*)
FROM [Requests] AS [r]';

    EXEC sp_executesql N'SELECT [r].[Id], [r].[Title], [r].[OrganizationName], [r].[Status], [r].[Priority], [r].[AssignedTo], [r].[CreatedAt], [r].[UpdatedAt], [r].[RowVersion]
FROM [Requests] AS [r]
WHERE [r].[Id] IN (
    SELECT [r0].[Id]
    FROM [Requests] AS [r0]
    ORDER BY [r0].[CreatedAt] DESC, [r0].[Id] DESC
    OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY
)
ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC';
END
GO

-- 3b. GET /requests?createdFrom=2026-06-01&createdTo=2026-06-30T23:59:59  (a date range)
CREATE OR ALTER PROCEDURE #ListByDates AS
BEGIN
    EXEC sp_executesql N'SELECT COUNT(*)
FROM [Requests] AS [r]
WHERE [r].[CreatedAt] >= @fromUtc AND [r].[CreatedAt] <= @toUtc',
        N'@fromUtc datetime2(7), @toUtc datetime2(7)', @fromUtc = '2026-06-01T00:00:00', @toUtc = '2026-06-30T23:59:59';

    EXEC sp_executesql N'SELECT [r].[Id], [r].[Title], [r].[OrganizationName], [r].[Status], [r].[Priority], [r].[AssignedTo], [r].[CreatedAt], [r].[UpdatedAt], [r].[RowVersion]
FROM [Requests] AS [r]
WHERE [r].[Id] IN (
    SELECT [r0].[Id]
    FROM [Requests] AS [r0]
    WHERE [r0].[CreatedAt] >= @fromUtc AND [r0].[CreatedAt] <= @toUtc
    ORDER BY [r0].[CreatedAt] DESC, [r0].[Id] DESC
    OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY
)
ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC',
        N'@fromUtc datetime2(7), @toUtc datetime2(7)', @fromUtc = '2026-06-01T00:00:00', @toUtc = '2026-06-30T23:59:59';
END
GO

-- 4a. GET /requests?organizationName=...  (filter by organization)
CREATE OR ALTER PROCEDURE #ListByOrganization AS
BEGIN
    EXEC sp_executesql N'SELECT COUNT(*)
FROM [Requests] AS [r]
WHERE [r].[OrganizationName] = @organizationName', N'@organizationName nvarchar(200)', @organizationName = N'אופק ייעוץ';

    EXEC sp_executesql N'SELECT [r].[Id], [r].[Title], [r].[OrganizationName], [r].[Status], [r].[Priority], [r].[AssignedTo], [r].[CreatedAt], [r].[UpdatedAt], [r].[RowVersion]
FROM [Requests] AS [r]
WHERE [r].[Id] IN (
    SELECT [r0].[Id]
    FROM [Requests] AS [r0]
    WHERE [r0].[OrganizationName] = @organizationName
    ORDER BY [r0].[CreatedAt] DESC, [r0].[Id] DESC
    OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY
)
ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC', N'@organizationName nvarchar(200)', @organizationName = N'אופק ייעוץ';
END
GO

-- 4b. GET /requests/organizations  (the organization names for the filter suggestions)
CREATE OR ALTER PROCEDURE #OrganizationNames AS
BEGIN
    EXEC sp_executesql N'SELECT [r0].[OrganizationName]
FROM (
    SELECT DISTINCT [r].[OrganizationName]
    FROM [Requests] AS [r]
) AS [r0]
ORDER BY [r0].[OrganizationName]';
END
GO

-- 5a. GET /requests?assignedTo=...  (filter by assignee)
CREATE OR ALTER PROCEDURE #ListByAssignee AS
BEGIN
    EXEC sp_executesql N'SELECT COUNT(*)
FROM [Requests] AS [r]
WHERE [r].[AssignedTo] = @assignedTo', N'@assignedTo nvarchar(100)', @assignedTo = N'דוד כהן';

    EXEC sp_executesql N'SELECT [r].[Id], [r].[Title], [r].[OrganizationName], [r].[Status], [r].[Priority], [r].[AssignedTo], [r].[CreatedAt], [r].[UpdatedAt], [r].[RowVersion]
FROM [Requests] AS [r]
WHERE [r].[Id] IN (
    SELECT [r0].[Id]
    FROM [Requests] AS [r0]
    WHERE [r0].[AssignedTo] = @assignedTo
    ORDER BY [r0].[CreatedAt] DESC, [r0].[Id] DESC
    OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY
)
ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC', N'@assignedTo nvarchar(100)', @assignedTo = N'דוד כהן';
END
GO

-- 5b. GET /requests?assignedTo=...&status=InProgress  (an assignee's open work)
CREATE OR ALTER PROCEDURE #ListByAssigneeAndStatus AS
BEGIN
    EXEC sp_executesql N'SELECT COUNT(*)
FROM [Requests] AS [r]
WHERE [r].[Status] = @status AND [r].[AssignedTo] = @assignedTo',
        N'@status tinyint, @assignedTo nvarchar(100)', @status = 1, @assignedTo = N'דוד כהן';

    EXEC sp_executesql N'SELECT [r].[Id], [r].[Title], [r].[OrganizationName], [r].[Status], [r].[Priority], [r].[AssignedTo], [r].[CreatedAt], [r].[UpdatedAt], [r].[RowVersion]
FROM [Requests] AS [r]
WHERE [r].[Id] IN (
    SELECT [r0].[Id]
    FROM [Requests] AS [r0]
    WHERE [r0].[Status] = @status AND [r0].[AssignedTo] = @assignedTo
    ORDER BY [r0].[CreatedAt] DESC, [r0].[Id] DESC
    OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY
)
ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC',
        N'@status tinyint, @assignedTo nvarchar(100)', @status = 1, @assignedTo = N'דוד כהן';
END
GO

-- 5c. GET /requests/assignees  (the assignee names for the filter suggestions)
CREATE OR ALTER PROCEDURE #AssigneeNames AS
BEGIN
    EXEC sp_executesql N'SELECT [r0].[AssignedTo]
FROM (
    SELECT DISTINCT [r].[AssignedTo]
    FROM [Requests] AS [r]
    WHERE [r].[AssignedTo] IS NOT NULL
) AS [r0]
ORDER BY [r0].[AssignedTo]';
END
GO

/* ---------- 1. IX_Requests_Status_CreatedAt ---------- */

PRINT '### 1-list-by-status before';
ALTER INDEX IX_Requests_Status_CreatedAt ON dbo.Requests DISABLE;
GO
SET STATISTICS XML ON; EXEC #ListByStatus; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListByStatus; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 1-list-by-status after';
ALTER INDEX IX_Requests_Status_CreatedAt ON dbo.Requests REBUILD;
GO
SET STATISTICS XML ON; EXEC #ListByStatus; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListByStatus; SET STATISTICS IO, TIME OFF;
GO 5

/* ---------- 2. IX_StatusHistory_RequestId_ChangedAt ---------- */

PRINT '### 2-history before';
ALTER INDEX IX_StatusHistory_RequestId_ChangedAt ON dbo.StatusHistory DISABLE;
GO
SET STATISTICS XML ON; EXEC #History; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #History; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 2-history after';
ALTER INDEX IX_StatusHistory_RequestId_ChangedAt ON dbo.StatusHistory REBUILD;
GO
SET STATISTICS XML ON; EXEC #History; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #History; SET STATISTICS IO, TIME OFF;
GO 5

/* ---------- 3. IX_Requests_CreatedAt ---------- */

PRINT '### 3a-list-default before';
ALTER INDEX IX_Requests_CreatedAt ON dbo.Requests DISABLE;
GO
SET STATISTICS XML ON; EXEC #ListDefault; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListDefault; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 3b-list-by-dates before';
GO
SET STATISTICS XML ON; EXEC #ListByDates; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListByDates; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 3a-list-default after';
ALTER INDEX IX_Requests_CreatedAt ON dbo.Requests REBUILD;
GO
SET STATISTICS XML ON; EXEC #ListDefault; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListDefault; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 3b-list-by-dates after';
GO
SET STATISTICS XML ON; EXEC #ListByDates; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListByDates; SET STATISTICS IO, TIME OFF;
GO 5

/* ---------- 4. IX_Requests_OrganizationName ---------- */

PRINT '### 4a-list-by-organization before';
ALTER INDEX IX_Requests_OrganizationName ON dbo.Requests DISABLE;
GO
SET STATISTICS XML ON; EXEC #ListByOrganization; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListByOrganization; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 4b-organization-names before';
GO
SET STATISTICS XML ON; EXEC #OrganizationNames; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #OrganizationNames; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 4a-list-by-organization after';
ALTER INDEX IX_Requests_OrganizationName ON dbo.Requests REBUILD;
GO
SET STATISTICS XML ON; EXEC #ListByOrganization; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListByOrganization; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 4b-organization-names after';
GO
SET STATISTICS XML ON; EXEC #OrganizationNames; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #OrganizationNames; SET STATISTICS IO, TIME OFF;
GO 5

/* ---------- 5. IX_Requests_AssignedTo_Status ---------- */

PRINT '### 5a-list-by-assignee before';
ALTER INDEX IX_Requests_AssignedTo_Status ON dbo.Requests DISABLE;
GO
SET STATISTICS XML ON; EXEC #ListByAssignee; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListByAssignee; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 5b-list-by-assignee-and-status before';
GO
SET STATISTICS XML ON; EXEC #ListByAssigneeAndStatus; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListByAssigneeAndStatus; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 5c-assignee-names before';
GO
SET STATISTICS XML ON; EXEC #AssigneeNames; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #AssigneeNames; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 5a-list-by-assignee after';
ALTER INDEX IX_Requests_AssignedTo_Status ON dbo.Requests REBUILD;
GO
SET STATISTICS XML ON; EXEC #ListByAssignee; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListByAssignee; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 5b-list-by-assignee-and-status after';
GO
SET STATISTICS XML ON; EXEC #ListByAssigneeAndStatus; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #ListByAssigneeAndStatus; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 5c-assignee-names after';
GO
SET STATISTICS XML ON; EXEC #AssigneeNames; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #AssigneeNames; SET STATISTICS IO, TIME OFF;
GO 5

/* ---------- Make sure every index is enabled ---------- */

PRINT '### end';
DECLARE @rebuild nvarchar(max) = N'';
SELECT @rebuild += N'ALTER INDEX ' + QUOTENAME(i.name) + N' ON dbo.' + QUOTENAME(OBJECT_NAME(i.object_id)) + N' REBUILD;'
FROM sys.indexes AS i
WHERE i.object_id IN (OBJECT_ID(N'dbo.Requests'), OBJECT_ID(N'dbo.StatusHistory')) AND i.is_disabled = 1;
EXEC sp_executesql @rebuild;

SELECT OBJECT_NAME(object_id) AS TableName, name AS IndexName, is_disabled
FROM sys.indexes
WHERE object_id IN (OBJECT_ID(N'dbo.Requests'), OBJECT_ID(N'dbo.StatusHistory')) AND name IS NOT NULL
ORDER BY TableName, IndexName;
GO
