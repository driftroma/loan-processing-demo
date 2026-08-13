using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LoanProcessing.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLoanApplicationReferenceToContract : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddForeignKey(
                name: "FK_loan_contracts_loan_applications_LoanApplicationId",
                schema: "loans",
                table: "loan_contracts",
                column: "LoanApplicationId",
                principalSchema: "loans",
                principalTable: "loan_applications",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_loan_contracts_loan_applications_LoanApplicationId",
                schema: "loans",
                table: "loan_contracts");
        }
    }
}
