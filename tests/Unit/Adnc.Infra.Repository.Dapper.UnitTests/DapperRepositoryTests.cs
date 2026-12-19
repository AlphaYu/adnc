using System.Data;
using Adnc.Infra.Repository.Dapper;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Adnc.Infra.Repository.Dapper.UnitTests;

public sealed class DapperRepositoryTests : IAsyncLifetime
{
    private SqliteConnection _connection = null!;
    private DapperRepository _repository = null!;

    public async Task InitializeAsync()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _repository = new DapperRepository();
        _repository.ChangeOrSetDbConnection(_connection);

        await _repository.ExecuteAsync(
            """
            CREATE TABLE Items (Id INTEGER PRIMARY KEY, Name TEXT NOT NULL);
            INSERT INTO Items (Id, Name) VALUES (1, 'one'), (2, 'two');
            """);
    }

    public async Task DisposeAsync() => await _connection.DisposeAsync();

    [Fact]
    public async Task Connection_management_and_execute_methods_work()
    {
        Assert.True(_repository.HasDbConnection());

        Assert.Equal(1, await _repository.ExecuteAsync(
            "UPDATE Items SET Name = @Name WHERE Id = @Id",
            new { Id = 1, Name = "updated" }));
        Assert.Equal(2, await _repository.ExecuteScalarAsync<long>("SELECT COUNT(*) FROM Items"));
        Assert.Equal(2L, Convert.ToInt64(await _repository.ExecuteScalarAsync("SELECT COUNT(*) FROM Items")));

        using var reader = await _repository.ExecuteReaderAsync("SELECT Name FROM Items WHERE Id = 1");
        Assert.True(reader.Read());
        Assert.Equal("updated", reader.GetString(0));
    }

    [Fact]
    public async Task Query_overloads_work_for_dynamic_generic_and_runtime_types()
    {
        var dynamicRows = (await _repository.QueryAsync("SELECT Id, Name FROM Items ORDER BY Id")).ToList();
        Assert.Equal(2, dynamicRows.Count);
        Assert.Equal("one", (string)dynamicRows[0].Name);

        var typedRows = (await _repository.QueryAsync<Item>("SELECT Id, Name FROM Items ORDER BY Id")).ToList();
        Assert.Equal([1L, 2L], typedRows.Select(x => x.Id).ToArray());

        var runtimeRows = (await _repository.QueryAsync(
            typeof(Item),
            "SELECT Id, Name FROM Items ORDER BY Id")).Cast<Item>().ToList();
        Assert.Equal("two", runtimeRows[1].Name);
    }

    [Fact]
    public async Task Single_row_query_overloads_work()
    {
        Assert.Equal(1L, await _repository.QueryFirstAsync<long>("SELECT Id FROM Items ORDER BY Id"));
        Assert.Equal(1L, (long)(await _repository.QueryFirstAsync("SELECT Id FROM Items ORDER BY Id")).Id);
        Assert.Equal(1L, Convert.ToInt64(await _repository.QueryFirstAsync(typeof(long), "SELECT Id FROM Items ORDER BY Id")));

        Assert.Equal(1L, await _repository.QueryFirstOrDefaultAsync<long>("SELECT Id FROM Items WHERE Id = 1"));
        var firstOrDefault = await _repository.QueryFirstOrDefaultAsync("SELECT Id FROM Items WHERE Id = 1");
        Assert.NotNull(firstOrDefault);
        Assert.Equal(1L, (long)firstOrDefault!.Id);
        Assert.Equal(1L, Convert.ToInt64(await _repository.QueryFirstOrDefaultAsync(typeof(long), "SELECT Id FROM Items WHERE Id = 1")));
        Assert.Equal(0, await _repository.QueryFirstOrDefaultAsync<long>("SELECT Id FROM Items WHERE Id = 99"));
        Assert.Null(await _repository.QueryFirstOrDefaultAsync("SELECT Id FROM Items WHERE Id = 99"));
        Assert.Null(await _repository.QueryFirstOrDefaultAsync(typeof(long), "SELECT Id FROM Items WHERE Id = 99"));

        Assert.Equal(1L, await _repository.QuerySingleAsync<long>("SELECT Id FROM Items WHERE Id = 1"));
        Assert.Equal(1L, (long)(await _repository.QuerySingleAsync("SELECT Id FROM Items WHERE Id = 1")).Id);
        Assert.Equal(1L, Convert.ToInt64(await _repository.QuerySingleAsync(typeof(long), "SELECT Id FROM Items WHERE Id = 1")));

        Assert.Equal(1L, await _repository.QuerySingleOrDefaultAsync<long>("SELECT Id FROM Items WHERE Id = 1"));
        var singleOrDefault = await _repository.QuerySingleOrDefaultAsync("SELECT Id FROM Items WHERE Id = 1");
        Assert.NotNull(singleOrDefault);
        Assert.Equal(1L, (long)singleOrDefault!.Id);
        Assert.Equal(1L, Convert.ToInt64(await _repository.QuerySingleOrDefaultAsync(typeof(long), "SELECT Id FROM Items WHERE Id = 1")));
        Assert.Equal(0, await _repository.QuerySingleOrDefaultAsync<long>("SELECT Id FROM Items WHERE Id = 99"));
        Assert.Null(await _repository.QuerySingleOrDefaultAsync("SELECT Id FROM Items WHERE Id = 99"));
        Assert.Null(await _repository.QuerySingleOrDefaultAsync(typeof(long), "SELECT Id FROM Items WHERE Id = 99"));
    }

    [Fact]
    public async Task Multi_mapping_overloads_work()
    {
        const string sql = "SELECT 1 AS Id, 'a' AS Name, 2 AS Id, 'b' AS Name";

        Assert.Equal(3, (await _repository.QueryAsync<RowA, RowB, int>(sql, (a, b) => a.Id + b.Id, splitOn: "Id")).Single());
        Assert.Equal(6, (await _repository.QueryAsync<RowA, RowB, RowC, int>(sql + ", 3 AS Id, 'c' AS Name", (a, b, c) => a.Id + b.Id + c.Id, splitOn: "Id")).Single());
        Assert.Equal(10, (await _repository.QueryAsync<RowA, RowB, RowC, RowD, int>(sql + ", 3 AS Id, 'c' AS Name, 4 AS Id, 'd' AS Name", (a, b, c, d) => a.Id + b.Id + c.Id + d.Id, splitOn: "Id")).Single());
        Assert.Equal(15, (await _repository.QueryAsync<RowA, RowB, RowC, RowD, RowE, int>(sql + ", 3 AS Id, 'c' AS Name, 4 AS Id, 'd' AS Name, 5 AS Id, 'e' AS Name", (a, b, c, d, e) => a.Id + b.Id + c.Id + d.Id + e.Id, splitOn: "Id")).Single());
        Assert.Equal(21, (await _repository.QueryAsync<RowA, RowB, RowC, RowD, RowE, RowF, int>(sql + ", 3 AS Id, 'c' AS Name, 4 AS Id, 'd' AS Name, 5 AS Id, 'e' AS Name, 6 AS Id, 'f' AS Name", (a, b, c, d, e, f) => a.Id + b.Id + c.Id + d.Id + e.Id + f.Id, splitOn: "Id")).Single());
        Assert.Equal(28, (await _repository.QueryAsync<RowA, RowB, RowC, RowD, RowE, RowF, RowG, int>(sql + ", 3 AS Id, 'c' AS Name, 4 AS Id, 'd' AS Name, 5 AS Id, 'e' AS Name, 6 AS Id, 'f' AS Name, 7 AS Id, 'g' AS Name", (a, b, c, d, e, f, g) => a.Id + b.Id + c.Id + d.Id + e.Id + f.Id + g.Id, splitOn: "Id")).Single());

        var typesResult = await _repository.QueryAsync(
            sql,
            [typeof(RowA), typeof(RowB)],
            values => ((RowA)values[0]).Id + ((RowB)values[1]).Id,
            splitOn: "Id");
        Assert.Equal(3, typesResult.Single());
    }

    private sealed class Item
    {
        public long Id { get; set; }

        public string Name { get; set; } = string.Empty;
    }

    private sealed class RowA { public int Id { get; set; } public string Name { get; set; } = string.Empty; }
    private sealed class RowB { public int Id { get; set; } public string Name { get; set; } = string.Empty; }
    private sealed class RowC { public int Id { get; set; } public string Name { get; set; } = string.Empty; }
    private sealed class RowD { public int Id { get; set; } public string Name { get; set; } = string.Empty; }
    private sealed class RowE { public int Id { get; set; } public string Name { get; set; } = string.Empty; }
    private sealed class RowF { public int Id { get; set; } public string Name { get; set; } = string.Empty; }
    private sealed class RowG { public int Id { get; set; } public string Name { get; set; } = string.Empty; }
}
