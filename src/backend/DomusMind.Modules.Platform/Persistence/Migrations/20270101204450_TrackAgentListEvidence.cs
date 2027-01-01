using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrackAgentListEvidence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid[]>(
                name: "list_evidence",
                schema: "platform",
                table: "work_items",
                type: "uuid[]",
                nullable: true,
                defaultValueSql: "ARRAY[]::uuid[]");

            // An empty array means no list was read. Earlier work could have read lists without recording them.
            migrationBuilder.Sql("""
                UPDATE platform.work_items
                SET list_evidence = NULL
                WHERE depth = 0 AND (status IN ('claimed', 'completed') OR attempts > 0)
                    AND ((kind = 'agent-request' AND agent IN ('squirrel', 'elephant', 'owl'))
                        OR (kind = 'personal-agent-request' AND agent IN (
                            SELECT "Id"::text FROM platform.personal_agent_drafts WHERE "AgentType" IN ('owl', 'elephant')
                        )))
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "list_evidence",
                schema: "platform",
                table: "work_items");
        }
    }
}
