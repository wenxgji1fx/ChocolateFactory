using Microsoft.Data.SqlClient;

namespace ChocolateFactory.Infrastructure;

public static class Db
{
    public const string ConnectionString =
        "Data Source=ANGELOCHEK;Initial Catalog=ChocolateFactory;Integrated Security=True;TrustServerCertificate=True;";

    public static SqlConnection CreateConnection()
    {
        return new SqlConnection(ConnectionString);
    }

    public static string Str(SqlDataReader reader, string column)
    {
        return reader[column] == DBNull.Value ? "" : Convert.ToString(reader[column]) ?? "";
    }

    public static int Int(SqlDataReader reader, string column)
    {
        return reader[column] == DBNull.Value ? 0 : Convert.ToInt32(reader[column]);
    }

    public static int? NullableInt(SqlDataReader reader, string column)
    {
        return reader[column] == DBNull.Value ? null : Convert.ToInt32(reader[column]);
    }

    public static decimal Dec(SqlDataReader reader, string column)
    {
        return reader[column] == DBNull.Value ? 0 : Convert.ToDecimal(reader[column]);
    }

    public static DateTime? Date(SqlDataReader reader, string column)
    {
        return reader[column] == DBNull.Value ? null : Convert.ToDateTime(reader[column]);
    }
}