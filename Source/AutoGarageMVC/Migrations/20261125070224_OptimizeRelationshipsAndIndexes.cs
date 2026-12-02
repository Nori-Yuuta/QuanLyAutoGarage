using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoGarageMVC.Migrations
{
    /// <inheritdoc />
    public partial class OptimizeRelationshipsAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CarDepositBookings_Cars_CarId",
                table: "CarDepositBookings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarDepositBookings_Users_UserId",
                table: "CarDepositBookings");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceAppointments_Users_UserId",
                table: "ServiceAppointments");

            migrationBuilder.DropForeignKey(
                name: "FK_TestDriveBookings_Cars_CarId",
                table: "TestDriveBookings");

            migrationBuilder.DropForeignKey(
                name: "FK_TestDriveBookings_Users_UserId",
                table: "TestDriveBookings");

            migrationBuilder.DropForeignKey(
                name: "FK_TradeInValuations_Users_UserId",
                table: "TradeInValuations");

            migrationBuilder.AlterColumn<string>(
                name: "VinNumber",
                table: "ServiceHistoryRecords",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LicensePlate",
                table: "ServiceHistoryRecords",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "LicensePlate",
                table: "ServiceAppointments",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Stage",
                table: "CustomerLeads",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "CustomerLeads",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "DepositCode",
                table: "CarDepositBookings",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceHistoryRecords_LicensePlate",
                table: "ServiceHistoryRecords",
                column: "LicensePlate");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceHistoryRecords_VinNumber",
                table: "ServiceHistoryRecords",
                column: "VinNumber");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceAppointments_LicensePlate",
                table: "ServiceAppointments",
                column: "LicensePlate");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerLeads_PhoneNumber",
                table: "CustomerLeads",
                column: "PhoneNumber");

            migrationBuilder.CreateIndex(
                name: "IX_CustomerLeads_Stage",
                table: "CustomerLeads",
                column: "Stage");

            migrationBuilder.CreateIndex(
                name: "IX_CarDepositBookings_DepositCode",
                table: "CarDepositBookings",
                column: "DepositCode",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CarDepositBookings_Cars_CarId",
                table: "CarDepositBookings",
                column: "CarId",
                principalTable: "Cars",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_CarDepositBookings_Users_UserId",
                table: "CarDepositBookings",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceAppointments_Users_UserId",
                table: "ServiceAppointments",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_TestDriveBookings_Cars_CarId",
                table: "TestDriveBookings",
                column: "CarId",
                principalTable: "Cars",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_TestDriveBookings_Users_UserId",
                table: "TestDriveBookings",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_TradeInValuations_Users_UserId",
                table: "TradeInValuations",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CarDepositBookings_Cars_CarId",
                table: "CarDepositBookings");

            migrationBuilder.DropForeignKey(
                name: "FK_CarDepositBookings_Users_UserId",
                table: "CarDepositBookings");

            migrationBuilder.DropForeignKey(
                name: "FK_ServiceAppointments_Users_UserId",
                table: "ServiceAppointments");

            migrationBuilder.DropForeignKey(
                name: "FK_TestDriveBookings_Cars_CarId",
                table: "TestDriveBookings");

            migrationBuilder.DropForeignKey(
                name: "FK_TestDriveBookings_Users_UserId",
                table: "TestDriveBookings");

            migrationBuilder.DropForeignKey(
                name: "FK_TradeInValuations_Users_UserId",
                table: "TradeInValuations");

            migrationBuilder.DropIndex(
                name: "IX_ServiceHistoryRecords_LicensePlate",
                table: "ServiceHistoryRecords");

            migrationBuilder.DropIndex(
                name: "IX_ServiceHistoryRecords_VinNumber",
                table: "ServiceHistoryRecords");

            migrationBuilder.DropIndex(
                name: "IX_ServiceAppointments_LicensePlate",
                table: "ServiceAppointments");

            migrationBuilder.DropIndex(
                name: "IX_CustomerLeads_PhoneNumber",
                table: "CustomerLeads");

            migrationBuilder.DropIndex(
                name: "IX_CustomerLeads_Stage",
                table: "CustomerLeads");

            migrationBuilder.DropIndex(
                name: "IX_CarDepositBookings_DepositCode",
                table: "CarDepositBookings");

            migrationBuilder.AlterColumn<string>(
                name: "VinNumber",
                table: "ServiceHistoryRecords",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "LicensePlate",
                table: "ServiceHistoryRecords",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "LicensePlate",
                table: "ServiceAppointments",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "Stage",
                table: "CustomerLeads",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "CustomerLeads",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "DepositCode",
                table: "CarDepositBookings",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AddForeignKey(
                name: "FK_CarDepositBookings_Cars_CarId",
                table: "CarDepositBookings",
                column: "CarId",
                principalTable: "Cars",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CarDepositBookings_Users_UserId",
                table: "CarDepositBookings",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceAppointments_Users_UserId",
                table: "ServiceAppointments",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TestDriveBookings_Cars_CarId",
                table: "TestDriveBookings",
                column: "CarId",
                principalTable: "Cars",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TestDriveBookings_Users_UserId",
                table: "TestDriveBookings",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_TradeInValuations_Users_UserId",
                table: "TradeInValuations",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id");
        }
    }
}
