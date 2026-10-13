using FluentMigrator;
using FluentMigrator.Postgres;

namespace Ofertownia.Offers.Database.Migrations;

[Migration(2026101301)]
public sealed class CreateOfferViewsMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Create.Table("offer_views")
            .WithColumn("id").AsInt64().NotNullable().PrimaryKey("pk_offer_views")
                .Identity(PostgresGenerationType.ByDefault)
            .WithColumn("offer_id").AsInt32().NotNullable()
                .ForeignKey("fk_offer_views_offer_id", "offers", "id")
            .WithColumn("viewed_at").AsDateTimeOffset().NotNullable()
            .WithColumn("source").AsString(10).NotNullable();
    }
}
