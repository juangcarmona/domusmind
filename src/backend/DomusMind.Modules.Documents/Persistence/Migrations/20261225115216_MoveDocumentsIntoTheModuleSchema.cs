using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Documents.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveDocumentsIntoTheModuleSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "documents");
            foreach (var table in Tables)
                migrationBuilder.Sql($"ALTER TABLE public.{table} SET SCHEMA documents;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            for (var index = Tables.Length - 1; index >= 0; index--)
                migrationBuilder.Sql($"ALTER TABLE documents.{Tables[index]} SET SCHEMA public;");
        }

        private static readonly string[] Tables =
        [
            "household_documents",
            "household_document_grants",
            "household_document_revisions",
            "household_document_content_index",
            "household_document_index_work",
            "household_document_synopses",
        ];
    }
}
