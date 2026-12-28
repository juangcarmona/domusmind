using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// The supported_languages table now belongs to the Languages module (ADR-0023). This core migration only
    /// removes the table from the core model snapshot. It is deliberately empty: dropping the table here would
    /// destroy the rows that the Languages module migration moves into the "languages" schema afterwards.
    /// </summary>
    public partial class MoveSupportedLanguagesToLanguagesModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
