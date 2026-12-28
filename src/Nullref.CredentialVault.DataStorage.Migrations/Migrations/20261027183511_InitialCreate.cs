using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nullref.CredentialVault.DataStorage.Migrations.Migrations;

[DbContext(typeof(DataMigrationContext))]
[Migration("20261027183511_InitialCreate")]
public partial class InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:CollationDefinition:ci_collation", "en-u-ks-primary,en-u-ks-primary,icu,False");

        migrationBuilder.CreateTable(
            name: "attestation_template",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, collation: "ci_collation"),
                body = table.Column<string>(type: "character varying(6000)", maxLength: 6000, nullable: false, collation: "ci_collation"),
                version = table.Column<int>(type: "integer", nullable: false),
                requires_signature = table.Column<bool>(type: "boolean", nullable: false),
                validity_months = table.Column<int>(type: "integer", nullable: true),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_attestation_template", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "brand",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_brand", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "checklist_template",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, collation: "ci_collation"),
                profession = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                specialty = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                version = table.Column<int>(type: "integer", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                content = table.Column<string>(type: "jsonb", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_checklist_template", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "compact_jurisdiction",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                state_code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false, collation: "ci_collation"),
                compact = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, collation: "ci_collation"),
                is_member = table.Column<bool>(type: "boolean", nullable: false),
                implementation_status = table.Column<int>(type: "integer", nullable: false),
                effective_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                verified_on = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_compact_jurisdiction", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "data_migration",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                applied_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_data_migration", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "facility",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                state = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false, collation: "ci_collation"),
                vms_kind = table.Column<int>(type: "integer", nullable: false),
                vms_facility_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_facility", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "health_item_type",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_type = table.Column<int>(type: "integer", nullable: false),
                sub_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci_collation"),
                validity_kind = table.Column<int>(type: "integer", nullable: false),
                validity_amount = table.Column<int>(type: "integer", nullable: true),
                season_end_month = table.Column<int>(type: "integer", nullable: true),
                season_end_day = table.Column<int>(type: "integer", nullable: true),
                allows_declination = table.Column<bool>(type: "boolean", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                sort_order = table.Column<int>(type: "integer", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_health_item_type", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "integration_event",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                service = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, collation: "ci_collation"),
                kind = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, collation: "ci_collation"),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: true),
                outcome = table.Column<int>(type: "integer", nullable: false),
                detail = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true, collation: "ci_collation"),
                message = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                occurred_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_integration_event", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "message_template",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                channel = table.Column<int>(type: "integer", nullable: false),
                subject = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                body = table.Column<string>(type: "text", nullable: false, collation: "ci_collation"),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_message_template", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "npi_feed_cursor",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                after_sequence = table.Column<long>(type: "bigint", nullable: false),
                last_run_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_npi_feed_cursor", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "partner_api_key",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                key_prefix = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false, collation: "ci_collation"),
                key_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, collation: "ci_collation"),
                last_used_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                revoked_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_partner_api_key", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "password_reset_token",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                is_staff = table.Column<bool>(type: "boolean", nullable: false),
                token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, collation: "ci_collation"),
                expires_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                used_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_password_reset_token", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "record_access",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_document_id = table.Column<Guid>(type: "uuid", nullable: true),
                staff_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, collation: "ci_collation"),
                accessed_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true, collation: "ci_collation"),
                user_agent = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_record_access", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "staff_user",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false, collation: "ci_collation"),
                display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                password_hash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false, collation: "ci_collation"),
                role = table.Column<int>(type: "integer", nullable: false),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                last_login_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_staff_user", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "clinician",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                npi = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true, collation: "ci_collation"),
                first_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                last_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                profession = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false, collation: "ci_collation"),
                phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                brand_id = table.Column<Guid>(type: "uuid", nullable: false),
                password_hash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                time_zone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, collation: "ci_collation"),
                is_demo = table.Column<bool>(type: "boolean", nullable: false),
                first_cleared_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                deleted_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_clinician", x => x.id);
                table.ForeignKey(
                    name: "fk_clinician_brand_brand_id",
                    column: x => x.brand_id,
                    principalTable: "brand",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "metric_snapshot",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                snapshot_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                metric_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                brand_id = table.Column<Guid>(type: "uuid", nullable: true),
                value = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_metric_snapshot", x => x.id);
                table.ForeignKey(
                    name: "fk_metric_snapshot_brand_brand_id",
                    column: x => x.brand_id,
                    principalTable: "brand",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "requirement_set",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                facility_id = table.Column<Guid>(type: "uuid", nullable: true),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                profession = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                unit = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                is_active = table.Column<bool>(type: "boolean", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_requirement_set", x => x.id);
                table.ForeignKey(
                    name: "fk_requirement_set_facility_facility_id",
                    column: x => x.facility_id,
                    principalTable: "facility",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "report_export",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                staff_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                report_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                format = table.Column<int>(type: "integer", nullable: false),
                file_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                parameters = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true, collation: "ci_collation"),
                row_count = table.Column<int>(type: "integer", nullable: true),
                byte_count = table.Column<int>(type: "integer", nullable: false),
                file_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_report_export", x => x.id);
                table.ForeignKey(
                    name: "fk_report_export_staff_user_staff_user_id",
                    column: x => x.staff_user_id,
                    principalTable: "staff_user",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "checklist_assignment",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                checklist_template_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                answers = table.Column<string>(type: "jsonb", nullable: true),
                assigned_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                assigned_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                submitted_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                signature_id = table.Column<Guid>(type: "uuid", nullable: true),
                reviewed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                reviewed_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                review_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, collation: "ci_collation"),
                credential_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_checklist_assignment", x => x.id);
                table.ForeignKey(
                    name: "fk_checklist_assignment_checklist_template_checklist_template_",
                    column: x => x.checklist_template_id,
                    principalTable: "checklist_template",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_checklist_assignment_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "contact_preference",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                email_opt_in = table.Column<bool>(type: "boolean", nullable: false),
                email_opt_out_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                sms_opt_in = table.Column<bool>(type: "boolean", nullable: false),
                sms_opt_in_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                sms_opt_in_source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                sms_consent_text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, collation: "ci_collation"),
                sms_opt_out_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_contact_preference", x => x.id);
                table.ForeignKey(
                    name: "fk_contact_preference_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "credential",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<int>(type: "integer", nullable: false),
                sub_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                issuing_body = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, collation: "ci_collation"),
                issuing_state = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true, collation: "ci_collation"),
                number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                issue_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                expiry_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                result = table.Column<int>(type: "integer", nullable: false),
                result_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                is_multistate = table.Column<bool>(type: "boolean", nullable: false),
                compact_jurisdiction = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true, collation: "ci_collation"),
                status = table.Column<int>(type: "integer", nullable: false),
                status_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_credential", x => x.id);
                table.ForeignKey(
                    name: "fk_credential_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "message",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                channel = table.Column<int>(type: "integer", nullable: false),
                kind = table.Column<int>(type: "integer", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: true),
                staff_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                to_address = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false, collation: "ci_collation"),
                subject = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                body = table.Column<string>(type: "text", nullable: false, collation: "ci_collation"),
                template_key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                status = table.Column<int>(type: "integer", nullable: false),
                provider_message_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                queued_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                send_after_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                sent_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                delivered_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                attempt_count = table.Column<int>(type: "integer", nullable: false),
                segments = table.Column<int>(type: "integer", nullable: false),
                related_entity_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                related_entity_id = table.Column<Guid>(type: "uuid", nullable: true),
                dedupe_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, collation: "ci_collation"),
                body_purged_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_message", x => x.id);
                table.ForeignKey(
                    name: "fk_message_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "packet",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                recipient_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, collation: "ci_collation"),
                expires_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                revoked_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                include_evidence = table.Column<bool>(type: "boolean", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_packet", x => x.id);
                table.ForeignKey(
                    name: "fk_packet_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "screening_order",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<int>(type: "integer", nullable: false),
                vendor = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci_collation"),
                vendor_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                package = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                status = table.Column<int>(type: "integer", nullable: false),
                outcome = table.Column<int>(type: "integer", nullable: false),
                note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                ordered_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                ordered_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                completed_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                credential_id = table.Column<Guid>(type: "uuid", nullable: true),
                authorization_confirmed_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                signature_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_screening_order", x => x.id);
                table.ForeignKey(
                    name: "fk_screening_order_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "signature",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                signer_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                signer_is_staff = table.Column<bool>(type: "boolean", nullable: false),
                entity_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci_collation"),
                entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                version = table.Column<int>(type: "integer", nullable: false),
                typed_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                image_storage_key = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                consent_text = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false, collation: "ci_collation"),
                content_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, collation: "ci_collation"),
                signed_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true, collation: "ci_collation"),
                user_agent = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_signature", x => x.id);
                table.ForeignKey(
                    name: "fk_signature_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "assignment",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                facility_id = table.Column<Guid>(type: "uuid", nullable: false),
                requirement_set_id = table.Column<Guid>(type: "uuid", nullable: false),
                unit = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                start_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                end_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                bill_rate_hourly = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                hours_per_week = table.Column<decimal>(type: "numeric(18,4)", nullable: true),
                cleared_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                readiness_status = table.Column<int>(type: "integer", nullable: false),
                readiness_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_assignment", x => x.id);
                table.ForeignKey(
                    name: "fk_assignment_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_assignment_facility_facility_id",
                    column: x => x.facility_id,
                    principalTable: "facility",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_assignment_requirement_set_requirement_set_id",
                    column: x => x.requirement_set_id,
                    principalTable: "requirement_set",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "requirement_item",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                requirement_set_id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_type = table.Column<int>(type: "integer", nullable: false),
                sub_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                must_be_verified = table.Column<bool>(type: "boolean", nullable: false),
                must_be_valid_through_assignment_end = table.Column<bool>(type: "boolean", nullable: false),
                accepts_compact_license = table.Column<bool>(type: "boolean", nullable: false),
                accepts_declination = table.Column<bool>(type: "boolean", nullable: false),
                is_optional = table.Column<bool>(type: "boolean", nullable: false),
                notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                sort_order = table.Column<int>(type: "integer", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_requirement_item", x => x.id);
                table.ForeignKey(
                    name: "fk_requirement_item_requirement_set_requirement_set_id",
                    column: x => x.requirement_set_id,
                    principalTable: "requirement_set",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "alert",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_id = table.Column<Guid>(type: "uuid", nullable: true),
                type = table.Column<int>(type: "integer", nullable: false),
                message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false, collation: "ci_collation"),
                dedupe_key = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                raised_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                assigned_to_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                acknowledged_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                acknowledged_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_alert", x => x.id);
                table.ForeignKey(
                    name: "fk_alert_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_alert_credential_credential_id",
                    column: x => x.credential_id,
                    principalTable: "credential",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "credential_document",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_id = table.Column<Guid>(type: "uuid", nullable: true),
                storage_key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false, collation: "ci_collation"),
                file_name = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false, collation: "ci_collation"),
                content_type = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, collation: "ci_collation"),
                size_bytes = table.Column<long>(type: "bigint", nullable: false),
                sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, collation: "ci_collation"),
                uploaded_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_credential_document", x => x.id);
                table.ForeignKey(
                    name: "fk_credential_document_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_credential_document_credential_credential_id",
                    column: x => x.credential_id,
                    principalTable: "credential",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "credential_revision",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<int>(type: "integer", nullable: false),
                revised_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                type = table.Column<int>(type: "integer", nullable: false),
                sub_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                issuing_body = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, collation: "ci_collation"),
                issuing_state = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true, collation: "ci_collation"),
                number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                issue_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                expiry_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                changed_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                changed_by_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_credential_revision", x => x.id);
                table.ForeignKey(
                    name: "fk_credential_revision_credential_credential_id",
                    column: x => x.credential_id,
                    principalTable: "credential",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "nursys_enrollment",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                enrolled_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                last_notification_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_nursys_enrollment", x => x.id);
                table.ForeignKey(
                    name: "fk_nursys_enrollment_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_nursys_enrollment_credential_credential_id",
                    column: x => x.credential_id,
                    principalTable: "credential",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "reference_request",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_id = table.Column<Guid>(type: "uuid", nullable: true),
                referee_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false, collation: "ci_collation"),
                referee_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false, collation: "ci_collation"),
                token_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, collation: "ci_collation"),
                status = table.Column<int>(type: "integer", nullable: false),
                requested_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                expires_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                responded_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                verified_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                responses = table.Column<string>(type: "jsonb", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_reference_request", x => x.id);
                table.ForeignKey(
                    name: "fk_reference_request_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_reference_request_credential_credential_id",
                    column: x => x.credential_id,
                    principalTable: "credential",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "packet_access",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                packet_id = table.Column<Guid>(type: "uuid", nullable: false),
                accessed_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ip_address = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true, collation: "ci_collation"),
                user_agent = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                credential_document_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_packet_access", x => x.id);
                table.ForeignKey(
                    name: "fk_packet_access_packet_packet_id",
                    column: x => x.packet_id,
                    principalTable: "packet",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "packet_item",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                packet_id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_id = table.Column<Guid>(type: "uuid", nullable: false),
                sort_order = table.Column<int>(type: "integer", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_packet_item", x => x.id);
                table.ForeignKey(
                    name: "fk_packet_item_credential_credential_id",
                    column: x => x.credential_id,
                    principalTable: "credential",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_packet_item_packet_packet_id",
                    column: x => x.packet_id,
                    principalTable: "packet",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "assignment_readiness_event",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                from_readiness = table.Column<int>(type: "integer", nullable: false),
                to_readiness = table.Column<int>(type: "integer", nullable: false),
                gap_summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false, collation: "ci_collation"),
                occurred_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_assignment_readiness_event", x => x.id);
                table.ForeignKey(
                    name: "fk_assignment_readiness_event_assignment_assignment_id",
                    column: x => x.assignment_id,
                    principalTable: "assignment",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "vms_submission",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                packet_id = table.Column<Guid>(type: "uuid", nullable: true),
                kind = table.Column<int>(type: "integer", nullable: false),
                facility_code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, collation: "ci_collation"),
                status = table.Column<int>(type: "integer", nullable: false),
                note = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                submitted_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                submitted_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                last_checked_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                history = table.Column<string>(type: "jsonb", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_vms_submission", x => x.id);
                table.ForeignKey(
                    name: "fk_vms_submission_assignment_assignment_id",
                    column: x => x.assignment_id,
                    principalTable: "assignment",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "assignment_gap",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                requirement_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<int>(type: "integer", nullable: false),
                credential_id = table.Column<Guid>(type: "uuid", nullable: true),
                lapses_on = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_assignment_gap", x => x.id);
                table.ForeignKey(
                    name: "fk_assignment_gap_assignment_assignment_id",
                    column: x => x.assignment_id,
                    principalTable: "assignment",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_assignment_gap_credential_credential_id",
                    column: x => x.credential_id,
                    principalTable: "credential",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_assignment_gap_requirement_item_requirement_item_id",
                    column: x => x.requirement_item_id,
                    principalTable: "requirement_item",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "document_extraction",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_document_id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                extractor = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, collation: "ci_collation"),
                status = table.Column<int>(type: "integer", nullable: false),
                error = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true, collation: "ci_collation"),
                fields = table.Column<string>(type: "jsonb", nullable: true),
                accepted_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                accepted_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                credential_id = table.Column<Guid>(type: "uuid", nullable: true),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_document_extraction", x => x.id);
                table.ForeignKey(
                    name: "fk_document_extraction_credential_document_credential_document",
                    column: x => x.credential_document_id,
                    principalTable: "credential_document",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "exclusion_check",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                clinician_id = table.Column<Guid>(type: "uuid", nullable: false),
                list_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, collation: "ci_collation"),
                source = table.Column<int>(type: "integer", nullable: false),
                outcome = table.Column<int>(type: "integer", nullable: false),
                checked_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                checked_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                evidence_document_id = table.Column<Guid>(type: "uuid", nullable: true),
                detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true, collation: "ci_collation"),
                raw_response_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_exclusion_check", x => x.id);
                table.ForeignKey(
                    name: "fk_exclusion_check_clinician_clinician_id",
                    column: x => x.clinician_id,
                    principalTable: "clinician",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_exclusion_check_credential_document_evidence_document_id",
                    column: x => x.evidence_document_id,
                    principalTable: "credential_document",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "verification",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                credential_id = table.Column<Guid>(type: "uuid", nullable: false),
                source = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                checked_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                checked_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                evidence_document_id = table.Column<Guid>(type: "uuid", nullable: true),
                raw_response_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true, collation: "ci_collation"),
                notes = table.Column<string>(type: "text", nullable: true, collation: "ci_collation"),
                created_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                created_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true, collation: "ci_collation"),
                modified_timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_verification", x => x.id);
                table.ForeignKey(
                    name: "fk_verification_credential_credential_id",
                    column: x => x.credential_id,
                    principalTable: "credential",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "fk_verification_credential_document_evidence_document_id",
                    column: x => x.evidence_document_id,
                    principalTable: "credential_document",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_alert_clinician_id",
            table: "alert",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_alert_credential_id",
            table: "alert",
            column: "credential_id");

        migrationBuilder.CreateIndex(
            name: "ix_alert_dedupe_key",
            table: "alert",
            column: "dedupe_key");

        migrationBuilder.CreateIndex(
            name: "IX_Alert_Id",
            table: "alert",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_alert_type",
            table: "alert",
            column: "type");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_clinician_id",
            table: "assignment",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_end_date",
            table: "assignment",
            column: "end_date");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_facility_id",
            table: "assignment",
            column: "facility_id");

        migrationBuilder.CreateIndex(
            name: "IX_Assignment_Id",
            table: "assignment",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_readiness_status",
            table: "assignment",
            column: "readiness_status");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_requirement_set_id",
            table: "assignment",
            column: "requirement_set_id");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_start_date",
            table: "assignment",
            column: "start_date");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_status",
            table: "assignment",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_gap_assignment_id",
            table: "assignment_gap",
            column: "assignment_id");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_gap_credential_id",
            table: "assignment_gap",
            column: "credential_id");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_gap_requirement_item_id",
            table: "assignment_gap",
            column: "requirement_item_id");

        migrationBuilder.CreateIndex(
            name: "IX_AssignmentGap_Id",
            table: "assignment_gap",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_readiness_event_assignment_id",
            table: "assignment_readiness_event",
            column: "assignment_id");

        migrationBuilder.CreateIndex(
            name: "ix_assignment_readiness_event_occurred_timestamp",
            table: "assignment_readiness_event",
            column: "occurred_timestamp");

        migrationBuilder.CreateIndex(
            name: "IX_AssignmentReadinessEvent_Id",
            table: "assignment_readiness_event",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_attestation_template_is_active",
            table: "attestation_template",
            column: "is_active");

        migrationBuilder.CreateIndex(
            name: "ix_attestation_template_name",
            table: "attestation_template",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AttestationTemplate_Id",
            table: "attestation_template",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "IX_Brand_Id",
            table: "brand",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_brand_name",
            table: "brand",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_checklist_assignment_checklist_template_id",
            table: "checklist_assignment",
            column: "checklist_template_id");

        migrationBuilder.CreateIndex(
            name: "ix_checklist_assignment_clinician_id",
            table: "checklist_assignment",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_checklist_assignment_status",
            table: "checklist_assignment",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "IX_ChecklistAssignment_Id",
            table: "checklist_assignment",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_checklist_template_is_active",
            table: "checklist_template",
            column: "is_active");

        migrationBuilder.CreateIndex(
            name: "ix_checklist_template_name",
            table: "checklist_template",
            column: "name");

        migrationBuilder.CreateIndex(
            name: "IX_ChecklistTemplate_Id",
            table: "checklist_template",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_clinician_brand_id",
            table: "clinician",
            column: "brand_id");

        migrationBuilder.CreateIndex(
            name: "ix_clinician_email",
            table: "clinician",
            column: "email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Clinician_Id",
            table: "clinician",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_clinician_npi",
            table: "clinician",
            column: "npi");

        migrationBuilder.CreateIndex(
            name: "ix_compact_jurisdiction_compact",
            table: "compact_jurisdiction",
            column: "compact");

        migrationBuilder.CreateIndex(
            name: "ix_compact_jurisdiction_state_code",
            table: "compact_jurisdiction",
            column: "state_code");

        migrationBuilder.CreateIndex(
            name: "IX_CompactJurisdiction_Id",
            table: "compact_jurisdiction",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_contact_preference_clinician_id",
            table: "contact_preference",
            column: "clinician_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ContactPreference_Id",
            table: "contact_preference",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_credential_clinician_id",
            table: "credential",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_credential_expiry_date",
            table: "credential",
            column: "expiry_date");

        migrationBuilder.CreateIndex(
            name: "IX_Credential_Id",
            table: "credential",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_credential_status",
            table: "credential",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "ix_credential_type",
            table: "credential",
            column: "type");

        migrationBuilder.CreateIndex(
            name: "ix_credential_document_clinician_id",
            table: "credential_document",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_credential_document_credential_id",
            table: "credential_document",
            column: "credential_id");

        migrationBuilder.CreateIndex(
            name: "IX_CredentialDocument_Id",
            table: "credential_document",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_credential_revision_clinician_id",
            table: "credential_revision",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_credential_revision_credential_id",
            table: "credential_revision",
            column: "credential_id");

        migrationBuilder.CreateIndex(
            name: "ix_credential_revision_revised_timestamp",
            table: "credential_revision",
            column: "revised_timestamp");

        migrationBuilder.CreateIndex(
            name: "IX_CredentialRevision_Id",
            table: "credential_revision",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_data_migration_name",
            table: "data_migration",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_DataMigration_Id",
            table: "data_migration",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_document_extraction_clinician_id",
            table: "document_extraction",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_document_extraction_credential_document_id",
            table: "document_extraction",
            column: "credential_document_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_document_extraction_status",
            table: "document_extraction",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "IX_DocumentExtraction_Id",
            table: "document_extraction",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_exclusion_check_clinician_id",
            table: "exclusion_check",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_exclusion_check_evidence_document_id",
            table: "exclusion_check",
            column: "evidence_document_id");

        migrationBuilder.CreateIndex(
            name: "ix_exclusion_check_outcome",
            table: "exclusion_check",
            column: "outcome");

        migrationBuilder.CreateIndex(
            name: "IX_ExclusionCheck_Id",
            table: "exclusion_check",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "IX_Facility_Id",
            table: "facility",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_facility_is_active",
            table: "facility",
            column: "is_active");

        migrationBuilder.CreateIndex(
            name: "ix_facility_name",
            table: "facility",
            column: "name");

        migrationBuilder.CreateIndex(
            name: "ix_facility_state",
            table: "facility",
            column: "state");

        migrationBuilder.CreateIndex(
            name: "ix_health_item_type_credential_type",
            table: "health_item_type",
            column: "credential_type");

        migrationBuilder.CreateIndex(
            name: "ix_health_item_type_sub_type",
            table: "health_item_type",
            column: "sub_type");

        migrationBuilder.CreateIndex(
            name: "IX_HealthItemType_Id",
            table: "health_item_type",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_integration_event_clinician_id",
            table: "integration_event",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_integration_event_occurred_timestamp",
            table: "integration_event",
            column: "occurred_timestamp");

        migrationBuilder.CreateIndex(
            name: "ix_integration_event_service",
            table: "integration_event",
            column: "service");

        migrationBuilder.CreateIndex(
            name: "IX_IntegrationEvent_Id",
            table: "integration_event",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_message_channel",
            table: "message",
            column: "channel");

        migrationBuilder.CreateIndex(
            name: "ix_message_clinician_id",
            table: "message",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_message_dedupe_key",
            table: "message",
            column: "dedupe_key");

        migrationBuilder.CreateIndex(
            name: "IX_Message_Id",
            table: "message",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_message_kind",
            table: "message",
            column: "kind");

        migrationBuilder.CreateIndex(
            name: "ix_message_provider_message_id",
            table: "message",
            column: "provider_message_id");

        migrationBuilder.CreateIndex(
            name: "ix_message_status",
            table: "message",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "ix_message_template_key_channel",
            table: "message_template",
            columns: new[] { "key", "channel" });

        migrationBuilder.CreateIndex(
            name: "IX_MessageTemplate_Id",
            table: "message_template",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_metric_snapshot_brand_id",
            table: "metric_snapshot",
            column: "brand_id");

        migrationBuilder.CreateIndex(
            name: "ix_metric_snapshot_snapshot_date_metric_key_brand_id",
            table: "metric_snapshot",
            columns: new[] { "snapshot_date", "metric_key", "brand_id" });

        migrationBuilder.CreateIndex(
            name: "IX_MetricSnapshot_Id",
            table: "metric_snapshot",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_npi_feed_cursor_name",
            table: "npi_feed_cursor",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_NpiFeedCursor_Id",
            table: "npi_feed_cursor",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_nursys_enrollment_clinician_id",
            table: "nursys_enrollment",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_nursys_enrollment_credential_id",
            table: "nursys_enrollment",
            column: "credential_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_nursys_enrollment_status",
            table: "nursys_enrollment",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "IX_NursysEnrollment_Id",
            table: "nursys_enrollment",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_packet_clinician_id",
            table: "packet",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "IX_Packet_Id",
            table: "packet",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_packet_token_hash",
            table: "packet",
            column: "token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_packet_access_accessed_timestamp",
            table: "packet_access",
            column: "accessed_timestamp");

        migrationBuilder.CreateIndex(
            name: "ix_packet_access_credential_document_id",
            table: "packet_access",
            column: "credential_document_id");

        migrationBuilder.CreateIndex(
            name: "ix_packet_access_packet_id",
            table: "packet_access",
            column: "packet_id");

        migrationBuilder.CreateIndex(
            name: "IX_PacketAccess_Id",
            table: "packet_access",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_packet_item_credential_id",
            table: "packet_item",
            column: "credential_id");

        migrationBuilder.CreateIndex(
            name: "ix_packet_item_packet_id_credential_id",
            table: "packet_item",
            columns: new[] { "packet_id", "credential_id" });

        migrationBuilder.CreateIndex(
            name: "IX_PacketItem_Id",
            table: "packet_item",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_partner_api_key_key_hash",
            table: "partner_api_key",
            column: "key_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PartnerApiKey_Id",
            table: "partner_api_key",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_password_reset_token_token_hash",
            table: "password_reset_token",
            column: "token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_password_reset_token_user_id",
            table: "password_reset_token",
            column: "user_id");

        migrationBuilder.CreateIndex(
            name: "IX_PasswordResetToken_Id",
            table: "password_reset_token",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_record_access_accessed_timestamp",
            table: "record_access",
            column: "accessed_timestamp");

        migrationBuilder.CreateIndex(
            name: "ix_record_access_clinician_id",
            table: "record_access",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_record_access_credential_document_id",
            table: "record_access",
            column: "credential_document_id");

        migrationBuilder.CreateIndex(
            name: "ix_record_access_credential_id",
            table: "record_access",
            column: "credential_id");

        migrationBuilder.CreateIndex(
            name: "ix_record_access_staff_user_id",
            table: "record_access",
            column: "staff_user_id");

        migrationBuilder.CreateIndex(
            name: "IX_RecordAccess_Id",
            table: "record_access",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_reference_request_clinician_id",
            table: "reference_request",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_reference_request_credential_id",
            table: "reference_request",
            column: "credential_id");

        migrationBuilder.CreateIndex(
            name: "ix_reference_request_status",
            table: "reference_request",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "ix_reference_request_token_hash",
            table: "reference_request",
            column: "token_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ReferenceRequest_Id",
            table: "reference_request",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_report_export_report_key",
            table: "report_export",
            column: "report_key");

        migrationBuilder.CreateIndex(
            name: "ix_report_export_staff_user_id",
            table: "report_export",
            column: "staff_user_id");

        migrationBuilder.CreateIndex(
            name: "IX_ReportExport_Id",
            table: "report_export",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_requirement_item_requirement_set_id",
            table: "requirement_item",
            column: "requirement_set_id");

        migrationBuilder.CreateIndex(
            name: "IX_RequirementItem_Id",
            table: "requirement_item",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_requirement_set_facility_id",
            table: "requirement_set",
            column: "facility_id");

        migrationBuilder.CreateIndex(
            name: "ix_requirement_set_is_active",
            table: "requirement_set",
            column: "is_active");

        migrationBuilder.CreateIndex(
            name: "IX_RequirementSet_Id",
            table: "requirement_set",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_screening_order_clinician_id",
            table: "screening_order",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_screening_order_status",
            table: "screening_order",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "IX_ScreeningOrder_Id",
            table: "screening_order",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_signature_clinician_id",
            table: "signature",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_signature_entity_id",
            table: "signature",
            column: "entity_id");

        migrationBuilder.CreateIndex(
            name: "ix_signature_entity_type",
            table: "signature",
            column: "entity_type");

        migrationBuilder.CreateIndex(
            name: "IX_Signature_Id",
            table: "signature",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_signature_signed_timestamp",
            table: "signature",
            column: "signed_timestamp");

        migrationBuilder.CreateIndex(
            name: "ix_staff_user_email",
            table: "staff_user",
            column: "email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_staff_user_role",
            table: "staff_user",
            column: "role");

        migrationBuilder.CreateIndex(
            name: "IX_StaffUser_Id",
            table: "staff_user",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_verification_credential_id",
            table: "verification",
            column: "credential_id");

        migrationBuilder.CreateIndex(
            name: "ix_verification_evidence_document_id",
            table: "verification",
            column: "evidence_document_id");

        migrationBuilder.CreateIndex(
            name: "IX_Verification_Id",
            table: "verification",
            column: "id");

        migrationBuilder.CreateIndex(
            name: "ix_verification_source",
            table: "verification",
            column: "source");

        migrationBuilder.CreateIndex(
            name: "ix_verification_status",
            table: "verification",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "ix_vms_submission_assignment_id",
            table: "vms_submission",
            column: "assignment_id");

        migrationBuilder.CreateIndex(
            name: "ix_vms_submission_clinician_id",
            table: "vms_submission",
            column: "clinician_id");

        migrationBuilder.CreateIndex(
            name: "ix_vms_submission_status",
            table: "vms_submission",
            column: "status");

        migrationBuilder.CreateIndex(
            name: "IX_VmsSubmission_Id",
            table: "vms_submission",
            column: "id");
    }
}
