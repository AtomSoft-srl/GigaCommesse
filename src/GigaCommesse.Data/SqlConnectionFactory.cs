using System.Data;
using Microsoft.Data.SqlClient;

namespace GigaCommesse.Data;

public sealed class SqlConnectionFactory : ISqlConnectionFactory
{
    private readonly string _cs;

    public SqlConnectionFactory(string connectionString)
    {
        // La connection string arriva GIA' COMPLETA (password inclusa) dall'ambiente:
        // Enter-GigaEnv (1031) inietta ConnectionStrings__GigaCommesse via DPAPI, mai su disco.
        // Passa per il builder solo per VALIDARE la stringa (errore chiaro subito se malformata),
        // senza toccare la password.
        _cs = new SqlConnectionStringBuilder(connectionString).ConnectionString;
    }

    public IDbConnection Create() => new SqlConnection(_cs);
}
