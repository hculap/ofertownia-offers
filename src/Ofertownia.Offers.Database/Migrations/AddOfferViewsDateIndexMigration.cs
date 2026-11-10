using FluentMigrator;

namespace Ofertownia.Offers.Database.Migrations;

[Migration(2026111001)]
public sealed class AddOfferViewsDateIndexMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Create.Index("ix_offer_views_offer_id_viewed_at")
            .OnTable("offer_views")
            .OnColumn("offer_id").Ascending()
            .OnColumn("viewed_at").Ascending();
    }
}
