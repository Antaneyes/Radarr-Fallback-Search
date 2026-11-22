using System;
using System.Diagnostics;
using System.Reflection;
using FluentMigrator;
using FluentMigrator.Runner;
using FluentMigrator.Runner.Generators;
using FluentMigrator.Runner.Initialization;
using FluentMigrator.Runner.Processors;
using Microsoft.Extensions.DependencyInjection;
using NLog;
using NLog.Extensions.Logging;
using Npgsql;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Datastore.Migration.Framework
{
    public interface IMigrationController
    {
        void Migrate(string connectionString, MigrationContext migrationContext, DatabaseType databaseType);
    }

    public class MigrationController : IMigrationController
    {
        private readonly Logger _logger;

        public MigrationController(Logger logger)
        {
            _logger = logger;
        }

        public void Migrate(string connectionString, MigrationContext migrationContext, DatabaseType databaseType)
        {
            var sw = Stopwatch.StartNew();

            _logger.Info("*** Migrating {0} ***", GetLoggableConnectionString(connectionString, databaseType));

            var db = databaseType switch
            {
                DatabaseType.SQLite => ProcessorIdConstants.SQLite,
                DatabaseType.PostgreSQL => ProcessorIdConstants.PostgreSQL,
                _ => throw new NotImplementedException($"Unknown database type: {databaseType}")
            };

            var serviceProvider = new ServiceCollection()
                .AddLogging(b => b.AddNLog())
                .AddFluentMigratorCore()
                .Configure<RunnerOptions>(cfg => cfg.IncludeUntaggedMaintenances = true)
                .ConfigureRunner(builder => builder
                    .AddPostgres15_0()
                    .AddNzbDroneSQLite()
                    .WithGlobalConnectionString(connectionString)
                    .ScanIn(Assembly.GetExecutingAssembly()).For.All())
                .Configure<TypeFilterOptions>(opt => opt.Namespace = "NzbDrone.Core.Datastore.Migration")
                .Configure<ProcessorOptions>(opt =>
                {
                    opt.PreviewOnly = false;
                    opt.Timeout = TimeSpan.FromMinutes(5);
                })
                .Configure<SelectingProcessorAccessorOptions>(cfg =>
                {
                    cfg.ProcessorId = db;
                })
                .Configure<SelectingGeneratorAccessorOptions>(cfg =>
                {
                    cfg.GeneratorId = db;
                })
                .BuildServiceProvider();

            using (var scope = serviceProvider.CreateScope())
            {
                // Migraciones propias del fork: deben ir antes de crear el runner, que carga VersionInfo al construirse.
                RenumberForkMigrations(scope.ServiceProvider.GetRequiredService<IMigrationProcessor>());

                var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

                MigrationContext.Current = migrationContext;

                if (migrationContext.DesiredVersion.HasValue)
                {
                    runner.MigrateUp(migrationContext.DesiredVersion.Value);
                }
                else
                {
                    runner.MigrateUp();
                }

                MigrationContext.Current = null;
            }

            sw.Stop();

            _logger.Debug("Took: {0}", sw.Elapsed);
        }

        // La migración del fork add_is_fallback_to_indexers era la 243, que upstream (Radarr 7) usa
        // para mediainfo_multiple_streams. Se renumera a 1001 para que la 243 de upstream se ejecute.
        private void RenumberForkMigrations(IMigrationProcessor processor)
        {
            if (!processor.TableExists(null, "VersionInfo"))
            {
                return;
            }

            if (processor.Exists("SELECT 1 FROM \"VersionInfo\" WHERE \"Version\" = 243 AND \"Description\" = 'add_is_fallback_to_indexers'"))
            {
                _logger.Info("Renumbering fork migration add_is_fallback_to_indexers from 243 to 1001");
                processor.Execute("UPDATE \"VersionInfo\" SET \"Version\" = 1001 WHERE \"Version\" = 243 AND \"Description\" = 'add_is_fallback_to_indexers'");
            }
        }

        private static string GetLoggableConnectionString(string connectionString, DatabaseType databaseType)
        {
            if (databaseType != DatabaseType.PostgreSQL)
            {
                return connectionString;
            }

            var builder = new NpgsqlConnectionStringBuilder(connectionString);

            if (builder.Password.IsNotNullOrWhiteSpace())
            {
                builder.Password = "(removed)";
            }

            return builder.ConnectionString;
        }
    }
}
