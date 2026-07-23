using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanProcessing.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenamePaymentPaidAtToEffectiveDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PaidAt",
                schema: "loans",
                table: "payments",
                newName: "EffectiveDate");

            migrationBuilder.RenameIndex(
                name: "IX_payments_LoanContractId_PaidAt",
                schema: "loans",
                table: "payments",
                newName: "IX_payments_LoanContractId_EffectiveDate");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RecordedAt",
                schema: "loans",
                table: "payments",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RecordedAt",
                schema: "loans",
                table: "payments");

            migrationBuilder.RenameColumn(
                name: "EffectiveDate",
                schema: "loans",
                table: "payments",
                newName: "PaidAt");

            migrationBuilder.RenameIndex(
                name: "IX_payments_LoanContractId_EffectiveDate",
                schema: "loans",
                table: "payments",
                newName: "IX_payments_LoanContractId_PaidAt");
        }
    }
}
