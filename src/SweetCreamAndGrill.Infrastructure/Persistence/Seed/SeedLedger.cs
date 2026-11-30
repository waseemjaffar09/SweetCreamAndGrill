using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Seed;

// A database-level SQL Server extended property travels with backups and participates in the seed transaction.
// A receipt covers a whole initially empty table, not a slug an operator could subsequently reuse.
internal sealed class SeedLedger(ApplicationDbContext db)
{
    internal sealed record Snapshot(long Count,string Hash);
    internal sealed record Receipt(Guid Restaurant,Dictionary<string,Snapshot> Tables);
    private const string Property = "SweetCreamAndGrill.DevelopmentSeed.v1";
    internal static string Quote(string s) => "[" + s.Replace("]", "]]", StringComparison.Ordinal) + "]";
    internal async Task<object?> Scalar(string sql,CancellationToken ct,string? payload=null)
    {
        await using var cmd = db.Database.GetDbConnection().CreateCommand();
        cmd.Transaction=db.Database.CurrentTransaction!.GetDbTransaction(); cmd.CommandText=sql;
        if(payload!=null){var p=cmd.CreateParameter();p.ParameterName="@payload";p.Value=payload;cmd.Parameters.Add(p);}
        return await cmd.ExecuteScalarAsync(ct);
    }
    internal async Task<Receipt?> Read(CancellationToken ct)
    {
        var json=await Scalar($"SELECT CONVERT(nvarchar(3750),value) FROM sys.extended_properties WHERE class=0 AND name=N'{Property}'",ct);
        return json is string text ? JsonSerializer.Deserialize<Receipt>(text) ?? throw new InvalidOperationException("Invalid seed receipt.") : null;
    }
    internal async Task Write(Receipt receipt,CancellationToken ct)
    {
        var text=JsonSerializer.Serialize(receipt);
        if(text.Length>3750) throw new InvalidOperationException("Seed receipt too large.");
        await Scalar($"EXEC sys.sp_addextendedproperty @name=N'{Property}', @value=@payload",ct,text);
    }
    internal Task Drop(CancellationToken ct)=>Scalar($"EXEC sys.sp_dropextendedproperty @name=N'{Property}'",ct);
    internal async Task<Snapshot> SnapshotOf(string table,CancellationToken ct)
    {
        long n=(long)(await Scalar($"SELECT COUNT_BIG(*) FROM {table} WITH (TABLOCKX,HOLDLOCK)",ct))!;
        var hash=(string)(await Scalar($"SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256',(SELECT * FROM {table} ORDER BY [Id] FOR JSON PATH, INCLUDE_NULL_VALUES)),2)",ct))!;
        return new(n,hash);
    }
    internal async Task<List<Guid>> Ids(string table,CancellationToken ct)
    {
        await using DbCommand cmd=db.Database.GetDbConnection().CreateCommand();cmd.Transaction=db.Database.CurrentTransaction!.GetDbTransaction();cmd.CommandText=$"SELECT [Id] FROM {table}";
        await using var reader=await cmd.ExecuteReaderAsync(ct); List<Guid> ids=[];while(await reader.ReadAsync(ct))ids.Add(reader.GetGuid(0));return ids;
    }
}
