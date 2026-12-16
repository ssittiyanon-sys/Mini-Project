using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace MatchmakingAPI.Data;

public class DataContextDapper
{
    private readonly string _connectionString;

    public DataContextDapper(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Missing DefaultConnection.");
    }

    public T LoadDataSingleWithParameters<T>(string sql, DynamicParameters parameters)
    {
        using IDbConnection db = new SqlConnection(_connectionString);
        return db.QuerySingle<T>(sql, parameters);
    }

    public bool ExecuteSqlWithParameters(string sql, DynamicParameters parameters)
    {
        using IDbConnection db = new SqlConnection(_connectionString);
        return db.Execute(sql, parameters) > 0;
    }
}