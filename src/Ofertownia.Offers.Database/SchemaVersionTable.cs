using FluentMigrator.Runner.VersionTableInfo;

namespace Ofertownia.Offers.Database;

public sealed class SchemaVersionTable : IVersionTableMetaData
{
    public bool OwnsSchema => false;
    public string SchemaName => string.Empty;
    public string TableName => "schema_versions";
    public string ColumnName => "version";
    public string DescriptionColumnName => "description";
    public string UniqueIndexName => "ux_schema_versions_version";
    public string AppliedOnColumnName => "applied_on";
    public bool CreateWithPrimaryKey => false;
}
