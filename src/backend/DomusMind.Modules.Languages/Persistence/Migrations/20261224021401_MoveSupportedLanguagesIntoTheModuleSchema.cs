using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Languages.Persistence.Migrations
{
    /// <summary>
    /// Moves public.supported_languages (owned by the core context until this module existed) into the
    /// "languages" schema together with its rows, primary key and index. On a database that never had the
    /// core table the table is created empty. Down moves it back to "public". Run after the core migrations.
    /// </summary>
    public partial class MoveSupportedLanguagesIntoTheModuleSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "languages");

            migrationBuilder.Sql("ALTER TABLE IF EXISTS public.supported_languages SET SCHEMA languages;");

            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS languages.supported_languages (
                    code character varying(10) NOT NULL,
                    culture character varying(20) NOT NULL,
                    display_name character varying(100) NOT NULL,
                    native_display_name character varying(100) NOT NULL,
                    is_default boolean NOT NULL,
                    is_active boolean NOT NULL,
                    sort_order integer NOT NULL,
                    CONSTRAINT "PK_supported_languages" PRIMARY KEY (code)
                );
                CREATE INDEX IF NOT EXISTS ix_supported_languages_is_default
                    ON languages.supported_languages (is_default);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE IF EXISTS languages.supported_languages SET SCHEMA public;");
        }
    }
}
