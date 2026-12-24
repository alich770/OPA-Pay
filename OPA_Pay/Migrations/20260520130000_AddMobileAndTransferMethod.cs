using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OPA_Pay.Migrations
{
    /// <inheritdoc />
    public partial class AddMobileAndTransferMethod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MobileNumber",
                table: "Beneficiaries",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TransferMethod",
                table: "Transfers",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Beneficiary");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MobileNumber",
                table: "Beneficiaries");

            migrationBuilder.DropColumn(
                name: "TransferMethod",
                table: "Transfers");
        }
    }
}
