/*
  Text search measurement for the Requests Management System (task F4).

  GET /requests?search=... runs two queries: COUNT, and the first page (20 rows).
  "Before" is the SQL EF Core sent before F4 (the database collation). "After" is the SQL it sends now:
  LOWER on both sides and a binary compare. Both are copied from the API log in the Development environment.
  No index or schema change is involved, so both versions are measured on the same database.

  Two search texts:
    - N'%ברק%'  matches 4,999 requests: COUNT scans every row, the page stops after 20 matches.
    - N'%zzz%'  matches nothing: both queries scan every row. This is the slowest case.

  How to run: as measure-indexes.sql (SSMS with Ctrl+M, or sqlcmd -f 65001 -i measure-search.sql).
  "GO 5" runs a batch five times; the best time of the five is reported.
*/

SET NOCOUNT ON;
GO

CREATE OR ALTER PROCEDURE #SearchBefore @pattern nvarchar(200) AS
BEGIN
    EXEC sp_executesql N'SELECT COUNT(*)
FROM [Requests] AS [r]
WHERE [r].[Title] LIKE @search_contains ESCAPE N''\'' OR [r].[OrganizationName] LIKE @search_contains ESCAPE N''\''',
        N'@search_contains nvarchar(200)', @search_contains = @pattern;

    EXEC sp_executesql N'SELECT [r].[Id], [r].[Title], [r].[OrganizationName], [r].[Status], [r].[Priority], [r].[AssignedTo], [r].[CreatedAt], [r].[UpdatedAt], [r].[RowVersion]
FROM [Requests] AS [r]
WHERE [r].[Id] IN (
    SELECT [r0].[Id]
    FROM [Requests] AS [r0]
    WHERE [r0].[Title] LIKE @search_contains ESCAPE N''\'' OR [r0].[OrganizationName] LIKE @search_contains ESCAPE N''\''
    ORDER BY [r0].[CreatedAt] DESC, [r0].[Id] DESC
    OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY
)
ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC',
        N'@search_contains nvarchar(200)', @search_contains = @pattern;
END
GO

CREATE OR ALTER PROCEDURE #SearchAfter @pattern nvarchar(200) AS
BEGIN
    EXEC sp_executesql N'SELECT COUNT(*)
FROM [Requests] AS [r]
WHERE LOWER([r].[Title]) COLLATE Latin1_General_100_BIN2 LIKE @search_contains ESCAPE N''\'' OR LOWER([r].[OrganizationName]) COLLATE Latin1_General_100_BIN2 LIKE @search_contains ESCAPE N''\''',
        N'@search_contains nvarchar(200)', @search_contains = @pattern;

    EXEC sp_executesql N'SELECT [r].[Id], [r].[Title], [r].[OrganizationName], [r].[Status], [r].[Priority], [r].[AssignedTo], [r].[CreatedAt], [r].[UpdatedAt], [r].[RowVersion]
FROM [Requests] AS [r]
WHERE [r].[Id] IN (
    SELECT [r0].[Id]
    FROM [Requests] AS [r0]
    WHERE LOWER([r0].[Title]) COLLATE Latin1_General_100_BIN2 LIKE @search_contains ESCAPE N''\'' OR LOWER([r0].[OrganizationName]) COLLATE Latin1_General_100_BIN2 LIKE @search_contains ESCAPE N''\''
    ORDER BY [r0].[CreatedAt] DESC, [r0].[Id] DESC
    OFFSET 0 ROWS FETCH NEXT 20 ROWS ONLY
)
ORDER BY [r].[CreatedAt] DESC, [r].[Id] DESC',
        N'@search_contains nvarchar(200)', @search_contains = @pattern;
END
GO

PRINT '### 6-search before';
GO
SET STATISTICS XML ON; EXEC #SearchBefore N'%ברק%'; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #SearchBefore N'%ברק%'; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 6-search after';
GO
SET STATISTICS XML ON; EXEC #SearchAfter N'%ברק%'; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #SearchAfter N'%ברק%'; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 7-search-no-match before';
GO
SET STATISTICS XML ON; EXEC #SearchBefore N'%zzz%'; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #SearchBefore N'%zzz%'; SET STATISTICS IO, TIME OFF;
GO 5
PRINT '### 7-search-no-match after';
GO
SET STATISTICS XML ON; EXEC #SearchAfter N'%zzz%'; SET STATISTICS XML OFF;
GO
SET STATISTICS IO, TIME ON; EXEC #SearchAfter N'%zzz%'; SET STATISTICS IO, TIME OFF;
GO 5
