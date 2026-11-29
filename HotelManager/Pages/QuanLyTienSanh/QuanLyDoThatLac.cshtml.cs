using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace HotelManager.Pages.QuanLyTienSanh
{
    /// <summary>
    /// Trang Quản lý & Tra cứu Đồ thất lạc (Lost & Found) dành cho bộ phận Lễ tân, Quản lý và Giám đốc.
    /// Nhận trực tiếp báo cáo từ Buồng phòng (kèm hình ảnh), hỗ trợ tra cứu nhanh khi khách tới hỏi và bàn giao trả khách.
    /// </summary>
    [Authorize(Policy = HangSoHeThong.PolicyTienSanh)]
    public class QuanLyDoThatLacModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<QuanLyDoThatLacModel> _logger;

        public QuanLyDoThatLacModel(
            ApplicationDbContext context,
            IWebHostEnvironment env,
            ILogger<QuanLyDoThatLacModel> logger)
        {
            _context = context;
            _env = env;
            _logger = logger;
        }

        // === BỘ LỌC & TRA CỨU (GET) ===
        [BindProperty(SupportsGet = true)]
        public string? TuKhoa { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? LoaiDoVatLoc { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? TrangThaiLoc { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? TuNgay { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? DenNgay { get; set; }

        // === THUỘC TÍNH BINDING FORM TIẾP NHẬN / CẬP NHẬT LƯU KHO ===
        [BindProperty]
        public string MaDoThatLacThaoTac { get; set; } = string.Empty;

        [BindProperty]
        public string? ViTriLuuGiuInput { get; set; }

        // === THUỘC TÍNH BINDING FORM BÀN GIAO TRẢ KHÁCH ===
        [BindProperty]
        public string? NguoiNhanLaiTenInput { get; set; }

        [BindProperty]
        public string? NguoiNhanLaiCCCDInput { get; set; }

        [BindProperty]
        public string? GhiChuBanGiaoInput { get; set; }

        // === THUỘC TÍNH BINDING FORM LỄ TÂN TỰ GHI NHẬN ĐỒ THẤT LẠC MỚI ===
        [BindProperty]
        public string? MaPhongMoi { get; set; }

        [BindProperty]
        public string TenDoVatMoi { get; set; } = string.Empty;

        [BindProperty]
        public string LoaiDoVatMoi { get; set; } = "Khác";

        [BindProperty]
        public string? ViTriTimThayMoi { get; set; }

        [BindProperty]
        public string MoTaChiTietMoi { get; set; } = string.Empty;

        [BindProperty]
        public string? ViTriLuuGiuMoi { get; set; }

        [BindProperty]
        public string? TenKhachLienQuanMoi { get; set; }

        [BindProperty]
        public string? SDTKhachLienQuanMoi { get; set; }

        [BindProperty]
        public IFormFile? AnhDoVatMoi { get; set; }

        // === DỮ LIỆU ĐẨY RA VIEW ===
        public List<DO_THAT_LAC> DanhSachDoThatLac { get; set; } = new List<DO_THAT_LAC>();
        public List<PHONG> DanhSachPhong { get; set; } = new List<PHONG>();

        // Thống kê KPI
        public int TongSoMon { get; set; }
        public int SoChoTiepNhan { get; set; }
        public int SoDangLuuKho { get; set; }
        public int SoDaTraKhach { get; set; }

        private async Task<string> LayHoTenNguoiDungHienTaiAsync()
        {
            string username = User.Identity?.Name ?? "Lễ tân";
            var tk = await _context.TAI_KHOAN.AsNoTracking()
                .FirstOrDefaultAsync(t => t.TenDangNhap == username);

            if (tk != null && !string.IsNullOrWhiteSpace(tk.NHAN_VIENMaNV))
            {
                var nv = await _context.NHAN_VIEN.AsNoTracking()
                    .FirstOrDefaultAsync(n => n.MaNV == tk.NHAN_VIENMaNV);
                if (nv != null && !string.IsNullOrWhiteSpace(nv.HoTen))
                    return nv.HoTen;
            }
            return username;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                DanhSachPhong = await _context.PHONG.AsNoTracking()
                    .OrderBy(p => p.SoPhong)
                    .ToListAsync();

                var allItems = await _context.DO_THAT_LAC.AsNoTracking()
                    .OrderByDescending(d => d.ThoiGianPhatHien)
                    .ToListAsync();

                // Tính các chỉ số KPI tổng quan bằng LINQ
                TongSoMon = allItems.Count;
                SoChoTiepNhan = allItems.Count(d => d.TrangThai == "Chờ Lễ tân tiếp nhận");
                SoDangLuuKho = allItems.Count(d => d.TrangThai == "Đang lưu kho Lễ tân");
                SoDaTraKhach = allItems.Count(d => d.TrangThai == "Đã trả khách");

                // Lọc theo các tiêu chí tra cứu của Lễ tân khi khách tới hỏi
                var filtered = allItems.AsEnumerable();

                if (!string.IsNullOrWhiteSpace(TuKhoa))
                {
                    string kw = TuKhoa.Trim();
                    filtered = filtered.Where(d =>
                        (d.MaDoThatLac != null && d.MaDoThatLac.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                        (d.TenDoVat != null && d.TenDoVat.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                        (d.MoTaChiTiet != null && d.MoTaChiTiet.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                        (d.SoPhong != null && d.SoPhong.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                        (d.ViTriTimThay != null && d.ViTriTimThay.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                        (d.ViTriLuuGiu != null && d.ViTriLuuGiu.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                        (d.TenKhachLienQuan != null && d.TenKhachLienQuan.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                        (d.SDTKhachLienQuan != null && d.SDTKhachLienQuan.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                        (d.NguoiNhanLaiTen != null && d.NguoiNhanLaiTen.Contains(kw, StringComparison.OrdinalIgnoreCase)));
                }

                if (!string.IsNullOrWhiteSpace(LoaiDoVatLoc) && LoaiDoVatLoc != "Tất cả")
                {
                    filtered = filtered.Where(d => d.LoaiDoVat == LoaiDoVatLoc);
                }

                if (!string.IsNullOrWhiteSpace(TrangThaiLoc) && TrangThaiLoc != "Tất cả")
                {
                    filtered = filtered.Where(d => d.TrangThai == TrangThaiLoc);
                }

                if (TuNgay.HasValue)
                {
                    DateTime from = TuNgay.Value.Date;
                    filtered = filtered.Where(d => d.ThoiGianPhatHien.Date >= from);
                }

                if (DenNgay.HasValue)
                {
                    DateTime to = DenNgay.Value.Date;
                    filtered = filtered.Where(d => d.ThoiGianPhatHien.Date <= to);
                }

                // Ưu tiên hiển thị đồ Chờ tiếp nhận -> Đang lưu kho -> Đã trả khách -> Đã thanh lý
                DanhSachDoThatLac = filtered
                    .OrderBy(d => d.TrangThai == "Chờ Lễ tân tiếp nhận" ? 0
                                : d.TrangThai == "Đang lưu kho Lễ tân" ? 1
                                : d.TrangThai == "Đã trả khách" ? 2 : 3)
                    .ThenByDescending(d => d.ThoiGianPhatHien)
                    .ToList();

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tải danh sách đồ thất lạc.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi khi tải danh sách đồ thất lạc.";
                return Page();
            }
        }

        // 1. Lễ tân xác nhận tiếp nhận đồ từ Buồng phòng vào tủ lưu giữ tại Quầy Lễ tân
        public async Task<IActionResult> OnPostTiepNhanAsync()
        {
            try
            {
                var item = await _context.DO_THAT_LAC.FirstOrDefaultAsync(d => d.MaDoThatLac == MaDoThatLacThaoTac);
                if (item == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy phiếu đồ thất lạc cần tiếp nhận!";
                    return RedirectToPage();
                }

                string viTriLuu = string.IsNullOrWhiteSpace(ViTriLuuGiuInput)
                    ? "Tủ lưu giữ Quầy Lễ tân"
                    : ViTriLuuGiuInput.Trim();

                item.TrangThai = "Đang lưu kho Lễ tân";
                item.ViTriLuuGiu = viTriLuu;
                _context.DO_THAT_LAC.Update(item);

                string tenNV = await LayHoTenNguoiDungHienTaiAsync();
                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Lễ tân",
                    HanhDong = "Tiếp nhận Đồ thất lạc",
                    ChiTiet = $"Lễ tân {tenNV} đã tiếp nhận '{item.TenDoVat}' ({item.MaDoThatLac}) vào vị trí: {viTriLuu}",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã tiếp nhận đồ thất lạc '{item.TenDoVat}' ({item.MaDoThatLac}) vào kho Lễ tân ({viTriLuu})!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tiếp nhận đồ thất lạc {Ma}", MaDoThatLacThaoTac);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi tiếp nhận đồ thất lạc.";
            }

            return RedirectToPage(new { TuKhoa, LoaiDoVatLoc, TrangThaiLoc, TuNgay, DenNgay });
        }

        // 2. Bàn giao trả lại đồ cho khách hàng (ghi nhận họ tên + CCCD đối chiếu + người bàn giao)
        public async Task<IActionResult> OnPostTraKhachAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(NguoiNhanLaiTenInput))
                {
                    TempData["ErrorMessage"] = "Vui lòng nhập họ tên khách hàng nhận lại đồ!";
                    return RedirectToPage();
                }

                var item = await _context.DO_THAT_LAC.FirstOrDefaultAsync(d => d.MaDoThatLac == MaDoThatLacThaoTac);
                if (item == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy phiếu đồ thất lạc!";
                    return RedirectToPage();
                }

                if (item.TrangThai == "Đã trả khách")
                {
                    TempData["ErrorMessage"] = $"Đồ thất lạc '{item.TenDoVat}' ({item.MaDoThatLac}) đã được bàn giao trả khách trước đó!";
                    return RedirectToPage();
                }

                string tenLeTan = await LayHoTenNguoiDungHienTaiAsync();
                DateTime now = DateTime.Now;

                item.TrangThai = "Đã trả khách";
                item.ThoiGianTraKhach = now;
                item.NguoiNhanLaiTen = NguoiNhanLaiTenInput.Trim();
                item.NguoiNhanLaiCCCD = NguoiNhanLaiCCCDInput?.Trim();
                item.NguoiBanGiaoTen = tenLeTan;
                item.GhiChuBanGiao = GhiChuBanGiaoInput?.Trim();
                _context.DO_THAT_LAC.Update(item);

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Lễ tân",
                    HanhDong = "Bàn giao Đồ thất lạc",
                    ChiTiet = $"Đã bàn giao '{item.TenDoVat}' ({item.MaDoThatLac}) cho khách {item.NguoiNhanLaiTen} (CCCD: {item.NguoiNhanLaiCCCD ?? "N/A"})",
                    ThoiGian = now
                });

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã hoàn tất bàn giao '{item.TenDoVat}' ({item.MaDoThatLac}) cho khách {item.NguoiNhanLaiTen}!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi bàn giao đồ thất lạc {Ma}", MaDoThatLacThaoTac);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi xác nhận bàn giao trả khách.";
            }

            return RedirectToPage(new { TuKhoa, LoaiDoVatLoc, TrangThaiLoc, TuNgay, DenNgay });
        }

        // 3. Lễ tân tự ghi nhận đồ thất lạc mới (nhặt được tại sảnh, hành lang, nhà hàng hoặc phòng)
        public async Task<IActionResult> OnPostThemMoiAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(TenDoVatMoi) || string.IsNullOrWhiteSpace(MoTaChiTietMoi))
                {
                    TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ Tên đồ vật và Mô tả chi tiết!";
                    return RedirectToPage();
                }

                string? soPhongText = null;
                if (!string.IsNullOrWhiteSpace(MaPhongMoi))
                {
                    var p = await _context.PHONG.AsNoTracking().FirstOrDefaultAsync(x => x.MaPhong == MaPhongMoi);
                    soPhongText = p?.SoPhong ?? MaPhongMoi;
                }

                string hinhAnhUrl = string.Empty;
                if (AnhDoVatMoi != null && AnhDoVatMoi.Length > 0)
                {
                    string uploadFolder = Path.Combine(_env.WebRootPath, "uploads", "thatlac");
                    var (ok, ketQua) = await BaoMatHelper.LuuAnhAnToanAsync(AnhDoVatMoi, uploadFolder, "TL_LT");
                    if (!ok)
                    {
                        TempData["ErrorMessage"] = ketQua;
                        return RedirectToPage();
                    }
                    hinhAnhUrl = $"/uploads/thatlac/{ketQua}";
                }

                string tenLeTan = await LayHoTenNguoiDungHienTaiAsync();
                DateTime now = DateTime.Now;

                var itemMoi = new DO_THAT_LAC
                {
                    MaDoThatLac = BaoMatHelper.SinhMaNgauNhien("TL"),
                    PHONGMaPhong = string.IsNullOrWhiteSpace(MaPhongMoi) ? null : MaPhongMoi,
                    SoPhong = soPhongText,
                    TenDoVat = TenDoVatMoi.Trim(),
                    LoaiDoVat = string.IsNullOrWhiteSpace(LoaiDoVatMoi) ? "Khác" : LoaiDoVatMoi.Trim(),
                    MoTaChiTiet = MoTaChiTietMoi.Trim(),
                    ViTriTimThay = string.IsNullOrWhiteSpace(ViTriTimThayMoi)
                        ? (string.IsNullOrEmpty(soPhongText) ? "Khu vực Sảnh / Chung" : $"Phòng {soPhongText}")
                        : ViTriTimThayMoi.Trim(),
                    HinhAnh = hinhAnhUrl,
                    NHAN_VIENMaNV = User.FindFirst("MaNV")?.Value,
                    NguoiBaoCaoTen = tenLeTan,
                    ThoiGianPhatHien = now,
                    TrangThai = "Đang lưu kho Lễ tân",
                    ViTriLuuGiu = string.IsNullOrWhiteSpace(ViTriLuuGiuMoi) ? "Tủ lưu giữ Quầy Lễ tân" : ViTriLuuGiuMoi.Trim(),
                    TenKhachLienQuan = TenKhachLienQuanMoi?.Trim(),
                    SDTKhachLienQuan = SDTKhachLienQuanMoi?.Trim()
                };

                _context.DO_THAT_LAC.Add(itemMoi);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã ghi nhận đồ thất lạc '{itemMoi.TenDoVat}' ({itemMoi.MaDoThatLac}) vào kho lưu giữ Lễ tân!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi thêm phiếu đồ thất lạc tại Quầy Lễ tân.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi thêm đồ thất lạc.";
            }

            return RedirectToPage();
        }

        // 4. Đánh dấu thanh lý đối với đồ thất lạc quá hạn lưu giữ không có người nhận
        public async Task<IActionResult> OnPostThanhLyAsync(string maDoThatLac)
        {
            try
            {
                var item = await _context.DO_THAT_LAC.FirstOrDefaultAsync(d => d.MaDoThatLac == maDoThatLac);
                if (item != null && item.TrangThai != "Đã trả khách")
                {
                    item.TrangThai = "Đã thanh lý";
                    _context.DO_THAT_LAC.Update(item);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Đã chuyển đồ thất lạc '{item.TenDoVat}' ({item.MaDoThatLac}) sang trạng thái 'Đã thanh lý'.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi thanh lý đồ thất lạc {Ma}", maDoThatLac);
                TempData["ErrorMessage"] = "Lỗi khi cập nhật trạng thái thanh lý.";
            }

            return RedirectToPage(new { TuKhoa, LoaiDoVatLoc, TrangThaiLoc, TuNgay, DenNgay });
        }
    }
}
