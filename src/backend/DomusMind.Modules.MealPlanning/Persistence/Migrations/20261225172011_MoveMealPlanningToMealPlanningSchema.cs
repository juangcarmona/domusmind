using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.MealPlanning.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveMealPlanningToMealPlanningSchema : Migration
    {
        private static readonly string[] Tables =
        [
            "meal_plans", "meal_slots", "recipes", "ingredients", "weekly_templates", "meal_slot_templates"
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Rows, constraints and indexes move with the tables; nothing is copied or dropped.
            migrationBuilder.Sql("CREATE SCHEMA IF NOT EXISTS mealplanning");
            foreach (var table in Tables)
                migrationBuilder.Sql($"ALTER TABLE public.{table} SET SCHEMA mealplanning");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in Tables)
                migrationBuilder.Sql($"ALTER TABLE mealplanning.{table} SET SCHEMA public");
        }
    }
}
