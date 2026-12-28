using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Operation.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateOperationSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "operation");

            migrationBuilder.CreateTable(
                name: "capabilities",
                schema: "operation",
                columns: table => new
                {
                    id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    definition_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_capabilities", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "nodes",
                schema: "operation",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    state = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    certificate_fingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    enrolled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nodes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "change_confirmations",
                schema: "operation",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    capability_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    change_text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    confirmed_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_change_confirmations", x => x.id);
                    table.ForeignKey(
                        name: "FK_change_confirmations_capabilities_capability_id",
                        column: x => x.capability_id,
                        principalSchema: "operation",
                        principalTable: "capabilities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_change_confirmations_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "operation",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "enrolment_tokens",
                schema: "operation",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    used_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_enrolment_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_enrolment_tokens_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "operation",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "node_grants",
                schema: "operation",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    capability_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    reviewed_definition_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    reviewed_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    state = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_node_grants", x => x.id);
                    table.ForeignKey(
                        name: "FK_node_grants_capabilities_capability_id",
                        column: x => x.capability_id,
                        principalSchema: "operation",
                        principalTable: "capabilities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_node_grants_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "operation",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "node_requests",
                schema: "operation",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    capability_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    parameters = table.Column<string>(type: "jsonb", nullable: false),
                    requested_by = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    confirmation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    idempotency_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    state = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    claimed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lease_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    outcome = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_node_requests", x => x.id);
                    table.ForeignKey(
                        name: "FK_node_requests_capabilities_capability_id",
                        column: x => x.capability_id,
                        principalSchema: "operation",
                        principalTable: "capabilities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_node_requests_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "operation",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "observations",
                schema: "operation",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    capability_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    value = table.Column<string>(type: "jsonb", nullable: false),
                    source = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    observed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reason_code = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    policy_version = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    policy_hash = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_observations", x => x.id);
                    table.ForeignKey(
                        name: "FK_observations_capabilities_capability_id",
                        column: x => x.capability_id,
                        principalSchema: "operation",
                        principalTable: "capabilities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_observations_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "operation",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_change_confirmations_capability_id",
                schema: "operation",
                table: "change_confirmations",
                column: "capability_id");

            migrationBuilder.CreateIndex(
                name: "IX_change_confirmations_node_id",
                schema: "operation",
                table: "change_confirmations",
                column: "node_id");

            migrationBuilder.CreateIndex(
                name: "IX_enrolment_tokens_node_id",
                schema: "operation",
                table: "enrolment_tokens",
                column: "node_id");

            migrationBuilder.CreateIndex(
                name: "ux_enrolment_tokens_token_hash",
                schema: "operation",
                table: "enrolment_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_node_grants_capability_id",
                schema: "operation",
                table: "node_grants",
                column: "capability_id");

            migrationBuilder.CreateIndex(
                name: "ux_node_grants_node_capability",
                schema: "operation",
                table: "node_grants",
                columns: new[] { "node_id", "capability_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_node_requests_capability_id",
                schema: "operation",
                table: "node_requests",
                column: "capability_id");

            migrationBuilder.CreateIndex(
                name: "ix_node_requests_node_state",
                schema: "operation",
                table: "node_requests",
                columns: new[] { "node_id", "state" });

            migrationBuilder.CreateIndex(
                name: "ux_node_requests_idempotency_key",
                schema: "operation",
                table: "node_requests",
                column: "idempotency_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_nodes_certificate_fingerprint",
                schema: "operation",
                table: "nodes",
                column: "certificate_fingerprint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_nodes_name",
                schema: "operation",
                table: "nodes",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_observations_capability_id",
                schema: "operation",
                table: "observations",
                column: "capability_id");

            migrationBuilder.CreateIndex(
                name: "ix_observations_node_capability_received",
                schema: "operation",
                table: "observations",
                columns: new[] { "node_id", "capability_id", "received_at" });

            migrationBuilder.CreateIndex(
                name: "ux_observations_request_id",
                schema: "operation",
                table: "observations",
                column: "request_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "change_confirmations",
                schema: "operation");

            migrationBuilder.DropTable(
                name: "enrolment_tokens",
                schema: "operation");

            migrationBuilder.DropTable(
                name: "node_grants",
                schema: "operation");

            migrationBuilder.DropTable(
                name: "node_requests",
                schema: "operation");

            migrationBuilder.DropTable(
                name: "observations",
                schema: "operation");

            migrationBuilder.DropTable(
                name: "capabilities",
                schema: "operation");

            migrationBuilder.DropTable(
                name: "nodes",
                schema: "operation");
        }
    }
}
