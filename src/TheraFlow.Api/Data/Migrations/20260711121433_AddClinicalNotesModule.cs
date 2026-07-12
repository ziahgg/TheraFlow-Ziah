using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheraFlow.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicalNotesModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "clinical_notes");

            migrationBuilder.CreateTable(
                name: "appointment_directory",
                schema: "clinical_notes",
                columns: table => new
                {
                    AppointmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    TherapistId = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_appointment_directory", x => x.AppointmentId);
                });

            migrationBuilder.CreateTable(
                name: "notes",
                schema: "clinical_notes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AppointmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    TherapistId = table.Column<Guid>(type: "uuid", nullable: false),
                    PatientId = table.Column<Guid>(type: "uuid", nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SignedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SignedByTherapistId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "therapist_directory",
                schema: "clinical_notes",
                columns: table => new
                {
                    TherapistId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdentityUserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_therapist_directory", x => x.TherapistId);
                });

            migrationBuilder.CreateTable(
                name: "note_amendments",
                schema: "clinical_notes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ClinicalNoteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    CreatedByTherapistId = table.Column<Guid>(type: "uuid", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_note_amendments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_note_amendments_notes_ClinicalNoteId",
                        column: x => x.ClinicalNoteId,
                        principalSchema: "clinical_notes",
                        principalTable: "notes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_appointment_directory_TherapistId",
                schema: "clinical_notes",
                table: "appointment_directory",
                column: "TherapistId");

            migrationBuilder.CreateIndex(
                name: "IX_note_amendments_ClinicalNoteId",
                schema: "clinical_notes",
                table: "note_amendments",
                column: "ClinicalNoteId");

            migrationBuilder.CreateIndex(
                name: "IX_notes_AppointmentId",
                schema: "clinical_notes",
                table: "notes",
                column: "AppointmentId");

            migrationBuilder.CreateIndex(
                name: "IX_notes_TherapistId",
                schema: "clinical_notes",
                table: "notes",
                column: "TherapistId");

            migrationBuilder.CreateIndex(
                name: "IX_therapist_directory_IdentityUserId",
                schema: "clinical_notes",
                table: "therapist_directory",
                column: "IdentityUserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "appointment_directory",
                schema: "clinical_notes");

            migrationBuilder.DropTable(
                name: "note_amendments",
                schema: "clinical_notes");

            migrationBuilder.DropTable(
                name: "therapist_directory",
                schema: "clinical_notes");

            migrationBuilder.DropTable(
                name: "notes",
                schema: "clinical_notes");
        }
    }
}
