using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanProcessing.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIdempotencyKeyToPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                schema: "loans",
                table: "payments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "UX_payments_loan_contract_id_idempotency_key",
                schema: "loans",
                table: "payments",
                columns: new[] { "LoanContractId", "IdempotencyKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_payments_loan_contract_id_idempotency_key",
                schema: "loans",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                schema: "loans",
                table: "payments");
        }
    }
}
