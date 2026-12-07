using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;

namespace EnergyReport.Messaging;

public sealed class SharedTransaction : IAsyncDisposable
{
    private readonly DbTransaction _transaction;
    private readonly IReadOnlyList<DbContext> _contexts;

    private SharedTransaction(DbTransaction transaction, IReadOnlyList<DbContext> contexts)
    {
        _transaction = transaction;
        _contexts = contexts;
    }

    public static async Task<SharedTransaction> BeginAsync(IReadOnlyList<DbContext> contexts, CancellationToken ct)
    {
        var connection = contexts[0].Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(ct);

        var transaction = await connection.BeginTransactionAsync(ct);
        foreach (var context in contexts)
            await context.Database.UseTransactionAsync(transaction, ct);

        return new SharedTransaction(transaction, contexts);
    }

    public Task CommitAsync(CancellationToken ct) => _transaction.CommitAsync(ct);

    public async ValueTask DisposeAsync()
    {
        foreach (var context in _contexts)
            await context.Database.UseTransactionAsync(null);

        await _transaction.DisposeAsync();
    }
}
