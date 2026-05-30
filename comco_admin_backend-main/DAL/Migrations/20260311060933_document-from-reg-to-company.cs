using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DAL.Migrations
{
    public partial class documentfromregtocompany : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DownloadDocuments_reg_UserId",
                table: "DownloadDocuments");

            migrationBuilder.AddForeignKey(
                name: "FK_DownloadDocuments_Companies_UserId",
                table: "DownloadDocuments",
                column: "UserId",
                principalTable: "Companies",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DownloadDocuments_Companies_UserId",
                table: "DownloadDocuments");

            migrationBuilder.AddForeignKey(
                name: "FK_DownloadDocuments_reg_UserId",
                table: "DownloadDocuments",
                column: "UserId",
                principalTable: "reg",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
