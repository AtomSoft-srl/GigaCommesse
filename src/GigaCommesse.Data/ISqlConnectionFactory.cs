using System.Data;

namespace GigaCommesse.Data;

public interface ISqlConnectionFactory
{
    IDbConnection Create();
}
