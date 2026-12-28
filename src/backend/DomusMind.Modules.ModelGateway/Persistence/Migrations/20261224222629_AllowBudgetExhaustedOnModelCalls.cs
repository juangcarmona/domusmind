using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.ModelGateway.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowBudgetExhaustedOnModelCalls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_model_calls_status",
                schema: "models",
                table: "model_calls");

            migrationBuilder.AddCheckConstraint(
                name: "ck_model_calls_status",
                schema: "models",
                table: "model_calls",
                sql: "status IN ('ok','model_unavailable','no_allowed_endpoint','budget_exhausted')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_model_calls_status",
                schema: "models",
                table: "model_calls");

            migrationBuilder.AddCheckConstraint(
                name: "ck_model_calls_status",
                schema: "models",
                table: "model_calls",
                sql: "status IN ('ok','model_unavailable','no_allowed_endpoint')");
        }
    }
}
