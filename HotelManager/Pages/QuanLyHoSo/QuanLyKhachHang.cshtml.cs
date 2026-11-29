using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace HotelManager.Pages.QuanLyHoSo
{
    /// <summary>
    /// Trang Quản lý Hồ sơ Khách hàng dành cho Lễ tân, Sales, Quản lý và Giám đốc (UC_05).
    /// Hỗ trợ tra cứu hồ sơ 360°, nhận diện & nâng hạng VIP, gắn/gỡ cờ Blacklist,
    /// ghi nhận cảnh báo yêu cầu đặc biệt, và theo dõi lịch sử lưu trú + điểm thưởng.
    /// </summary>
    [Authorize(Policy = HangSoHeThong.PolicyHoSoNoiBo)]
    public class QuanLyKhachHangModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<QuanLyKhachHangModel> _logger;

        public QuanLyKhachHangModel(ApplicationDbContext context, ILogger<QuanLyKhachHangModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        public class KhachHangViewModel
        {
            public string MaKH { get; set; } = string.Empty;
            public string HoTen { get; set; } = string.Empty;
            public string SoCCCD { get; set; } = string.Empty;
            public string SDT { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string GioiTinh { get; set; } = string.Empty;
            public string NgaySinhStr { get; set; } = string.Empty;
            public string NgaySinhInput { get; set; } = string.Empty;
            public int DiemThuong { get; set; }
            public string HangThanhVien { get; set; } = "Thành viên mới";
            public decimal TyLeGiamGia { get; set; }
            public bool LaVIP => HangThanhVien == "Vàng" || HangThanhVien == "Kim cương";
            public bool LaBlacklist { get; set; }
            public string YeuCauDacBiet { get; set; } = string.Empty;
            public int SoLanDatPhong { get; set; }
            public int SoLanDaCheckOut { get; set; }
            public decimal TongChiTieu { get; set; }
            public string LichSuLuuTruJson { get; set; } = "[]";
            public string LichSuPhanHoiJson { get; set; } = "[]";
        }

        // === BỘ LỌC TÌM KIẾM ===
        [BindProperty(SupportsGet = true)]
        public string? TuKhoa { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? HangLoc { get; set; } = "Tất cả";

        [BindProperty(SupportsGet = true)]
        public string? TrangThaiLoc { get; set; } = "Tất cả";

        // === BINDING THÊM / SỬA HỒ SƠ KHÁCH HÀNG ===
        [BindProperty]
        public string? MaKHInput { get; set; }

        [BindProperty]
        public string HoTenInput { get; set; } = string.Empty;

        [BindProperty]
        public string? SoCCCDInput { get; set; }

        [BindProperty]
        public string? SDTInput { get; set; }

        [BindProperty]
        public string? EmailInput { get; set; }

        [BindProperty]
        public string? GioiTinhInput { get; set; } = "Nam";

        [BindProperty]
        public DateTime? NgaySinhInput { get; set; }

        [BindProperty]
        public int DiemThuongInput { get; set; } = 0;

        [BindProperty]
        public string? HangThanhVienInput { get; set; }

        [BindProperty]
        public string? YeuCauDacBietInput { get; set; }

        // === BINDING BLACKLIST ===
        [BindProperty]
        public string MaKHBlacklist { get; set; } = string.Empty;

        [BindProperty]
        public string? LyDoBlacklist { get; set; }

        // === DỮ LIỆU VIEW & KPI ===
        public List<KhachHangViewModel> DanhSachKhachHang { get; set; } = new List<KhachHangViewModel>();
        public int TongSoKhachHang { get; set; }
        public int SoKhachVIP { get; set; }
        public int SoKhachBlacklist { get; set; }
        public int SoKhachCoYeuCauDacBiet { get; set; }

        // Tách riêng phần Ghi chú yêu cầu đặc biệt khỏi chuỗi KYC|loai|truoc|sau (nếu có) để không làm mất ảnh giấy tờ
        private static string TachYeuCauDacBiet(string? ghiChuRaw)
        {
            if (string.IsNullOrWhiteSpace(ghiChuRaw)) return string.Empty;
            if (!ghiChuRaw.StartsWith("KYC|", StringComparison.OrdinalIgnoreCase))
                return ghiChuRaw.Trim();

            var parts = ghiChuRaw.Split('|');
            if (parts.Length >= 5 && parts[4].StartsWith("NOTE:", StringComparison.OrdinalIgnoreCase))
                return parts[4].Substring(5).Trim();

            return string.Empty;
        }

        // Gộp lại chuỗi GhiChuDacBiet mà vẫn bảo toàn nguyên vẹn 4 phần đầu KYC|loai|truoc|sau
        private static string GopGhiChuBaoToanKyc(string? ghiChuCu, string? yeuCauMoi)
        {
            string cleanNote = (yeuCauMoi ?? string.Empty).Replace("|", "/").Trim();
            string result;

            if (!string.IsNullOrWhiteSpace(ghiChuCu) && ghiChuCu.StartsWith("KYC|", StringComparison.OrdinalIgnoreCase))
            {
                var parts = ghiChuCu.Split('|');
                string kycPrefix = string.Join("|", parts.Take(4));
                result = string.IsNullOrEmpty(cleanNote) ? kycPrefix : $"{kycPrefix}|NOTE:{cleanNote}";
            }
            else
            {
                result = cleanNote;
            }

            return result.Length > 255 ? result.Substring(0, 255) : result;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var dsKhDb = await _context.KHACH_HANG.AsNoTracking()
                    .OrderByDescending(k => k.DiemThuong)
                    .ThenBy(k => k.HoTen)
                    .ToListAsync();

                var dsDatPhongDb = await _context.DAT_PHONG.AsNoTracking()
                    .OrderByDescending(d => d.NgayDat)
                    .ToListAsync();

                var dsChiTietDP = await _context.CHI_TIET_DAT_PHONG.AsNoTracking().ToListAsync();
                var phongDict = await _context.PHONG.AsNoTracking()
                    .ToDictionaryAsync(p => p.MaPhong, p => p.SoPhong ?? p.MaPhong);

                var dsHoaDonDb = await _context.HOA_DON.AsNoTracking().ToListAsync();
                var dsPhanHoiDb = await _context.DANH_GIA_KHIEU_NAI.AsNoTracking()
                    .OrderByDescending(p => p.ThoiGianTao)
                    .ToListAsync();

                var allViewModels = new List<KhachHangViewModel>();

                foreach (var kh in dsKhDb)
                {
                    int diem = kh.DiemThuong ?? 0;
                    string hang = !string.IsNullOrWhiteSpace(kh.HangThanhVien)
                        ? kh.HangThanhVien.Trim()
                        : HangSoHeThong.XacDinhHangThanhVien(diem);

                    bool laBL = string.Equals(kh.Blacklist?.Trim(), "Có", StringComparison.OrdinalIgnoreCase)
                             || string.Equals(kh.Blacklist?.Trim(), "True", StringComparison.OrdinalIgnoreCase);

                    string yeuCau = TachYeuCauDacBiet(kh.GhiChuDacBiet);

                    var bookings = dsDatPhongDb.Where(d => d.KHACH_HANGMaKH == kh.MaKH).ToList();
                    var hoaDons = dsHoaDonDb.Where(h => h.KHACH_HANGMaKH == kh.MaKH).ToList();
                    decimal tongChiTieu = hoaDons
                        .Where(h => string.Equals(h.TrangThaiThanhToan, "Đã thanh toán", StringComparison.OrdinalIgnoreCase))
                        .Sum(h => (h.TongTienThanhToan ?? 0m) + (h.TienCocDaTru ?? 0m));

                    var bookingDtos = bookings.Take(20).Select(b =>
                    {
                        var cts = dsChiTietDP.Where(c => c.DAT_PHONGMaDatPhong == b.MaDatPhong).ToList();
                        var dsPhongStr = string.Join(", ", cts.Select(c =>
                            !string.IsNullOrEmpty(c.PHONGMaPhong) && phongDict.TryGetValue(c.PHONGMaPhong, out var sp) ? sp : (c.PHONGMaPhong ?? "")));
                        var hd = hoaDons.FirstOrDefault(h => h.DAT_PHONGMaDatPhong == b.MaDatPhong);
                        decimal giaTri = hd != null
                            ? (hd.TongTienThanhToan ?? 0m) + (hd.TienCocDaTru ?? 0m)
                            : cts.Sum(c => (c.DonGia ?? 0m) * Math.Max(1, c.SoNgayO));

                        return new
                        {
                            maDatPhong = b.MaDatPhong,
                            phong = string.IsNullOrEmpty(dsPhongStr) ? "--" : dsPhongStr,
                            ngayNhan = b.NgayNhan?.ToString("dd/MM/yyyy") ?? "--",
                            ngayTra = b.NgayTra?.ToString("dd/MM/yyyy") ?? "--",
                            giaTri,
                            trangThai = b.TrangThaiDatPhong ?? ""
                        };
                    }).ToList();

                    var phanHoiDtos = dsPhanHoiDb
                        .Where(p => p.KHACH_HANGMaKH == kh.MaKH)
                        .Take(10)
                        .Select(p => new
                        {
                            maPhanHoi = p.MaPhanHoi,
                            loai = p.LoaiPhanHoi,
                            soSao = p.SoSao,
                            tieuDe = p.TieuDe,
                            noiDung = p.NoiDung,
                            trangThai = p.TrangThai,
                            thoiGian = p.ThoiGianTao.ToString("dd/MM/yyyy HH:mm")
                        }).ToList();

                    allViewModels.Add(new KhachHangViewModel
                    {
                        MaKH = kh.MaKH,
                        HoTen = kh.HoTen ?? kh.MaKH,
                        SoCCCD = kh.SoCCCD ?? string.Empty,
                        SDT = kh.SDT ?? string.Empty,
                        Email = kh.Email ?? string.Empty,
                        GioiTinh = kh.GioiTinh ?? string.Empty,
                        NgaySinhStr = kh.NgaySinh.HasValue ? kh.NgaySinh.Value.ToString("dd/MM/yyyy") : "--",
                        NgaySinhInput = kh.NgaySinh.HasValue ? kh.NgaySinh.Value.ToString("yyyy-MM-dd") : "",
                        DiemThuong = diem,
                        HangThanhVien = hang,
                        TyLeGiamGia = HangSoHeThong.LayTyLeGiamGiaTheoHang(hang) * 100m,
                        LaBlacklist = laBL,
                        YeuCauDacBiet = yeuCau,
                        SoLanDatPhong = bookings.Count,
                        SoLanDaCheckOut = bookings.Count(b => b.TrangThaiDatPhong == HangSoHeThong.DatPhongDaCheckOut),
                        TongChiTieu = tongChiTieu,
                        LichSuLuuTruJson = Uri.EscapeDataString(JsonSerializer.Serialize(bookingDtos)),
                        LichSuPhanHoiJson = Uri.EscapeDataString(JsonSerializer.Serialize(phanHoiDtos))
                    });
                }

                // Thống kê KPI
                TongSoKhachHang = allViewModels.Count;
                SoKhachVIP = allViewModels.Count(x => x.LaVIP);
                SoKhachBlacklist = allViewModels.Count(x => x.LaBlacklist);
                SoKhachCoYeuCauDacBiet = allViewModels.Count(x => !string.IsNullOrWhiteSpace(x.YeuCauDacBiet));

                // Lọc theo yêu cầu
                var filtered = allViewModels.AsEnumerable();

                if (!string.IsNullOrWhiteSpace(HangLoc) && HangLoc != "Tất cả")
                    filtered = filtered.Where(x => x.HangThanhVien.Equals(HangLoc, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(TrangThaiLoc) && TrangThaiLoc != "Tất cả")
                {
                    if (TrangThaiLoc == "VIP") filtered = filtered.Where(x => x.LaVIP);
                    else if (TrangThaiLoc == "Blacklist") filtered = filtered.Where(x => x.LaBlacklist);
                    else if (TrangThaiLoc == "CoYeuCau") filtered = filtered.Where(x => !string.IsNullOrWhiteSpace(x.YeuCauDacBiet));
                    else if (TrangThaiLoc == "BinhThuong") filtered = filtered.Where(x => !x.LaBlacklist);
                }

                if (!string.IsNullOrWhiteSpace(TuKhoa))
                {
                    string kw = TuKhoa.Trim();
                    filtered = filtered.Where(x =>
                        x.MaKH.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.HoTen.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.SoCCCD.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.SDT.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.Email.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.YeuCauDacBiet.Contains(kw, StringComparison.OrdinalIgnoreCase));
                }

                DanhSachKhachHang = filtered
                    .OrderByDescending(x => x.LaBlacklist)
                    .ThenByDescending(x => x.LaVIP)
                    .ThenByDescending(x => x.DiemThuong)
                    .ToList();

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tải danh sách hồ sơ khách hàng.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi khi tải danh sách hồ sơ khách hàng.";
                return Page();
            }
        }

        // 1. Thêm mới hồ sơ khách hàng tại quầy (Lễ tân / Sales / Quản lý)
        public async Task<IActionResult> OnPostThemKhachHangAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(HoTenInput))
                {
                    TempData["ErrorMessage"] = "Vui lòng nhập họ tên khách hàng!";
                    return RedirectToPage();
                }

                string? cccd = string.IsNullOrWhiteSpace(SoCCCDInput) ? null : SoCCCDInput.Trim();
                if (!string.IsNullOrEmpty(cccd))
                {
                    if (!Regex.IsMatch(cccd, @"^\d{12}$"))
                    {
                        TempData["ErrorMessage"] = "Số CCCD phải gồm đúng 12 chữ số (hoặc để trống nếu chưa cung cấp)!";
                        return RedirectToPage();
                    }

                    bool trungCCCD = await _context.KHACH_HANG.AsNoTracking().AnyAsync(k => k.SoCCCD == cccd);
                    if (trungCCCD)
                    {
                        TempData["ErrorMessage"] = $"Số CCCD '{cccd}' đã tồn tại trong hồ sơ khách hàng!";
                        return RedirectToPage();
                    }
                }

                string? sdt = string.IsNullOrWhiteSpace(SDTInput) ? null : SDTInput.Trim();
                if (!string.IsNullOrEmpty(sdt) && sdt.Length > 10) sdt = sdt.Substring(0, 10);

                int diem = Math.Max(0, DiemThuongInput);
                string hang = !string.IsNullOrWhiteSpace(HangThanhVienInput) && HangThanhVienInput != "AUTO"
                    ? HangThanhVienInput.Trim()
                    : HangSoHeThong.XacDinhHangThanhVien(diem);

                var khMoi = new KHACH_HANG
                {
                    MaKH = BaoMatHelper.SinhMaNgauNhien("KH"),
                    HoTen = HoTenInput.Trim(),
                    SoCCCD = cccd,
                    SDT = sdt,
                    Email = EmailInput?.Trim(),
                    GioiTinh = string.IsNullOrWhiteSpace(GioiTinhInput) ? "Nam" : GioiTinhInput.Trim(),
                    NgaySinh = NgaySinhInput,
                    DiemThuong = diem,
                    HangThanhVien = hang,
                    Blacklist = "Không",
                    GhiChuDacBiet = string.IsNullOrWhiteSpace(YeuCauDacBietInput) ? null : YeuCauDacBietInput.Trim()
                };

                _context.KHACH_HANG.Add(khMoi);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã tạo hồ sơ khách hàng '{khMoi.HoTen}' ({khMoi.MaKH} - Hạng {khMoi.HangThanhVien}) thành công!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi thêm mới hồ sơ khách hàng.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi tạo hồ sơ khách hàng.";
            }

            return RedirectToPage();
        }

        // 2. Cập nhật hồ sơ, Điểm thưởng, Hạng VIP & Cảnh báo yêu cầu đặc biệt (bảo toàn ảnh KYC nếu có)
        public async Task<IActionResult> OnPostCapNhatHoSoAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(MaKHInput) || string.IsNullOrWhiteSpace(HoTenInput))
                {
                    TempData["ErrorMessage"] = "Thiếu mã hoặc họ tên khách hàng cần cập nhật!";
                    return RedirectToPage();
                }

                var kh = await _context.KHACH_HANG.FirstOrDefaultAsync(k => k.MaKH == MaKHInput.Trim());
                if (kh == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy hồ sơ khách hàng!";
                    return RedirectToPage();
                }

                string? cccd = string.IsNullOrWhiteSpace(SoCCCDInput) ? null : SoCCCDInput.Trim();
                if (!string.IsNullOrEmpty(cccd))
                {
                    if (!Regex.IsMatch(cccd, @"^\d{12}$"))
                    {
                        TempData["ErrorMessage"] = "Số CCCD phải gồm đúng 12 chữ số!";
                        return RedirectToPage();
                    }

                    bool trungCCCD = await _context.KHACH_HANG.AsNoTracking()
                        .AnyAsync(k => k.SoCCCD == cccd && k.MaKH != kh.MaKH);
                    if (trungCCCD)
                    {
                        TempData["ErrorMessage"] = $"Số CCCD '{cccd}' đã được gắn cho một khách hàng khác!";
                        return RedirectToPage();
                    }
                }

                string? sdt = string.IsNullOrWhiteSpace(SDTInput) ? null : SDTInput.Trim();
                if (!string.IsNullOrEmpty(sdt) && sdt.Length > 10) sdt = sdt.Substring(0, 10);

                int diemMoi = Math.Max(0, DiemThuongInput);
                string hangMoi = !string.IsNullOrWhiteSpace(HangThanhVienInput) && HangThanhVienInput != "AUTO"
                    ? HangThanhVienInput.Trim()
                    : HangSoHeThong.XacDinhHangThanhVien(diemMoi);

                kh.HoTen = HoTenInput.Trim();
                kh.SoCCCD = cccd;
                kh.SDT = sdt;
                kh.Email = EmailInput?.Trim();
                kh.GioiTinh = string.IsNullOrWhiteSpace(GioiTinhInput) ? kh.GioiTinh : GioiTinhInput.Trim();
                kh.NgaySinh = NgaySinhInput;
                kh.DiemThuong = diemMoi;
                kh.HangThanhVien = hangMoi;
                kh.GhiChuDacBiet = GopGhiChuBaoToanKyc(kh.GhiChuDacBiet, YeuCauDacBietInput);

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Nhân viên",
                    HanhDong = "Cập nhật Hồ sơ Khách hàng",
                    ChiTiet = $"Cập nhật hồ sơ {kh.HoTen} ({kh.MaKH}) - Hạng: {hangMoi}, Điểm: {diemMoi}",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã cập nhật hồ sơ khách hàng '{kh.HoTen}' (Hạng: {hangMoi}, Điểm: {diemMoi})!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi cập nhật hồ sơ khách hàng {MaKH}", MaKHInput);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi cập nhật hồ sơ khách hàng.";
            }

            return RedirectToPage(new { TuKhoa, HangLoc, TrangThaiLoc });
        }

        // 3. Gắn hoặc Gỡ cờ Blacklist cho khách hàng (ghi nhật ký kiểm toán bắt buộc)
        public async Task<IActionResult> OnPostToggleBlacklistAsync()
        {
            try
            {
                var kh = await _context.KHACH_HANG.FirstOrDefaultAsync(k => k.MaKH == MaKHBlacklist);
                if (kh == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy khách hàng cần thay đổi trạng thái Blacklist!";
                    return RedirectToPage();
                }

                bool dangBlacklist = string.Equals(kh.Blacklist?.Trim(), "Có", StringComparison.OrdinalIgnoreCase)
                                  || string.Equals(kh.Blacklist?.Trim(), "True", StringComparison.OrdinalIgnoreCase);

                if (!dangBlacklist && string.IsNullOrWhiteSpace(LyDoBlacklist))
                {
                    TempData["ErrorMessage"] = "Vui lòng nhập lý do trước khi đưa khách hàng vào danh sách Blacklist!";
                    return RedirectToPage(new { TuKhoa, HangLoc, TrangThaiLoc });
                }

                kh.Blacklist = dangBlacklist ? "Không" : "Có";

                string hanhDong = dangBlacklist ? "Gỡ Blacklist Khách hàng" : "Đưa Khách hàng vào Blacklist";
                string chiTiet = $"{hanhDong}: {kh.HoTen} ({kh.MaKH}) - Lý do: {(string.IsNullOrWhiteSpace(LyDoBlacklist) ? "Đã xác minh gỡ hạn chế" : LyDoBlacklist.Trim())}";

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Quản lý",
                    HanhDong = hanhDong,
                    ChiTiet = chiTiet.Length > 255 ? chiTiet.Substring(0, 255) : chiTiet,
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = dangBlacklist
                    ? $"Đã gỡ khách hàng '{kh.HoTen}' khỏi danh sách Blacklist!"
                    : $"Đã đưa khách hàng '{kh.HoTen}' vào danh sách hạn chế (Blacklist)! Hệ thống sẽ tự động cảnh báo khi đặt phòng.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi thay đổi Blacklist khách hàng {MaKH}", MaKHBlacklist);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi cập nhật trạng thái Blacklist.";
            }

            return RedirectToPage(new { TuKhoa, HangLoc, TrangThaiLoc });
        }
    }
}
