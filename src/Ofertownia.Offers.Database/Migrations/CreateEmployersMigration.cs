using FluentMigrator;

namespace Ofertownia.Offers.Database.Migrations;

[Migration(2026090201)]
public sealed class CreateEmployersMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        Create.Table("employers")
            .WithColumn("id").AsInt32().NotNullable().PrimaryKey("pk_employers")
            .WithColumn("name").AsString(120).NotNullable()
            .WithColumn("contact_email").AsString(120).NotNullable();

        Create.Table("employer_users")
            .WithColumn("id").AsInt32().NotNullable().PrimaryKey("pk_employer_users")
            .WithColumn("employer_id").AsInt32().NotNullable()
                .ForeignKey("fk_employer_users_employer_id", "employers", "id")
            .WithColumn("display_name").AsString(120).NotNullable();
    }
}
