using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManager.Migrations
{
    /// <inheritdoc />
    public partial class ThemBangDoThatLac : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DO_THAT_LAC",
                columns: table => new
                {
                    MaDoThatLac = table.Column<string>(type: "varchar(20)", nullable: false),
                    PHONGMaPhong = table.Column<string>(type: "varchar(20)", nullable: true),
                    SoPhong = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    TenDoVat = table.Column<string>(type: "nvarchar(150)", nullable: false),
                    LoaiDoVat = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    MoTaChiTiet = table.Column<string>(type: "nvarchar(500)", nullable: true),
                    ViTriTimThay = table.Column<string>(type: "nvarchar(150)", nullable: true),
                    HinhAnh = table.Column<string>(type: "nvarchar(500)", nullable: true),
                    NHAN_VIENMaNV = table.Column<string>(type: "varchar(20)", nullable: true),
                    NguoiBaoCaoTen = table.Column<string>(type: "nvarchar(100)", nullable: true),
                    ThoiGianPhatHien = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    ViTriLuuGiu = table.Column<string>(type: "nvarchar(150)", nullable: true),
                    TenKhachLienQuan = table.Column<string>(type: "nvarchar(100)", nullable: true),
                    SDTKhachLienQuan = table.Column<string>(type: "varchar(20)", nullable: true),
                    ThoiGianTraKhach = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NguoiNhanLaiTen = table.Column<string>(type: "nvarchar(100)", nullable: true),
                    NguoiNhanLaiCCCD = table.Column<string>(type: "varchar(30)", nullable: true),
                    NguoiBanGiaoTen = table.Column<string>(type: "nvarchar(100)", nullable: true),
                    GhiChuBanGiao = table.Column<string>(type: "nvarchar(500)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DO_THAT_LAC", x => x.MaDoThatLac);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DO_THAT_LAC_TrangThai_ThoiGianPhatHien",
                table: "DO_THAT_LAC",
                columns: new[] { "TrangThai", "ThoiGianPhatHien" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DO_THAT_LAC");
        }
    }
}
