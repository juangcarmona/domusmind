using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Family.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InvalidateTelegramDisclosure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // End the old child disclosure even if another role change happens before the next bot request.
            migrationBuilder.Sql("""
                CREATE FUNCTION family.end_telegram_child_disclosure() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF to_regclass('public.telegram_identity_bindings') IS NULL THEN RETURN NEW; END IF;
                    UPDATE public.telegram_memory_notices n
                    SET "DisclosedChildren" = array_remove(n."DisclosedChildren", b.id)
                    FROM public.telegram_identity_bindings b
                    WHERE b.person_id = NEW.id AND b.family_id = NEW.family_id AND b.revoked_at_utc IS NULL
                        AND b.pairing_id = n.pairing_id AND b.id = ANY(n."DisclosedChildren");
                    UPDATE public.telegram_conversation_history t
                    SET "DisclosedChildren" = array_remove(t."DisclosedChildren", b.id)
                    FROM public.telegram_identity_bindings b
                    WHERE b.person_id = NEW.id AND b.family_id = NEW.family_id AND b.revoked_at_utc IS NULL
                        AND b.pairing_id = t."PairingId" AND b.id = ANY(t."DisclosedChildren");
                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER end_telegram_child_disclosure
                AFTER UPDATE OF role ON family.family_members FOR EACH ROW
                WHEN (OLD.role = 'Child' AND NEW.role IS DISTINCT FROM OLD.role)
                EXECUTE FUNCTION family.end_telegram_child_disclosure();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER end_telegram_child_disclosure ON family.family_members;
                DROP FUNCTION family.end_telegram_child_disclosure();
                """);
        }
    }
}
