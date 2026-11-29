using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HotelManager.Migrations
{
    /// <inheritdoc />
    public partial class BoSungUC05_DanhGia_Chat_CongNoB2B : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DANH_GIA_KHIEU_NAI",
                columns: table => new
                {
                    MaPhanHoi = table.Column<string>(type: "varchar(20)", nullable: false),
                    LoaiPhanHoi = table.Column<string>(type: "nvarchar(30)", nullable: false),
                    KHACH_HANGMaKH = table.Column<string>(type: "varchar(20)", nullable: true),
                    TenKhachHang = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    SDTKhachHang = table.Column<string>(type: "varchar(20)", nullable: true),
                    DAT_PHONGMaDatPhong = table.Column<string>(type: "varchar(20)", nullable: true),
                    SoPhong = table.Column<string>(type: "nvarchar(30)", nullable: true),
                    SoSao = table.Column<int>(type: "int", nullable: true),
                    MucDoNghiemTrong = table.Column<string>(type: "nvarchar(30)", nullable: true),
                    TieuDe = table.Column<string>(type: "nvarchar(150)", nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(1000)", nullable: false),
                    HinhAnhMinhChung = table.Column<string>(type: "nvarchar(500)", nullable: true),
                    TrangThai = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    NoiDungPhanHoi = table.Column<string>(type: "nvarchar(1000)", nullable: true),
                    NguoiXuLyTen = table.Column<string>(type: "nvarchar(100)", nullable: true),
                    ThoiGianTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ThoiGianPhanHoi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HienThiCongKhai = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DANH_GIA_KHIEU_NAI", x => x.MaPhanHoi);
                });

            migrationBuilder.CreateTable(
                name: "GIAO_DICH_CONG_NO_B2B",
                columns: table => new
                {
                    MaGiaoDich = table.Column<string>(type: "varchar(20)", nullable: false),
                    DOI_TACMaDoiTac = table.Column<string>(type: "varchar(20)", nullable: false),
                    DAT_PHONGMaDatPhong = table.Column<string>(type: "varchar(20)", nullable: true),
                    LoaiGiaoDich = table.Column<string>(type: "nvarchar(30)", nullable: false),
                    SoTien = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    SoDuSauGiaoDich = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    PhuongThuc = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    MaChungTu = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    GhiChu = table.Column<string>(type: "nvarchar(500)", nullable: true),
                    NguoiThucHien = table.Column<string>(type: "nvarchar(100)", nullable: true),
                    ThoiGianGiaoDich = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GIAO_DICH_CONG_NO_B2B", x => x.MaGiaoDich);
                });

            migrationBuilder.CreateTable(
                name: "TIN_NHAN_HO_TRO",
                columns: table => new
                {
                    MaTinNhan = table.Column<string>(type: "varchar(20)", nullable: false),
                    MaPhienChat = table.Column<string>(type: "varchar(50)", nullable: false),
                    KHACH_HANGMaKH = table.Column<string>(type: "varchar(20)", nullable: true),
                    TenKhachHang = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    SDTKhachHang = table.Column<string>(type: "varchar(20)", nullable: true),
                    LaTuKhachHang = table.Column<bool>(type: "bit", nullable: false),
                    NguoiGuiTen = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    VaiTroNguoiGui = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    NoiDung = table.Column<string>(type: "nvarchar(1000)", nullable: false),
                    ThoiGianGui = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DaDoc = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TIN_NHAN_HO_TRO", x => x.MaTinNhan);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DANH_GIA_KHIEU_NAI_LoaiPhanHoi_TrangThai_ThoiGianTao",
                table: "DANH_GIA_KHIEU_NAI",
                columns: new[] { "LoaiPhanHoi", "TrangThai", "ThoiGianTao" });

            migrationBuilder.CreateIndex(
                name: "IX_GIAO_DICH_CONG_NO_B2B_DOI_TACMaDoiTac_ThoiGianGiaoDich",
                table: "GIAO_DICH_CONG_NO_B2B",
                columns: new[] { "DOI_TACMaDoiTac", "ThoiGianGiaoDich" });

            migrationBuilder.CreateIndex(
                name: "IX_TIN_NHAN_HO_TRO_MaPhienChat_ThoiGianGui",
                table: "TIN_NHAN_HO_TRO",
                columns: new[] { "MaPhienChat", "ThoiGianGui" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DANH_GIA_KHIEU_NAI");

            migrationBuilder.DropTable(
                name: "GIAO_DICH_CONG_NO_B2B");

            migrationBuilder.DropTable(
                name: "TIN_NHAN_HO_TRO");
        }
    }
}
