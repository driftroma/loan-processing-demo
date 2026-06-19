using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanProcessing.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class addUniqIndexLoanApplication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_loan_contracts_LoanApplicationId",
                schema: "loans",
                table: "loan_contracts");

            migrationBuilder.CreateIndex(
                name: "IX_loan_contracts_LoanApplicationId",
                schema: "loans",
                table: "loan_contracts",
                column: "LoanApplicationId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_loan_contracts_LoanApplicationId",
                schema: "loans",
                table: "loan_contracts");

            migrationBuilder.CreateIndex(
                name: "IX_loan_contracts_LoanApplicationId",
                schema: "loans",
                table: "loan_contracts",
                column: "LoanApplicationId");
        }
    }
}
