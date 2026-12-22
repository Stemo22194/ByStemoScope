using ByStemo.Scope.Core.Models;
using Dapper;
using Microsoft.Data.Sqlite;

namespace ByStemo.Scope.Data.Repositories;

public class ClientRepository
{
    private readonly DatabaseInitializer _db;

    public ClientRepository(DatabaseInitializer db) => _db = db;

    public async Task<List<Client>> GetAllAsync()
    {
        using var conn = _db.CreateConnection();
        return (await conn.QueryAsync<Client>("SELECT * FROM Clients ORDER BY CompanyName")).ToList();
    }

    public async Task<Client?> GetByIdAsync(int id)
    {
        using var conn = _db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<Client>("SELECT * FROM Clients WHERE Id = @Id", new { Id = id });
    }

    public async Task<int> InsertAsync(Client client)
    {
        using var conn = _db.CreateConnection();
        var sql = @"INSERT INTO Clients (CompanyName, ContactName, Email, Phone, Sector, WebsiteUrl, Notes)
                    VALUES (@CompanyName, @ContactName, @Email, @Phone, @Sector, @WebsiteUrl, @Notes);
                    SELECT last_insert_rowid();";
        return await conn.ExecuteScalarAsync<int>(sql, client);
    }

    public async Task UpdateAsync(Client client)
    {
        using var conn = _db.CreateConnection();
        var sql = @"UPDATE Clients SET CompanyName=@CompanyName, ContactName=@ContactName, Email=@Email,
                    Phone=@Phone, Sector=@Sector, WebsiteUrl=@WebsiteUrl, Notes=@Notes, UpdatedAt=datetime('now')
                    WHERE Id=@Id";
        await conn.ExecuteAsync(sql, client);
    }

    public async Task DeleteAsync(int id)
    {
        using var conn = _db.CreateConnection();
        await conn.ExecuteAsync("DELETE FROM Clients WHERE Id = @Id", new { Id = id });
    }
}