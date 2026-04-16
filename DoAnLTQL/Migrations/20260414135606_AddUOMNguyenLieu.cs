using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QuanLyQuanCaPhe.Migrations
{
    /// <inheritdoc />
    public partial class AddUOMNguyenLieu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaDonViNhap",
                table: "NguyenLieu",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TiLeQuyDoi",
                table: "NguyenLieu",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_NguyenLieu_MaDonViNhap",
                table: "NguyenLieu",
                column: "MaDonViNhap");

            migrationBuilder.AddForeignKey(
                name: "FK_NguyenLieu_DonVi_MaDonViNhap",
                table: "NguyenLieu",
                column: "MaDonViNhap",
                principalTable: "DonVi",
                principalColumn: "MaDonVi");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NguyenLieu_DonVi_MaDonViNhap",
                table: "NguyenLieu");

            migrationBuilder.DropIndex(
                name: "IX_NguyenLieu_MaDonViNhap",
                table: "NguyenLieu");

            migrationBuilder.DropColumn(
                name: "MaDonViNhap",
                table: "NguyenLieu");

            migrationBuilder.DropColumn(
                name: "TiLeQuyDoi",
                table: "NguyenLieu");
        }
    }
}
