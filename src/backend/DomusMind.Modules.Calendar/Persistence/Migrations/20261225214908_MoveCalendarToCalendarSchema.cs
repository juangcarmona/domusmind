using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Calendar.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveCalendarToCalendarSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE SCHEMA IF NOT EXISTS calendar");
            migrationBuilder.Sql("ALTER TABLE public.calendar_events SET SCHEMA calendar");
            migrationBuilder.Sql("ALTER TABLE public.calendar_subscriptions SET SCHEMA calendar");
            migrationBuilder.Sql("ALTER TABLE public.calendar_timeline_notes SET SCHEMA calendar");
            migrationBuilder.Sql("ALTER TABLE public.external_calendar_connections SET SCHEMA calendar");
            migrationBuilder.Sql("ALTER TABLE public.external_calendar_feeds SET SCHEMA calendar");
            migrationBuilder.Sql("ALTER TABLE public.external_calendar_entries SET SCHEMA calendar");
            migrationBuilder.Sql("ALTER TABLE public.external_calendar_oauth_transactions SET SCHEMA calendar");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE calendar.external_calendar_oauth_transactions SET SCHEMA public");
            migrationBuilder.Sql("ALTER TABLE calendar.external_calendar_entries SET SCHEMA public");
            migrationBuilder.Sql("ALTER TABLE calendar.external_calendar_feeds SET SCHEMA public");
            migrationBuilder.Sql("ALTER TABLE calendar.external_calendar_connections SET SCHEMA public");
            migrationBuilder.Sql("ALTER TABLE calendar.calendar_timeline_notes SET SCHEMA public");
            migrationBuilder.Sql("ALTER TABLE calendar.calendar_subscriptions SET SCHEMA public");
            migrationBuilder.Sql("ALTER TABLE calendar.calendar_events SET SCHEMA public");
        }
    }
}
