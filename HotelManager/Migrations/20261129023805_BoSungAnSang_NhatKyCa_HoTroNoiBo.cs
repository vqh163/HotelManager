using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManager.Migrations
{
    /// <inheritdoc />
    public partial class BoSungAnSang_NhatKyCa_HoTroNoiBo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ThoiGianCheckInThucTe",
                table: "LICH_LAM_VIEC",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ThoiGianCheckOutThucTe",
                table: "LICH_LAM_VIEC",
                type: "datetime",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "NHAT_KY_CA_TRUC",
                columns: table => new
                {
                    MaNhatKyCa = table.Column<string>(type: "varchar(25)", nullable: false),
                    NgayTruc = table.Column<DateTime>(type: "datetime", nullable: false),
                    CaLamViec = table.Column<string>(type: "nvarchar(40)", nullable: false),
                    BoPhan = table.Column<string>(type: "nvarchar(60)", nullable: false),
                    NHAN_VIENMaNV = table.Column<string>(type: "varchar(20)", nullable: true),
                    NguoiGhiTen = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    NoiDungBanGiao = table.Column<string>(type: "nvarchar(1000)", nullable: false),
                    LuuYCaSau = table.Column<string>(type: "nvarchar(500)", nullable: true),
                    MucDoQuanTrong = table.Column<string>(type: "nvarchar(20)", nullable: false),
                    TrangThaiXacNhan = table.Column<string>(type: "nvarchar(30)", nullable: false),
                    NguoiNhanCaTen = table.Column<string>(type: "nvarchar(100)", nullable: true),
                    ThoiGianTao = table.Column<DateTime>(type: "datetime", nullable: false),
                    ThoiGianNhanCa = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NHAT_KY_CA_TRUC", x => x.MaNhatKyCa);
                });

            migrationBuilder.CreateTable(
                name: "SUAT_AN_SANG",
                columns: table => new
                {
                    MaCheckInAnSang = table.Column<string>(type: "varchar(25)", nullable: false),
                    DAT_PHONGMaDatPhong = table.Column<string>(type: "varchar(20)", nullable: false),
                    PHONGMaPhong = table.Column<string>(type: "varchar(20)", nullable: false),
                    SoPhong = table.Column<string>(type: "nvarchar(20)", nullable: false),
                    KHACH_HANGMaKH = table.Column<string>(type: "varchar(20)", nullable: true),
                    TenKhachDaiDien = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    NgayAn = table.Column<DateTime>(type: "datetime", nullable: false),
                    SoSuatSuDung = table.Column<int>(type: "int", nullable: false),
                    SoSuatToiDa = table.Column<int>(type: "int", nullable: false),
                    SoSuatTinhPhiThem = table.Column<int>(type: "int", nullable: false),
                    TongPhuThuThem = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    NhanVienXacNhan = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    ThoiGianCheckIn = table.Column<DateTime>(type: "datetime", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SUAT_AN_SANG", x => x.MaCheckInAnSang);
                });

            migrationBuilder.CreateTable(
                name: "YEU_CAU_HO_TRO_NOI_BO",
                columns: table => new
                {
                    MaYeuCau = table.Column<string>(type: "varchar(25)", nullable: false),
                    BoPhanGui = table.Column<string>(type: "nvarchar(60)", nullable: false),
                    NguoiGuiMaNV = table.Column<string>(type: "varchar(20)", nullable: true),
                    NguoiGuiTen = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    BoPhanNhan = table.Column<string>(type: "nvarchar(60)", nullable: false),
                    ViTriPhongBan = table.Column<string>(type: "nvarchar(80)", nullable: true),
                    MucDoUuTien = table.Column<string>(type: "nvarchar(20)", nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(150)", nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(1000)", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(30)", nullable: false),
                    NguoiXuLyTen = table.Column<string>(type: "nvarchar(100)", nullable: true),
                    PhanHoiXuLy = table.Column<string>(type: "nvarchar(500)", nullable: true),
                    ThoiGianTao = table.Column<DateTime>(type: "datetime", nullable: false),
                    ThoiGianHoanThanh = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YEU_CAU_HO_TRO_NOI_BO", x => x.MaYeuCau);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NHAT_KY_CA_TRUC_NgayTruc_BoPhan",
                table: "NHAT_KY_CA_TRUC",
                columns: new[] { "NgayTruc", "BoPhan" });

            migrationBuilder.CreateIndex(
                name: "IX_SUAT_AN_SANG_NgayAn_DAT_PHONGMaDatPhong",
                table: "SUAT_AN_SANG",
                columns: new[] { "NgayAn", "DAT_PHONGMaDatPhong" });

            migrationBuilder.CreateIndex(
                name: "IX_YEU_CAU_HO_TRO_NOI_BO_BoPhanNhan_TrangThai_ThoiGianTao",
                table: "YEU_CAU_HO_TRO_NOI_BO",
                columns: new[] { "BoPhanNhan", "TrangThai", "ThoiGianTao" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NHAT_KY_CA_TRUC");

            migrationBuilder.DropTable(
                name: "SUAT_AN_SANG");

            migrationBuilder.DropTable(
                name: "YEU_CAU_HO_TRO_NOI_BO");

            migrationBuilder.DropColumn(
                name: "ThoiGianCheckInThucTe",
                table: "LICH_LAM_VIEC");

            migrationBuilder.DropColumn(
                name: "ThoiGianCheckOutThucTe",
                table: "LICH_LAM_VIEC");
        }
    }
}
