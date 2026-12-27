using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Platform.Persistence.Migrations;

public partial class AllowUnverifiedSkillNotices : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint("ck_operator_notices_kind", "operator_notices", "platform");
        migrationBuilder.AddCheckConstraint("ck_operator_notices_kind", "operator_notices",
            "kind IN ('skill_waiting','skill_auto_activated','skill_rolled_back','skill_unverified')", "platform");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint("ck_operator_notices_kind", "operator_notices", "platform");
        // Preserve recorded failures while reinstating the old rule for new notices.
        migrationBuilder.Sql("""
            ALTER TABLE platform.operator_notices ADD CONSTRAINT ck_operator_notices_kind
            CHECK (kind IN ('skill_waiting','skill_auto_activated','skill_rolled_back')) NOT VALID
            """);
    }
}
