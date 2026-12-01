using System;

namespace HotelManager.Helpers
{
    /// <summary>
    /// Lưu trữ các hằng số chuẩn hóa dùng chung toàn hệ thống (Vai trò, Chính sách phân quyền, Trạng thái nghiệp vụ)
    /// nhằm tránh lỗi gõ sai chuỗi ký tự giữa các phân hệ.
    /// </summary>
    public static class HangSoHeThong
    {
        // =========================================================================
        // 1. TÊN VAI TRÒ CHUẨN THEO BẢNG CHUC_VU (VÀ TÊN CŨ ĐỂ TƯƠNG THÍCH)
        // =========================================================================
        public const string VaiTroQuanTri = "Quản trị viên";
        public const string VaiTroQuanTriCu = "Quản trị viên hệ thống";
        public const string VaiTroGiamDoc = "Giám đốc";
        public const string VaiTroQuanLy = "Quản lý";
        public const string VaiTroLeTan = "Lễ tân";
        public const string VaiTroBuongPhong = "Nhân viên Buồng phòng";
        public const string VaiTroBuongPhongCu = "Buồng phòng";
        public const string VaiTroKyThuat = "Nhân viên Kỹ thuật";
        public const string VaiTroKyThuatCu = "Kỹ thuật";
        public const string VaiTroThuNgan = "Thu ngân Nhà hàng";
        public const string VaiTroPhucVu = "Phục vụ Nhà hàng";
        public const string VaiTroDauBep = "Đầu bếp";
        public const string VaiTroThuKho = "Thủ kho";
        public const string VaiTroSales = "Sales";
        public const string VaiTroKeToan = "Kế toán";
        public const string VaiTroKhachHang = "Khách hàng";

        // =========================================================================
        // 2. TÊN CHÍNH SÁCH PHÂN QUYỀN (AUTHORIZATION POLICIES)
        // =========================================================================
        public const string PolicyQuanTri = "QuanTriVienOnly";
        public const string PolicyQuanLyCap = "QuanLyCapPolicy";
        public const string PolicyNhanSu = "NhanSuPolicy";
        public const string PolicyNoiBo = "NoiBoPolicy";
        public const string PolicyKho = "KhoPolicy";
        public const string PolicyNhaHang = "NhaHangPolicy";
        public const string PolicyThucDon = "ThucDonPolicy";
        public const string PolicyThuNgan = "ThuNganPolicy";
        public const string PolicySoDoPhong = "SoDoPhongPolicy";
        public const string PolicyTienSanh = "TienSanhPolicy";
        public const string PolicySuCo = "SuCoPolicy";
        public const string PolicyBuongPhong = "BuongPhongPolicy";
        public const string PolicyKhachHang = "KhachHangPolicy";
        public const string PolicyHoSoNoiBo = "HoSoNoiBoPolicy";
        public const string PolicyDoiTacB2B = "DoiTacB2BPolicy";
        public const string PolicySales = "SalesPolicy";
        public const string PolicyThanhToan = "ThanhToanPolicy";
        public const string PolicyBaoCao = "BaoCaoPolicy";
        public const string PolicyXemAnhKyc = "XemAnhKycPolicy";

        // =========================================================================
        // 3. TRẠNG THÁI ĐẶT PHÒNG CHUẨN (DAT_PHONG.TrangThaiDatPhong)
        // =========================================================================
        public const string DatPhongChoXacNhan = "Chờ xác nhận";
        public const string DatPhongDaXacNhan = "Đã xác nhận";
        public const string DatPhongDangO = "DANG_O";
        public const string DatPhongDaCheckOut = "Đã check-out";
        public const string DatPhongDaHuy = "Đã hủy";

        // Tập các trạng thái đơn đặt phòng hợp lệ cho phép Check-in và hiển thị trên Sơ đồ phòng
        public static readonly string[] TrangThaiChoCheckIn =
        {
            "Chờ xác nhận",
            "Đã xác nhận",
            "DA_DAT",
            "Chờ nhận phòng"
        };

        // Tập các trạng thái đơn đặt phòng đã kết thúc (không còn giữ phòng)
        public static readonly string[] TrangThaiDaKetThuc =
        {
            "Đã hủy",
            "Đã check-out",
            "Đã hoàn tất"
        };

        // =========================================================================
        // 4. TRẠNG THÁI HÓA ĐƠN NHÀ HÀNG & TỶ LỆ THUẾ/PHÍ THỐNG NHẤT
        // =========================================================================
        public const string HoaDonNHDangPhucVu = "Đang phục vụ";
        public const string HoaDonNHChoThanhToan = "Chờ thanh toán";
        public const string HoaDonNHDaThanhToan = "Đã thanh toán";
        public const string HoaDonNHGhiNoPhong = "Ghi nợ phòng";

        public const decimal TyLePhiPhucVuNhaHang = 0.05m; // 5% phí phục vụ
        public const decimal TyLeThueVAT = 0.10m;          // 10% thuế VAT

        // Các loại dịch vụ nội bộ phòng/khách sạn KHÔNG hiển thị trong Thực đơn Nhà hàng & Gọi món
        public static readonly string[] LoaiDichVuKhongPhaiNhaHang =
        {
            "Minibar",
            "Đền bù",
            "Phụ thu"
        };

        // =========================================================================
        // 5. HÀM ĐIỀU HƯỚNG TRANG CHỦ MẶC ĐỊNH THEO VAI TRÒ
        // =========================================================================
        public static string LayTrangMacDinhTheoVaiTro(string? vaiTro)
        {
            string role = (vaiTro ?? string.Empty).Trim();
            return role switch
            {
                VaiTroQuanTri or VaiTroQuanTriCu => "/QuanTriHeThong/QuanLyTaiKhoan",
                VaiTroGiamDoc => "/QuanLyNhanSu/QuanLyDanhSachNhanVien",
                VaiTroQuanLy => "/QuanLyLichCaNhan/QuanLyLichCaNhan",
                VaiTroLeTan => "/QuanLyTienSanh/Index",
                VaiTroSales or VaiTroBuongPhong or VaiTroBuongPhongCu => "/QuanLySoDoPhong/SoDoPhong",
                VaiTroDauBep => "/QuanLyNhaHang/QuanLyOrder",
                VaiTroPhucVu => "/QuanLyNhaHang/SoDoBan",
                VaiTroThuNgan => "/QuanLyNhaHang/QuayThuNgan",
                VaiTroKyThuat or VaiTroKyThuatCu => "/QuanLySuCo/Index",
                VaiTroThuKho => "/QuanLyKho/QuanLyKho",
                VaiTroKeToan => "/QuanLyThanhToanVaHoaDon/QuanLyHoaDon",
                VaiTroKhachHang => "/QuanLySoDoPhong/TimPhong",
                _ => "/Index"
            };
        }

        // =========================================================================
        // 6. TÍNH HẠNG THÀNH VIÊN & CHIẾT KHẤU THEO ĐIỂM THƯỞNG
        // =========================================================================
        public static string XacDinhHangThanhVien(int diemThuong)
        {
            if (diemThuong < 100) return "Thành viên mới";
            if (diemThuong < 500) return "Bạc";
            if (diemThuong < 1000) return "Vàng";
            return "Kim cương";
        }

        public static decimal LayTyLeGiamGiaTheoHang(string? hangThanhVien)
        {
            return (hangThanhVien ?? string.Empty).Trim() switch
            {
                "Bạc" => 0.03m,
                "Vàng" => 0.05m,
                "Kim cương" => 0.10m,
                _ => 0m
            };
        }

        // =========================================================================
        // 7. CHÍNH SÁCH PHỤ THU CHECK-IN SỚM / CHECK-OUT TRỄ (UC_04 TIỀN SẢNH)
        // =========================================================================
        public const string MaDichVuPhuThuCheckInSom = "PT_CI_SOM";
        public const string MaDichVuPhuThuCheckOutTre = "PT_CO_TRE";
        public const int GioCheckInChuan = 14;   // 14:00
        public const int GioCheckOutChuan = 12;  // 12:00

        /// <summary>
        /// Tính tỷ lệ phần trăm phụ thu Check-in sớm theo khung giờ tiêu chuẩn khách sạn:
        /// Trước 06:00: 100% | 06:00 - trước 09:00: 50% | 09:00 - trước 14:00: 30% | Từ 14:00: 0%.
        /// </summary>
        public static int TinhPhanTramPhuThuCheckInSom(DateTime thoiDiemCheckIn)
        {
            TimeSpan gio = thoiDiemCheckIn.TimeOfDay;
            if (gio < TimeSpan.FromHours(6)) return 100;
            if (gio < TimeSpan.FromHours(9)) return 50;
            if (gio < TimeSpan.FromHours(GioCheckInChuan)) return 30;
            return 0;
        }

        /// <summary>
        /// Tính tỷ lệ phần trăm phụ thu Check-out trễ theo khung giờ tiêu chuẩn khách sạn (ân hạn 15 phút đến 12:15):
        /// Đến 12:15: 0% | Sau 12:15 - 15:00: 30% | Sau 15:00 - 18:00: 50% | Sau 18:00: 100%.
        /// </summary>
        public static int TinhPhanTramPhuThuCheckOutTre(DateTime thoiDiemCheckOut, DateTime? ngayTraDuKien = null)
        {
            if (ngayTraDuKien.HasValue && thoiDiemCheckOut.Date < ngayTraDuKien.Value.Date)
            {
                return 0; // Trả phòng sớm hơn ngày dự kiến -> không phụ thu trễ giờ
            }

            TimeSpan gio = thoiDiemCheckOut.TimeOfDay;
            if (gio <= new TimeSpan(GioCheckOutChuan, 15, 0)) return 0;
            if (gio <= TimeSpan.FromHours(15)) return 30;
            if (gio <= TimeSpan.FromHours(18)) return 50;
            return 100;
        }

        public static int ChuanHoaPhanTramPhuThu(int phanTram)
        {
            return phanTram switch
            {
                30 => 30,
                50 => 50,
                100 => 100,
                _ => 0
            };
        }

        public static decimal TinhTienPhuThuGio(decimal donGiaPhong, int phanTram)
        {
            int pct = ChuanHoaPhanTramPhuThu(phanTram);
            if (pct <= 0 || donGiaPhong <= 0) return 0m;
            return Math.Round(donGiaPhong * pct / 100m, 0);
        }

        public static string MoTaMucPhuThuCheckInSom(int phanTram)
        {
            return ChuanHoaPhanTramPhuThu(phanTram) switch
            {
                100 => "Check-in sớm trước 06:00 (100% giá phòng)",
                50 => "Check-in sớm 06:00 - 09:00 (50% giá phòng)",
                30 => "Check-in sớm 09:00 - 14:00 (30% giá phòng)",
                _ => "Nhận phòng đúng giờ / Miễn phí"
            };
        }

        public static string MoTaMucPhuThuCheckOutTre(int phanTram)
        {
            return ChuanHoaPhanTramPhuThu(phanTram) switch
            {
                100 => "Check-out trễ sau 18:00 (100% giá phòng)",
                50 => "Check-out trễ 15:00 - 18:00 (50% giá phòng)",
                30 => "Check-out trễ 12:15 - 15:00 (30% giá phòng)",
                _ => "Trả phòng đúng giờ / Miễn phí VIP"
            };
        }

        // =========================================================================
        // 8. ÁNH XẠ CLASS MÀU SẮC PHÂN BIỆT CHO TỪNG CHỨC VỤ / VAI TRÒ (SÁNG & TỐI)
        // =========================================================================
        public static string LayCssClassVaiTro(string? vaiTro)
        {
            string role = (vaiTro ?? string.Empty).Trim();
            return role switch
            {
                VaiTroQuanTri or VaiTroQuanTriCu => "role-admin",
                VaiTroGiamDoc => "role-director",
                VaiTroQuanLy => "role-manager",
                VaiTroLeTan => "role-reception",
                VaiTroBuongPhong or VaiTroBuongPhongCu => "role-housekeeping",
                VaiTroKyThuat or VaiTroKyThuatCu => "role-tech",
                VaiTroDauBep => "role-chef",
                VaiTroPhucVu => "role-waiter",
                VaiTroThuNgan => "role-cashier",
                VaiTroSales => "role-sales",
                VaiTroKeToan => "role-accountant",
                VaiTroThuKho => "role-warehouse",
                VaiTroKhachHang => "role-customer",
                _ => "role-default"
            };
        }
    }
}
