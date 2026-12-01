using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HotelManager.Pages.QuanLySoDoPhong
{
    /// <summary>
    /// Trang Tất toán Hóa đơn Check-out & Xem lại Biên lai thanh toán (P2).
    /// Thực hiện tổng hợp tiền phòng, dịch vụ Minibar/Đền bù, nhà hàng ghi nợ, chiết khấu hạng thành viên,
    /// thuế VAT, khấu trừ cọc, tạo HOA_DON & THANH_TOAN và cộng điểm thưởng KHACH_HANG.
    /// </summary>
    [Authorize]
    public class HoaDonCheckoutModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HoaDonCheckoutModel> _logger;

        public HoaDonCheckoutModel(ApplicationDbContext context, ILogger<HoaDonCheckoutModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        public class DongChiTietHoaDon
        {
            public string HangMuc { get; set; } = string.Empty;
            public string MoTa { get; set; } = string.Empty;
            public int SoLuong { get; set; }
            public decimal DonGia { get; set; }
            public decimal ThanhTien { get; set; }
        }

        // Thuộc tính Binding nhận dữ liệu từ Form tất toán (PascalCase + [BindProperty])
        [BindProperty(SupportsGet = true)]
        public string MaDatPhong { get; set; } = string.Empty;

        [BindProperty]
        public string PhuongThucThanhToan { get; set; } = "Tiền mặt";

        [BindProperty]
        public string? MaGiaoDichNgoai { get; set; }

        [BindProperty]
        public int PhanTramPhuThuCheckOutTreChon { get; set; } = 0;

        [BindProperty]
        public string? LyDoPhuThuCheckOutTre { get; set; }

        // Dữ liệu hiển thị trên giao diện hóa đơn
        public DAT_PHONG DatPhong { get; set; } = new DAT_PHONG();
        public KHACH_HANG KhachHang { get; set; } = new KHACH_HANG();
        public PHONG Phong { get; set; } = new PHONG();
        public HOA_DON? HoaDonDaChot { get; set; }
        public THANH_TOAN? ThanhToanDaChot { get; set; }
        public List<DongChiTietHoaDon> DanhSachChiTiet { get; set; } = new List<DongChiTietHoaDon>();

        public int SoDemO { get; set; }
        public int SoDemTheoDon { get; set; }
        public decimal DonGiaPhongHienTai { get; set; }
        public decimal PhuThuCheckInSomHienTai { get; set; }
        public decimal PhuThuCheckOutTreHienTai { get; set; }
        public int PhanTramGoiYCheckOutTre { get; set; }
        public decimal TienGoiYCheckOutTre { get; set; }
        public decimal TienPhong { get; set; }
        public decimal TienDichVu { get; set; }
        public decimal TienNhaHang { get; set; }
        public decimal TyLeGiamGia { get; set; }
        public decimal TienGiamGia { get; set; }
        public decimal TienThueVAT { get; set; }
        public decimal TienCocDaTru { get; set; }
        public decimal TongTienThanhToan { get; set; }
        public int DiemThuongDuKien { get; set; }
        public bool CoTheChotThanhToan { get; set; }

        [TempData] public string? ThongBao { get; set; }
        [TempData] public string? ThongBaoLoi { get; set; }

        private bool LaLeTanHoacQuanLy =>
            User.IsInRole(HangSoHeThong.VaiTroLeTan)
            || User.IsInRole(HangSoHeThong.VaiTroQuanLy)
            || User.IsInRole(HangSoHeThong.VaiTroGiamDoc);

        // Hàm phụ trợ: Nạp dữ liệu hóa đơn & tính toán chi tiết hoàn toàn bằng LINQ
        private async Task<IActionResult?> TaiDuLieuHoaDonAsync(string maDatPhong)
        {
            var dp = await _context.DAT_PHONG.AsNoTracking().FirstOrDefaultAsync(d => d.MaDatPhong == maDatPhong);
            if (dp == null) return NotFound("Không tìm thấy đơn đặt phòng.");

            // Bảo mật chống IDOR: Chỉ Lễ tân/Quản lý/Giám đốc hoặc chính chủ đơn đặt phòng mới được xem hóa đơn
            if (!LaLeTanHoacQuanLy)
            {
                var tk = await _context.TAI_KHOAN.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.TenDangNhap == User.Identity!.Name);
                if (tk == null || tk.KHACH_HANGMaKH != dp.KHACH_HANGMaKH)
                    return Forbid();
            }

            DatPhong = dp;
            KhachHang = await _context.KHACH_HANG.AsNoTracking()
                .FirstOrDefaultAsync(k => k.MaKH == dp.KHACH_HANGMaKH) ?? new KHACH_HANG();

            var dsChiTietPhong = await _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                .Where(c => c.DAT_PHONGMaDatPhong == dp.MaDatPhong)
                .ToListAsync();

            var maPhongList = dsChiTietPhong
                .Where(c => !string.IsNullOrEmpty(c.PHONGMaPhong))
                .Select(c => c.PHONGMaPhong!)
                .Distinct()
                .ToList();

            var dsPhongBooking = maPhongList.Any()
                ? await _context.PHONG.AsNoTracking().Where(p => maPhongList.Contains(p.MaPhong)).ToListAsync()
                : new List<PHONG>();

            var chiTietPhong = dsChiTietPhong.FirstOrDefault();
            Phong = dsPhongBooking.FirstOrDefault() ?? new PHONG();

            HoaDonDaChot = await _context.HOA_DON.AsNoTracking()
                .OrderByDescending(h => h.NgayLap)
                .FirstOrDefaultAsync(h => h.DAT_PHONGMaDatPhong == dp.MaDatPhong);

            if (HoaDonDaChot != null)
            {
                ThanhToanDaChot = await _context.THANH_TOAN.AsNoTracking()
                    .OrderByDescending(t => t.ThoiGianGiaoDich)
                    .FirstOrDefaultAsync(t => t.HOA_DONMaHoaDon == HoaDonDaChot.MaHoaDon);
            }

            // 1. Tính tiền phòng cho TẤT CẢ các phòng trong đơn (hỗ trợ cả phòng lẻ và đơn Đoàn B2B nhiều phòng)
            DateTime mocNhan = dp.NgayNhan ?? DateTime.Now;
            DateTime mocTra = (HoaDonDaChot?.NgayLap) ?? (dp.TrangThaiDatPhong == HangSoHeThong.DatPhongDaCheckOut && dp.NgayTra.HasValue ? dp.NgayTra.Value : DateTime.Now);
            int soDemThucTe = Math.Max(1, (mocTra.Date - mocNhan.Date).Days);
            SoDemTheoDon = Math.Max(1, chiTietPhong?.SoNgayO ?? (dp.NgayTra.HasValue ? (dp.NgayTra.Value.Date - mocNhan.Date).Days : 1));
            SoDemO = Math.Max(soDemThucTe, SoDemTheoDon);

            decimal donGiaPhong = chiTietPhong?.DonGia ?? (Phong.GiaTheoNgay ?? 0m);
            DonGiaPhongHienTai = donGiaPhong;
            TienPhong = 0m;

            if (dsChiTietPhong.Any())
            {
                var phongMap = dsPhongBooking.ToDictionary(p => p.MaPhong);
                foreach (var ctP in dsChiTietPhong)
                {
                    var pObj = (!string.IsNullOrEmpty(ctP.PHONGMaPhong) && phongMap.TryGetValue(ctP.PHONGMaPhong, out var pFound)) ? pFound : Phong;
                    int soDemPhong = Math.Max(soDemThucTe, Math.Max(1, ctP.SoNgayO));
                    decimal giaP = ctP.DonGia ?? (pObj.GiaTheoNgay ?? 0m);
                    decimal thanhTienP = giaP * soDemPhong;
                    TienPhong += thanhTienP;

                    DanhSachChiTiet.Add(new DongChiTietHoaDon
                    {
                        HangMuc = "Tiền phòng",
                        MoTa = $"Phòng {pObj.SoPhong} ({pObj.LoaiPhong}) - Từ {mocNhan:dd/MM/yyyy} đến {(dp.NgayTra ?? mocTra):dd/MM/yyyy}",
                        SoLuong = soDemPhong,
                        DonGia = giaP,
                        ThanhTien = thanhTienP
                    });
                }
            }
            else
            {
                TienPhong = donGiaPhong * SoDemO;
                DanhSachChiTiet.Add(new DongChiTietHoaDon
                {
                    HangMuc = "Tiền phòng",
                    MoTa = $"Phòng {Phong.SoPhong} ({Phong.LoaiPhong}) - Từ {mocNhan:dd/MM/yyyy} đến {(dp.NgayTra ?? mocTra):dd/MM/yyyy}",
                    SoLuong = SoDemO,
                    DonGia = donGiaPhong,
                    ThanhTien = TienPhong
                });
            }

            // 2. Tổng hợp các dịch vụ Minibar, Phụ thu Check-in sớm/Check-out trễ & Đền bù sự cố phát sinh trong kỳ lưu trú
            var dsDichVuPhong = await _context.CHI_TIET_DICH_VU.AsNoTracking()
                .Where(c => c.DAT_PHONGMaDatPhong == dp.MaDatPhong
                         || (string.IsNullOrEmpty(c.DAT_PHONGMaDatPhong)
                             && string.IsNullOrEmpty(c.HOA_DON_NHA_HANGMaHoaDonNhaHang)
                             && c.PHONGMaPhong != null && maPhongList.Contains(c.PHONGMaPhong)
                             && c.ThoiGianSuDung >= mocNhan.AddMinutes(-5)
                             && c.ThoiGianSuDung <= mocTra.AddMinutes(5)))
                .ToListAsync();

            var tenDvDict = await _context.DICH_VU.AsNoTracking()
                .ToDictionaryAsync(d => d.MaDichVu, d => d.TenDichVu ?? d.MaDichVu);

            TienDichVu = 0m;
            PhuThuCheckInSomHienTai = 0m;
            PhuThuCheckOutTreHienTai = 0m;

            foreach (var ct in dsDichVuPhong)
            {
                decimal tt = ct.ThanhTien ?? ((ct.DonGia ?? 0m) * (ct.SoLuong ?? 1));
                TienDichVu += tt;
                string tenDv = (!string.IsNullOrEmpty(ct.DICH_VUMaDichVu) && tenDvDict.TryGetValue(ct.DICH_VUMaDichVu, out var name))
                    ? name : "Dịch vụ phòng / Minibar";

                bool laPhuThuGio = ct.DICH_VUMaDichVu == HangSoHeThong.MaDichVuPhuThuCheckInSom
                                || ct.DICH_VUMaDichVu == HangSoHeThong.MaDichVuPhuThuCheckOutTre;
                if (ct.DICH_VUMaDichVu == HangSoHeThong.MaDichVuPhuThuCheckInSom) PhuThuCheckInSomHienTai += tt;
                if (ct.DICH_VUMaDichVu == HangSoHeThong.MaDichVuPhuThuCheckOutTre) PhuThuCheckOutTreHienTai += tt;

                DanhSachChiTiet.Add(new DongChiTietHoaDon
                {
                    HangMuc = laPhuThuGio ? "Phụ thu giờ" : "Dịch vụ / Minibar",
                    MoTa = tenDv,
                    SoLuong = ct.SoLuong ?? 1,
                    DonGia = ct.DonGia ?? tt,
                    ThanhTien = tt
                });
            }

            // Gợi ý Phụ thu Check-out trễ theo đồng hồ hệ thống tại thời điểm thanh toán
            PhanTramGoiYCheckOutTre = HangSoHeThong.TinhPhanTramPhuThuCheckOutTre(DateTime.Now, dp.NgayTra);
            TienGoiYCheckOutTre = HangSoHeThong.TinhTienPhuThuGio(donGiaPhong, PhanTramGoiYCheckOutTre);
            if (PhuThuCheckOutTreHienTai == 0 && PhanTramGoiYCheckOutTre > 0)
            {
                PhanTramPhuThuCheckOutTreChon = PhanTramGoiYCheckOutTre;
            }

            // 3. Tổng hợp các hóa đơn Nhà hàng ghi nợ về phòng (loại trừ hóa đơn Đã Hủy)
            var dsNhaHangGhiNo = await _context.HOA_DON_NHA_HANG.AsNoTracking()
                .Where(h => h.DAT_PHONGMaDatPhong == dp.MaDatPhong
                         && h.HinhThucThanhToan != "Đã Hủy"
                         && h.TrangThaiThanhToan != "Đã Hủy")
                .ToListAsync();

            TienNhaHang = 0m;
            foreach (var hdNH in dsNhaHangGhiNo)
            {
                decimal ttNH = hdNH.ThanhTien ?? 0m;
                TienNhaHang += ttNH;
                DanhSachChiTiet.Add(new DongChiTietHoaDon
                {
                    HangMuc = "Nhà hàng (Ghi nợ)",
                    MoTa = $"Hóa đơn nhà hàng #{hdNH.MaHoaDonNhaHang} (đã gồm VAT & phí phục vụ)",
                    SoLuong = 1,
                    DonGia = ttNH,
                    ThanhTien = ttNH
                });
            }

            // 4. Nếu hóa đơn đã chốt trước đó thì hiển thị đúng số liệu đã lưu, ngược lại tính mới theo chính sách
            if (HoaDonDaChot != null)
            {
                TienPhong = HoaDonDaChot.TienPhong ?? TienPhong;
                TienDichVu = HoaDonDaChot.TienDichVu ?? TienDichVu;
                TienNhaHang = HoaDonDaChot.TienNhaHang ?? TienNhaHang;
                TienGiamGia = HoaDonDaChot.TienGiamGia ?? 0m;
                TienThueVAT = HoaDonDaChot.TienThueVAT ?? 0m;
                TienCocDaTru = HoaDonDaChot.TienCocDaTru ?? 0m;
                TongTienThanhToan = HoaDonDaChot.TongTienThanhToan ?? 0m;
                CoTheChotThanhToan = false;
            }
            else
            {
                TyLeGiamGia = HangSoHeThong.LayTyLeGiamGiaTheoHang(KhachHang.HangThanhVien);
                TienGiamGia = Math.Round(TienPhong * TyLeGiamGia, 0);
                TienThueVAT = Math.Round((TienPhong - TienGiamGia + TienDichVu) * HangSoHeThong.TyLeThueVAT, 0);
                TienCocDaTru = dp.TienCoc ?? 0m;
                TongTienThanhToan = Math.Max(0, (TienPhong - TienGiamGia + TienDichVu + TienThueVAT + TienNhaHang) - TienCocDaTru);
                DiemThuongDuKien = (int)Math.Floor(TongTienThanhToan / 100000m);
                CoTheChotThanhToan = LaLeTanHoacQuanLy && dp.TrangThaiDatPhong == HangSoHeThong.DatPhongDangO;
            }

            return null;
        }

        public async Task<IActionResult> OnGetAsync(string maDatPhong)
        {
            if (string.IsNullOrWhiteSpace(maDatPhong))
                return RedirectToPage("/QuanLySoDoPhong/SoDoPhong");

            MaDatPhong = maDatPhong;
            var err = await TaiDuLieuHoaDonAsync(maDatPhong);
            return err ?? Page();
        }

        // Cập nhật / Áp dụng hoặc Miễn Phụ thu Check-out trễ ngay trên màn hình Hóa đơn trước khi chốt thanh toán
        public async Task<IActionResult> OnPostCapNhatPhuThuCheckOutTreAsync()
        {
            if (!LaLeTanHoacQuanLy) return Forbid();
            if (string.IsNullOrWhiteSpace(MaDatPhong)) return RedirectToPage("/QuanLySoDoPhong/SoDoPhong");

            try
            {
                var datPhongDb = await _context.DAT_PHONG.AsNoTracking().FirstOrDefaultAsync(d => d.MaDatPhong == MaDatPhong);
                if (datPhongDb == null || datPhongDb.TrangThaiDatPhong != HangSoHeThong.DatPhongDangO)
                {
                    ThongBaoLoi = "Chỉ có thể cập nhật phụ thu Check-out trễ khi đơn phòng đang ở và chưa chốt hóa đơn!";
                    return RedirectToPage(new { maDatPhong = MaDatPhong });
                }

                bool daChot = await _context.HOA_DON.AsNoTracking().AnyAsync(h => h.DAT_PHONGMaDatPhong == MaDatPhong);
                if (daChot)
                {
                    ThongBaoLoi = "Hóa đơn này đã chốt thanh toán trước đó!";
                    return RedirectToPage(new { maDatPhong = MaDatPhong });
                }

                var chiTietPhong = await _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                    .FirstOrDefaultAsync(c => c.DAT_PHONGMaDatPhong == MaDatPhong);
                var phongDb = chiTietPhong != null
                    ? await _context.PHONG.AsNoTracking().FirstOrDefaultAsync(p => p.MaPhong == chiTietPhong.PHONGMaPhong)
                    : null;

                decimal donGiaPhong = chiTietPhong?.DonGia ?? (phongDb?.GiaTheoNgay ?? 0m);
                int pct = HangSoHeThong.ChuanHoaPhanTramPhuThu(PhanTramPhuThuCheckOutTreChon);
                decimal soTien = HangSoHeThong.TinhTienPhuThuGio(donGiaPhong, pct);

                // Xóa bản ghi phụ thu Check-out trễ cũ (nếu có) để tránh cộng dồn trùng
                var cu = await _context.CHI_TIET_DICH_VU
                    .Where(c => c.DAT_PHONGMaDatPhong == MaDatPhong && c.DICH_VUMaDichVu == HangSoHeThong.MaDichVuPhuThuCheckOutTre)
                    .ToListAsync();
                if (cu.Any())
                {
                    _context.CHI_TIET_DICH_VU.RemoveRange(cu);
                }

                DateTime now = DateTime.Now;
                if (pct > 0 && soTien > 0)
                {
                    var dv = await _context.DICH_VU.FirstOrDefaultAsync(d => d.MaDichVu == HangSoHeThong.MaDichVuPhuThuCheckOutTre);
                    if (dv == null)
                    {
                        dv = new DICH_VU
                        {
                            MaDichVu = HangSoHeThong.MaDichVuPhuThuCheckOutTre,
                            TenDichVu = "Phụ thu Check-out trễ",
                            LoaiDichVu = "Phụ thu",
                            DonGia = 0m,
                            DonViTinh = "Lần",
                            ConMon = true
                        };
                        _context.DICH_VU.Add(dv);
                        await _context.SaveChangesAsync();
                    }

                    _context.CHI_TIET_DICH_VU.Add(new CHI_TIET_DICH_VU
                    {
                        MaChiTietDichVu = BaoMatHelper.SinhMaNgauNhien("DV"),
                        DICH_VUMaDichVu = dv.MaDichVu,
                        DAT_PHONGMaDatPhong = MaDatPhong,
                        PHONGMaPhong = phongDb?.MaPhong,
                        KHACH_HANGMaKH = datPhongDb.KHACH_HANGMaKH,
                        SoLuong = 1,
                        DonGia = soTien,
                        ThanhTien = soTien,
                        ThoiGianSuDung = now
                    });
                }

                string chiTietLog = pct > 0
                    ? $"Áp dụng Phụ thu Check-out trễ {pct}% ({soTien:N0}đ) tại Hóa đơn Check-out phòng {phongDb?.SoPhong} (Đơn {MaDatPhong})."
                    : $"Miễn/Gỡ Phụ thu Check-out trễ (0đ) tại Hóa đơn Check-out phòng {phongDb?.SoPhong} (Đơn {MaDatPhong}).";
                if (!string.IsNullOrWhiteSpace(LyDoPhuThuCheckOutTre))
                {
                    chiTietLog += $" Lý do: {LyDoPhuThuCheckOutTre.Trim()}";
                }

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Lễ tân",
                    HanhDong = pct > 0 ? "Phụ thu Check-out trễ" : "Miễn Phụ thu Check-out trễ",
                    ChiTiet = chiTietLog.Length > 255 ? chiTietLog.Substring(0, 255) : chiTietLog,
                    ThoiGian = now
                });

                await _context.SaveChangesAsync();

                ThongBao = pct > 0
                    ? $"Đã áp dụng Phụ thu Check-out trễ {pct}% ({soTien:N0}đ) và tự động tính lại tổng hóa đơn!"
                    : "Đã gỡ/miễn Phụ thu Check-out trễ (0đ) và tính lại tổng hóa đơn!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi cập nhật phụ thu Check-out trễ cho đơn {MaDP}", MaDatPhong);
                ThongBaoLoi = $"Lỗi khi cập nhật phụ thu Check-out trễ: {ex.Message}";
            }

            return RedirectToPage(new { maDatPhong = MaDatPhong });
        }

        // Xác nhận thu tiền & chốt hóa đơn Check-out trong 1 Transaction duy nhất
        public async Task<IActionResult> OnPostXacNhanThanhToanAsync()
        {
            if (!LaLeTanHoacQuanLy) return Forbid();
            if (string.IsNullOrWhiteSpace(MaDatPhong)) return RedirectToPage("/QuanLySoDoPhong/SoDoPhong");

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var err = await TaiDuLieuHoaDonAsync(MaDatPhong);
                if (err != null) return err;

                if (HoaDonDaChot != null)
                {
                    ThongBaoLoi = "Đơn đặt phòng này đã được lập hóa đơn và tất toán trước đó!";
                    return RedirectToPage(new { maDatPhong = MaDatPhong });
                }

                var datPhongDb = await _context.DAT_PHONG.FirstOrDefaultAsync(d => d.MaDatPhong == MaDatPhong);
                if (datPhongDb == null || datPhongDb.TrangThaiDatPhong != HangSoHeThong.DatPhongDangO)
                {
                    ThongBaoLoi = "Đơn đặt phòng không còn ở trạng thái Đang ở để thực hiện Check-out!";
                    return RedirectToPage(new { maDatPhong = MaDatPhong });
                }

                DateTime now = DateTime.Now;
                string maHoaDon = BaoMatHelper.SinhMaNgauNhien("HDP");

                // 1. Tạo bản ghi Hóa đơn tổng hợp HOA_DON
                var hoaDonMoi = new HOA_DON
                {
                    MaHoaDon = maHoaDon,
                    KHACH_HANGMaKH = datPhongDb.KHACH_HANGMaKH,
                    NHAN_VIENMaNV = User.FindFirst("MaNV")?.Value,
                    DAT_PHONGMaDatPhong = datPhongDb.MaDatPhong,
                    NgayLap = now,
                    TienPhong = TienPhong,
                    TienDichVu = TienDichVu,
                    TienNhaHang = TienNhaHang,
                    TienThueVAT = TienThueVAT,
                    TienCocDaTru = TienCocDaTru,
                    TienGiamGia = TienGiamGia,
                    TongTienThanhToan = TongTienThanhToan,
                    TrangThaiThanhToan = "Đã thanh toán"
                };
                _context.HOA_DON.Add(hoaDonMoi);

                // 2. Tạo bản ghi Giao dịch thanh toán THANH_TOAN
                _context.THANH_TOAN.Add(new THANH_TOAN
                {
                    MaThanhToan = BaoMatHelper.SinhMaNgauNhien("TT"),
                    HOA_DONMaHoaDon = maHoaDon,
                    SoTien = TongTienThanhToan,
                    PhuongThucThanhToan = string.IsNullOrWhiteSpace(PhuongThucThanhToan) ? "Tiền mặt" : PhuongThucThanhToan.Trim(),
                    MaGiaoDichNgoai = MaGiaoDichNgoai?.Trim(),
                    ThoiGianGiaoDich = now,
                    TrangThaiGiaoDich = "Thành công"
                });

                // 3. Chốt các hóa đơn nhà hàng ghi nợ về phòng sang Đã thanh toán
                var dsNhaHangNo = await _context.HOA_DON_NHA_HANG
                    .Where(h => h.DAT_PHONGMaDatPhong == datPhongDb.MaDatPhong)
                    .ToListAsync();
                foreach (var hdNH in dsNhaHangNo)
                {
                    hdNH.TrangThaiThanhToan = HangSoHeThong.HoaDonNHDaThanhToan;
                    hdNH.HinhThucThanhToan = "Đã Thanh Toán (Gộp phòng)";
                }

                // 4. Hoàn tất đơn đặt phòng, đóng phiếu lưu trú & giải phóng phòng về Trống - Bẩn
                await HoanTatTraPhongVaGiaiPhongPhongAsync(datPhongDb, now);

                // 5. Cộng điểm thưởng tích lũy (1 điểm / 100.000đ) và tự động xét nâng hạng thành viên
                int diemCong = (int)Math.Floor(TongTienThanhToan / 100000m);
                var khachDb = await _context.KHACH_HANG.FirstOrDefaultAsync(k => k.MaKH == datPhongDb.KHACH_HANGMaKH);
                if (khachDb != null)
                {
                    int tongDiemMoi = (khachDb.DiemThuong ?? 0) + diemCong;
                    khachDb.DiemThuong = tongDiemMoi;
                    khachDb.HangThanhVien = HangSoHeThong.XacDinhHangThanhVien(tongDiemMoi);
                    _context.KHACH_HANG.Update(khachDb);
                }

                // 6. Ghi nhật ký hệ thống
                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Lễ tân",
                    HanhDong = "Tất toán Check-out",
                    ChiTiet = $"Chốt hóa đơn {maHoaDon} cho Phòng {Phong.SoPhong} (Đơn {datPhongDb.MaDatPhong}): {TongTienThanhToan:N0}đ ({PhuongThucThanhToan}), +{diemCong} điểm thưởng.",
                    ThoiGian = now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                ThongBao = $"Tất toán hóa đơn {maHoaDon} thành công ({TongTienThanhToan:N0}đ)! Khách được cộng +{diemCong} điểm thưởng.";
                return RedirectToPage(new { maDatPhong = MaDatPhong });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi tất toán hóa đơn Check-out cho đơn {MaDP}", MaDatPhong);
                ThongBaoLoi = "Đã xảy ra lỗi hệ thống khi chốt hóa đơn Check-out.";
                return RedirectToPage(new { maDatPhong = MaDatPhong });
            }
        }

        // Lập hóa đơn Check-out ở trạng thái "Chưa thanh toán" để Lễ tân / Kế toán Tách, Chia (2–10 phần) hoặc Ghép nhiều hóa đơn
        public async Task<IActionResult> OnPostLapHoaDonChoThuAsync()
        {
            if (!LaLeTanHoacQuanLy) return Forbid();
            if (string.IsNullOrWhiteSpace(MaDatPhong)) return RedirectToPage("/QuanLySoDoPhong/SoDoPhong");

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var err = await TaiDuLieuHoaDonAsync(MaDatPhong);
                if (err != null) return err;

                if (HoaDonDaChot != null)
                {
                    ThongBaoLoi = "Đơn đặt phòng này đã được lập hóa đơn trước đó!";
                    return RedirectToPage(new { maDatPhong = MaDatPhong });
                }

                var datPhongDb = await _context.DAT_PHONG.FirstOrDefaultAsync(d => d.MaDatPhong == MaDatPhong);
                if (datPhongDb == null || datPhongDb.TrangThaiDatPhong != HangSoHeThong.DatPhongDangO)
                {
                    ThongBaoLoi = "Đơn đặt phòng không còn ở trạng thái Đang ở để lập hóa đơn Check-out!";
                    return RedirectToPage(new { maDatPhong = MaDatPhong });
                }

                DateTime now = DateTime.Now;
                string maHoaDon = BaoMatHelper.SinhMaNgauNhien("HDP");

                // 1. Tạo hóa đơn tổng hợp ở trạng thái "Chưa thanh toán" để phục vụ Chia / Tách / Ghép tại Quầy Hóa đơn
                var hoaDonChoThu = new HOA_DON
                {
                    MaHoaDon = maHoaDon,
                    KHACH_HANGMaKH = datPhongDb.KHACH_HANGMaKH,
                    NHAN_VIENMaNV = User.FindFirst("MaNV")?.Value,
                    DAT_PHONGMaDatPhong = datPhongDb.MaDatPhong,
                    NgayLap = now,
                    TienPhong = TienPhong,
                    TienDichVu = TienDichVu,
                    TienNhaHang = TienNhaHang,
                    TienThueVAT = TienThueVAT,
                    TienCocDaTru = TienCocDaTru,
                    TienGiamGia = TienGiamGia,
                    TongTienThanhToan = TongTienThanhToan,
                    TrangThaiThanhToan = "Chưa thanh toán"
                };
                _context.HOA_DON.Add(hoaDonChoThu);

                // 2. Chuyển trạng thái đơn đặt phòng sang Đã check-out & giải phóng phòng về Trống - Bẩn
                await HoanTatTraPhongVaGiaiPhongPhongAsync(datPhongDb, now);

                // 3. Ghi nhật ký hệ thống
                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Lễ tân",
                    HanhDong = "Lập hóa đơn Check-out chờ thu",
                    ChiTiet = $"Lập hóa đơn chờ thanh toán {maHoaDon} cho Phòng {Phong.SoPhong} (Đơn {datPhongDb.MaDatPhong}, tổng {TongTienThanhToan:N0}đ) để Tách/Chia/Ghép.",
                    ThoiGian = now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["ThongBao"] = $"Đã hoàn tất Check-out Phòng {Phong.SoPhong} và lập hóa đơn chờ thu [{maHoaDon}] ({TongTienThanhToan:N0}đ). Bạn có thể bấm Chia đều / Tách / Ghép ngay bên dưới rồi thanh toán từng phần!";
                return RedirectToPage("/QuanLyThanhToanVaHoaDon/QuanLyHoaDon", new { TuKhoa = maHoaDon });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi lập hóa đơn chờ thu cho đơn {MaDP}", MaDatPhong);
                ThongBaoLoi = "Đã xảy ra lỗi hệ thống khi lập hóa đơn chờ thu.";
                return RedirectToPage(new { maDatPhong = MaDatPhong });
            }
        }

        private async Task HoanTatTraPhongVaGiaiPhongPhongAsync(DAT_PHONG datPhongDb, DateTime now)
        {
            datPhongDb.TrangThaiDatPhong = HangSoHeThong.DatPhongDaCheckOut;
            datPhongDb.NgayTra = now;
            _context.DAT_PHONG.Update(datPhongDb);

            // Giải phóng TẤT CẢ các phòng thuộc đơn đặt phòng (hỗ trợ cả phòng lẻ và đơn Khách đoàn B2B)
            var maPhongs = await _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                .Where(c => c.DAT_PHONGMaDatPhong == datPhongDb.MaDatPhong && !string.IsNullOrEmpty(c.PHONGMaPhong))
                .Select(c => c.PHONGMaPhong!)
                .Distinct()
                .ToListAsync();

            if (!maPhongs.Any() && !string.IsNullOrWhiteSpace(Phong.MaPhong))
                maPhongs.Add(Phong.MaPhong);

            if (maPhongs.Any())
            {
                var phieuLuuTrus = await _context.PHIEU_LUU_TRU
                    .Where(p => p.PHONGMaPhong != null && maPhongs.Contains(p.PHONGMaPhong) && p.TrangThaiLuuTru == "DANG_LUU_TRU")
                    .ToListAsync();
                foreach (var plt in phieuLuuTrus)
                {
                    plt.ThoiGianCheckOut = now;
                    plt.TrangThaiLuuTru = "DA_CHECK_OUT";
                }

                // Giải phóng trạng thái vật lý mọi phòng về Trống - Bẩn chờ Buồng phòng dọn (kể cả phòng đang Sạch trước khi trả)
                var dsPhongDb = await _context.PHONG.Where(p => maPhongs.Contains(p.MaPhong)).ToListAsync();
                foreach (var phongDb in dsPhongDb)
                {
                    if (string.IsNullOrWhiteSpace(phongDb.MaTrangThai)) continue;
                    var ttDb = await _context.TRANG_THAI_PHONG.FirstOrDefaultAsync(t => t.MaTrangThai == phongDb.MaTrangThai);
                    if (ttDb != null)
                    {
                        ttDb.TrangThaiPhong = "Trống";
                        if (!string.Equals(ttDb.TrangThaiVeSinh?.Trim(), "Đang dọn dẹp", StringComparison.OrdinalIgnoreCase))
                        {
                            ttDb.TrangThaiVeSinh = "Bẩn";
                            ttDb.ThoiGianDonVeSinh = now.AddDays(-1);
                        }
                    }
                }
            }
        }
    }
}
