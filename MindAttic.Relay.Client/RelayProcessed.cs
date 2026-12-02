using System.Data.Common;
using System.Globalization;

namespace MindAttic.Relay.Client;

/// <summary>
/// Remembers which <see cref="Contracts.RelayHeaders.MsgId"/> values a consumer has finished (design section 8, rule 2),
/// so a redelivered message is skipped instead of handled twice.
/// </summary>
public interface IRelayProcessedStore
{
    /// <summary>True when <paramref name="messageId"/> was already handled.</summary>
    ValueTask<bool> IsProcessedAsync(string messageId, CancellationToken cancellationToken = default);

    /// <summary>Records <paramref name="messageId"/> as handled. Recording it twice is not an error.</summary>
    ValueTask MarkProcessedAsync(string messageId, CancellationToken cancellationToken = default);
}

/// <summary>
/// The <c>relay_processed</c> table in the app's own database, through any ADO.NET provider. Keep its rows longer than
/// the stream's duplicate window and prune older ones with <see cref="PruneAsync"/>.
/// </summary>
public sealed class RelayProcessedTable : IRelayProcessedStore
{
    /// <summary>The table's name.</summary>
    public const string TableName = "relay_processed";

    private const string TimeFormat = "yyyy-MM-dd'T'HH:mm:ss.fffffff'Z'";

    private readonly Func<DbConnection> _connect;
    private readonly TimeProvider _time;

    /// <summary>Uses <paramref name="connect"/> for a new, unopened connection to the app's database on each call.</summary>
    public RelayProcessedTable(Func<DbConnection> connect, TimeProvider? time = null)
    {
        ArgumentNullException.ThrowIfNull(connect);
        _connect = connect;
        _time = time ?? TimeProvider.System;
    }

    /// <summary>Creates the table when it doesn't exist yet.</summary>
    public async Task EnsureCreatedAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await ExecuteAsync(connection, $"SELECT COUNT(*) FROM {TableName} WHERE 1 = 0", cancellationToken).ConfigureAwait(false);
            return;
        }
        catch (DbException)
        {
        }

        await ExecuteAsync(connection,
            $"CREATE TABLE {TableName} (message_id VARCHAR(64) NOT NULL PRIMARY KEY, processed_at VARCHAR(32) NOT NULL)",
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<bool> IsProcessedAsync(string messageId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageId);
        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {TableName} WHERE message_id = @id";
        AddParameter(command, "@id", messageId);
        var count = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt64(count, CultureInfo.InvariantCulture) > 0;
    }

    /// <inheritdoc />
    public async ValueTask MarkProcessedAsync(string messageId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageId);
        try
        {
            await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = $"INSERT INTO {TableName} (message_id, processed_at) VALUES (@id, @at)";
            AddParameter(command, "@id", messageId);
            AddParameter(command, "@at", Format(_time.GetUtcNow()));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbException)
        {
            if (!await IsProcessedAsync(messageId, cancellationToken).ConfigureAwait(false))
            {
                throw;
            }
        }
    }

    /// <summary>Deletes rows recorded more than <paramref name="keep"/> ago; returns how many.</summary>
    public async Task<int> PruneAsync(TimeSpan keep, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(keep, TimeSpan.Zero);
        await using var connection = await OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = $"DELETE FROM {TableName} WHERE processed_at < @cutoff";
        AddParameter(command, "@cutoff", Format(_time.GetUtcNow() - keep));
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task<DbConnection> OpenAsync(CancellationToken cancellationToken)
    {
        var connection = _connect();
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async Task ExecuteAsync(DbConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void AddParameter(DbCommand command, string name, string value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private static string Format(DateTimeOffset time) => time.UtcDateTime.ToString(TimeFormat, CultureInfo.InvariantCulture);
}
