using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanProcessing.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIdempotencyKeyAndVersionToLoanApplications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                schema: "loans",
                table: "loan_applications",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "Version",
                schema: "loans",
                table: "loan_applications",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateIndex(
                name: "UX_loan_applications_borrower_id_idempotency_key",
                schema: "loans",
                table: "loan_applications",
                columns: new[] { "BorrowerId", "IdempotencyKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_loan_applications_borrower_id_idempotency_key",
                schema: "loans",
                table: "loan_applications");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                schema: "loans",
                table: "loan_applications");

            migrationBuilder.DropColumn(
                name: "Version",
                schema: "loans",
                table: "loan_applications");
        }
    }
}
