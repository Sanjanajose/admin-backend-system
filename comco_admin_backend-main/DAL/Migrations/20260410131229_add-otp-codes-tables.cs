using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Migrations
{
    public partial class addotpcodestables : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OTPCodes",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    code = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    createdAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    registerationId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OTPCodes", x => x.id);
                    table.ForeignKey(
                        name: "FK_OTPCodes_reg_registerationId",
                        column: x => x.registerationId,
                        principalTable: "reg",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_OTPCodes_registerationId",
                table: "OTPCodes",
                column: "registerationId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OTPCodes");
        }
    }
}
