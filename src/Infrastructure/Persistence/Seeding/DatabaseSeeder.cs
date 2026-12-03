using System.Data;
using System.Diagnostics;
using Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Persistence.Seeding;

// Applies pending migrations and fills an empty database with seed data.
// Safe to run again: when the Requests table already has data, it does nothing.
public class DatabaseSeeder(AppDbContext dbContext, ILogger<DatabaseSeeder> logger)
{
    public const int RequestCount = 100_000;
    private const int BatchSize = 10_000;
    private const int BulkCopyTimeoutSeconds = 300;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);

        if (await dbContext.Requests.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Seeding skipped: the Requests table already contains data");
            return;
        }

        logger.LogInformation("Seeding started: generating {RequestCount} requests", RequestCount);
        var stopwatch = Stopwatch.StartNew();

        var data = SeedDataGenerator.Generate(RequestCount);

        // SqlBulkCopy is much faster than EF Core inserts for this volume.
        // One transaction for both tables: if anything fails, nothing is saved,
        // so the next run starts again from an empty table.
        await using var connection = new SqlConnection(dbContext.Database.GetConnectionString());
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        await BulkInsertAsync(connection, transaction, "Requests", ToRequestsTable(data.Requests), cancellationToken);
        await BulkInsertAsync(connection, transaction, "StatusHistory", ToHistoryTable(data.History), cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Seeding completed: {RequestCount} requests and {HistoryCount} history records in {ElapsedMs} ms",
            data.Requests.Count, data.History.Count, stopwatch.ElapsedMilliseconds);
    }

    private static async Task BulkInsertAsync(
        SqlConnection connection, SqlTransaction transaction, string tableName, DataTable table,
        CancellationToken cancellationToken)
    {
        // KeepIdentity keeps the generated Ids, so history rows point to the right requests.
        // RowVersion is not in the table: SQL Server generates it.
        using var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.TableLock, transaction)
        {
            DestinationTableName = tableName,
            BatchSize = BatchSize,
            BulkCopyTimeout = BulkCopyTimeoutSeconds
        };

        foreach (DataColumn column in table.Columns)
        {
            bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
        }

        await bulkCopy.WriteToServerAsync(table, cancellationToken);
    }

    private static DataTable ToRequestsTable(IReadOnlyList<Request> requests)
    {
        var table = new DataTable();
        table.Columns.Add(nameof(Request.Id), typeof(int));
        table.Columns.Add(nameof(Request.Title), typeof(string));
        table.Columns.Add(nameof(Request.OrganizationName), typeof(string));
        table.Columns.Add(nameof(Request.Status), typeof(byte));
        table.Columns.Add(nameof(Request.Priority), typeof(byte));
        table.Columns.Add(nameof(Request.AssignedTo), typeof(string));
        table.Columns.Add(nameof(Request.CreatedAt), typeof(DateTime));
        table.Columns.Add(nameof(Request.UpdatedAt), typeof(DateTime));

        foreach (var request in requests)
        {
            table.Rows.Add(
                request.Id,
                request.Title,
                request.OrganizationName,
                (byte)request.Status,
                (byte)request.Priority,
                (object?)request.AssignedTo ?? DBNull.Value,
                request.CreatedAt,
                request.UpdatedAt);
        }

        return table;
    }

    private static DataTable ToHistoryTable(IReadOnlyList<StatusHistory> history)
    {
        var table = new DataTable();
        table.Columns.Add(nameof(StatusHistory.Id), typeof(long));
        table.Columns.Add(nameof(StatusHistory.RequestId), typeof(int));
        table.Columns.Add(nameof(StatusHistory.PreviousStatus), typeof(byte));
        table.Columns.Add(nameof(StatusHistory.NewStatus), typeof(byte));
        table.Columns.Add(nameof(StatusHistory.ChangedAt), typeof(DateTime));
        table.Columns.Add(nameof(StatusHistory.ChangedBy), typeof(string));

        foreach (var record in history)
        {
            table.Rows.Add(
                record.Id,
                record.RequestId,
                (byte)record.PreviousStatus,
                (byte)record.NewStatus,
                record.ChangedAt,
                record.ChangedBy);
        }

        return table;
    }
}
