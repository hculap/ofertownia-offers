using FluentMigrator;
using FluentMigrator.Postgres;

namespace Ofertownia.Offers.Database.Migrations;

[Migration(2026090202)]
public sealed class CreateOffersMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Create.Table("offers")
            .WithColumn("id").AsInt32().NotNullable().PrimaryKey("pk_offers")
                .Identity(PostgresGenerationType.ByDefault)
            .WithColumn("employer_id").AsInt32().NotNullable()
                .ForeignKey("fk_offers_employer_id", "employers", "id")
            .WithColumn("title").AsString(120).NotNullable()
            .WithColumn("description").AsString(5000).NotNullable()
            .WithColumn("city").AsString(60).NotNullable()
            .WithColumn("category").AsString(30).NotNullable()
            .WithColumn("salary_min").AsInt32().Nullable()
            .WithColumn("salary_max").AsInt32().Nullable()
            .WithColumn("status").AsString(20).NotNullable()
            .WithColumn("created_at").AsDateTimeOffset().NotNullable()
            .WithColumn("updated_at").AsDateTimeOffset().NotNullable()
            .WithColumn("published_at").AsDateTimeOffset().Nullable()
            .WithColumn("expires_at").AsDateTimeOffset().Nullable()
            .WithColumn("archived_at").AsDateTimeOffset().Nullable();

        Execute.Sql("alter table offers alter column id set start with 1001 restart");
    }
}
