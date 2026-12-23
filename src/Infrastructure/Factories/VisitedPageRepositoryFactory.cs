using Microsoft.Extensions.Logging;
using Scrap.Domain.Jobs;
using Scrap.Domain.Pages;
using Scrap.Infrastructure.Repositories;

namespace Scrap.Infrastructure.Factories;

public class VisitedPageRepositoryFactory(
    DatabaseInfo options,
    ILogger<VisitedPageRepositoryFactory> logger,
    ILoggerFactory loggerFactory) : IVisitedPageRepositoryFactory
{
    private static readonly Dictionary<string, IVisitedPageRepository> Store = new();

    public IVisitedPageRepository Build(Job job) => Build(options, job.DisableMarkingVisited);

    public IVisitedPageRepository Build(DatabaseInfo param) => Build(param, false);

    public IVisitedPageRepository Build() => Build(options, false);

    private IVisitedPageRepository Build(DatabaseInfo dbOptions, bool disableMarkingVisited)
    {
        var typedConnectionString =
            dbOptions.Database ?? throw new ArgumentException("Database cannot be null", nameof(dbOptions));
        if (Store.TryGetValue(typedConnectionString, out var repo))
        {
            return repo;
        }

        logger.LogInformation("Visited Page DB: {FileSystemType}", dbOptions.Database);
        var (type, connectionString) = ParseTypedConnectionString(typedConnectionString);

        var instance = type.ToLowerInvariant() switch
        {
            "litedb" => BuildLiteDb(connectionString, disableMarkingVisited),
            "postgresql" => BuildPostgresql(connectionString, disableMarkingVisited),
            _ => throw new InvalidOperationException($"Database type {type} is not supported")
        };

        Store[typedConnectionString] = instance;
        return instance;
    }

    private static (string type, string connectionString) ParseTypedConnectionString(string typedConnectionString)
    {
        string type;
        string connectionString;
        if (typedConnectionString.StartsWith("["))
        {
            var typeEnd = typedConnectionString.IndexOf("]", StringComparison.Ordinal);
            if (typeEnd == -1)
            {
                throw new Exception("Typed connection string is invalid (no ] found)");
            }

            type = typedConnectionString[1..typeEnd];
            var connectionStringStart = typeEnd + 1;
            connectionString = typedConnectionString[connectionStringStart..];
        }
        else
        {
            type = "LiteDb";
            connectionString = typedConnectionString;
        }

        return (type, connectionString);
    }

    private IVisitedPageRepository BuildPostgresql(string connectionString, bool disableMarkingVisited)
    {
        var repo = new PostgresqlVisitedPageRepository(
            connectionString,
            loggerFactory.CreateLogger<PostgresqlVisitedPageRepository>(),
            disableMarkingVisited);

        repo.EnsureTables();

        return repo;
    }

    private IVisitedPageRepository BuildLiteDb(string connectionString, bool disableMarkingVisited) =>
        new LiteDbVisitedPageRepository(
            connectionString,
            loggerFactory.CreateLogger<LiteDbVisitedPageRepository>(),
            disableMarkingVisited);
}
