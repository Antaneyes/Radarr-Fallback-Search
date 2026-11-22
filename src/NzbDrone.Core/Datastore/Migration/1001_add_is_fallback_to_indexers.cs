using FluentMigrator;
using NzbDrone.Core.Datastore.Migration.Framework;

namespace NzbDrone.Core.Datastore.Migration
{
    // Antes era la 243, que Radarr 7 usa para mediainfo_multiple_streams. MigrationController
    // renumera la fila antigua de VersionInfo (243 -> 1001) en las bases de datos existentes.
    [Migration(1001)]
    public class add_is_fallback_to_indexers : NzbDroneMigrationBase
    {
        protected override void MainDbUpgrade()
        {
            if (!Schema.Table("Indexers").Column("IsFallback").Exists())
            {
                Alter.Table("Indexers").AddColumn("IsFallback").AsBoolean().NotNullable().WithDefaultValue(false);
            }
        }
    }
}
