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

namespace HotelManager.Pages.QuanLyHoSo
{
    /// <summary>
    /// Trang dành cho Khách hàng gửi Đánh giá (1-5 sao theo đơn lưu trú) hoặc Khiếu nại (kèm ảnh minh chứng)
    /// và theo dõi tiến độ xử lý, phản hồi chính thức từ khách sạn (UC_05).
    /// </summary>
    [Authorize(Policy = HangSoHeThong.PolicyKhachHang)]
    public class DanhGiaKhieuNaiModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<DanhGiaKhieuNaiModel> _logger;

        public DanhGiaKhieuNaiModel(
            ApplicationDbContext context,
            IWebHostEnvironment env,
            ILogger<DanhGiaKhieuNaiModel> logger)
        {
            _context = context;
            _env = env;
            _logger = logger;
        }

        public class DonLuuTruOptionDto
        {
            public string MaDatPhong { get; set; } = string.Empty;
            public string SoPhong { get; set; } = string.Empty;
            public string HienThi { get; set; } = string.Empty;
        }

        // === THUỘC TÍNH BINDING FORM GỬI ĐÁNH GIÁ ===
        [BindProperty]
        public string? MaDatPhongDanhGia { get; set; }

        [BindProperty]
        public int SoSaoDanhGia { get; set; } = 5;

        [BindProperty]
        public string TieuDeDanhGia { get; set; } = string.Empty;

        [BindProperty]
        public string NoiDungDanhGia { get; set; } = string.Empty;

        // === THUỘC TÍNH BINDING FORM GỬI KHIẾU NẠI ===
        [BindProperty]
        public string? MaDatPhongKhieuNai { get; set; }

        [BindProperty]
        public string MucDoNghiemTrongKN { get; set; } = "Trung bình";

        [BindProperty]
        public string TieuDeKhieuNai { get; set; } = string.Empty;

        [BindProperty]
        public string NoiDungKhieuNai { get; set; } = string.Empty;

        [BindProperty]
        public IFormFile? AnhMinhChungKN { get; set; }

        // === DỮ LIỆU ĐẨY RA VIEW ===
        public List<DonLuuTruOptionDto> DanhSachDonCuaToi { get; set; } = new List<DonLuuTruOptionDto>();
        public List<DANH_GIA_KHIEU_NAI> LichSuPhanHoiCuaToi { get; set; } = new List<DANH_GIA_KHIEU_NAI>();
        public string TenKhachHangHienTai { get; set; } = string.Empty;

        private async Task<KHACH_HANG?> LayKhachHangDangNhapAsync()
        {
            string? maKH = User.FindFirst("MaKH")?.Value;
            if (string.IsNullOrWhiteSpace(maKH))
            {
                string? username = User.Identity?.Name;
                if (!string.IsNullOrWhiteSpace(username))
                {
                    var tk = await _context.TAI_KHOAN.AsNoTracking()
                        .FirstOrDefaultAsync(t => t.TenDangNhap == username);
                    maKH = tk?.KHACH_HANGMaKH;
                }
            }

            if (string.IsNullOrWhiteSpace(maKH)) return null;

            return await _context.KHACH_HANG.AsNoTracking()
                .FirstOrDefaultAsync(k => k.MaKH == maKH);
        }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var kh = await LayKhachHangDangNhapAsync();
                if (kh == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy hồ sơ khách hàng gắn với tài khoản hiện tại.";
                    return Page();
                }

                TenKhachHangHienTai = kh.HoTen ?? User.Identity?.Name ?? "Quý khách";

                // 1. Lấy các đơn đặt phòng / lưu trú của chính khách hàng bằng LINQ
                var donDb = await (from dp in _context.DAT_PHONG.AsNoTracking()
                                   join ct in _context.CHI_TIET_DAT_PHONG.AsNoTracking() on dp.MaDatPhong equals ct.DAT_PHONGMaDatPhong into ctGroup
                                   from ct in ctGroup.DefaultIfEmpty()
                                   join p in _context.PHONG.AsNoTracking() on (ct != null ? ct.PHONGMaPhong : null) equals p.MaPhong into pGroup
                                   from p in pGroup.DefaultIfEmpty()
                                   where dp.KHACH_HANGMaKH == kh.MaKH
                                   orderby dp.NgayDat descending
                                   select new
                                   {
                                       dp.MaDatPhong,
                                       SoPhong = p != null ? (p.SoPhong ?? p.MaPhong) : "",
                                       dp.NgayNhan,
                                       dp.NgayTra,
                                       dp.TrangThaiDatPhong
                                   }).ToListAsync();

                DanhSachDonCuaToi = donDb
                    .GroupBy(x => x.MaDatPhong)
                    .Select(g =>
                    {
                        var first = g.First();
                        string phongText = string.IsNullOrEmpty(first.SoPhong) ? "" : $" - Phòng {first.SoPhong}";
                        string ngayText = first.NgayNhan.HasValue ? $" ({first.NgayNhan.Value:dd/MM/yyyy})" : "";
                        return new DonLuuTruOptionDto
                        {
                            MaDatPhong = first.MaDatPhong,
                            SoPhong = first.SoPhong,
                            HienThi = $"{first.MaDatPhong}{phongText}{ngayText} [{first.TrangThaiDatPhong}]"
                        };
                    }).ToList();

                // 2. Lấy lịch sử đánh giá & khiếu nại do chính khách hàng đã gửi
                LichSuPhanHoiCuaToi = await _context.DANH_GIA_KHIEU_NAI.AsNoTracking()
                    .Where(x => x.KHACH_HANGMaKH == kh.MaKH)
                    .OrderByDescending(x => x.ThoiGianTao)
                    .ToListAsync();

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tải trang Đánh giá & Khiếu nại của khách hàng.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi khi tải dữ liệu đánh giá và khiếu nại.";
                return Page();
            }
        }

        // Gửi Đánh giá dịch vụ (1-5 sao)
        public async Task<IActionResult> OnPostGuiDanhGiaAsync()
        {
            try
            {
                var kh = await LayKhachHangDangNhapAsync();
                if (kh == null) return RedirectToPage();

                if (string.IsNullOrWhiteSpace(TieuDeDanhGia) || string.IsNullOrWhiteSpace(NoiDungDanhGia))
                {
                    TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ Tiêu đề và Nội dung đánh giá!";
                    return RedirectToPage();
                }

                int soSao = Math.Clamp(SoSaoDanhGia, 1, 5);
                string? soPhong = await LaySoPhongTheoDonAsync(MaDatPhongDanhGia, kh.MaKH);

                var dg = new DANH_GIA_KHIEU_NAI
                {
                    MaPhanHoi = BaoMatHelper.SinhMaNgauNhien("DG"),
                    LoaiPhanHoi = "Đánh giá",
                    KHACH_HANGMaKH = kh.MaKH,
                    TenKhachHang = kh.HoTen ?? User.Identity?.Name ?? "Khách hàng",
                    SDTKhachHang = kh.SDT,
                    DAT_PHONGMaDatPhong = string.IsNullOrWhiteSpace(MaDatPhongDanhGia) ? null : MaDatPhongDanhGia.Trim(),
                    SoPhong = soPhong,
                    SoSao = soSao,
                    TieuDe = TieuDeDanhGia.Trim(),
                    NoiDung = NoiDungDanhGia.Trim(),
                    TrangThai = "Chờ xử lý",
                    ThoiGianTao = DateTime.Now,
                    HienThiCongKhai = true
                };

                _context.DANH_GIA_KHIEU_NAI.Add(dg);

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Khách hàng",
                    HanhDong = "Khách hàng gửi Đánh giá",
                    ChiTiet = $"[Quản lý/Lễ tân] Khách {dg.TenKhachHang} gửi đánh giá {soSao} sao ({dg.MaPhanHoi}): {dg.TieuDe}",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Cảm ơn quý khách đã gửi đánh giá {soSao} sao ({dg.MaPhanHoi})! Khách sạn sẽ ghi nhận và phản hồi sớm nhất.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi gửi đánh giá của khách hàng.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi gửi đánh giá.";
            }

            return RedirectToPage();
        }

        // Gửi Khiếu nại (kèm ảnh minh chứng)
        public async Task<IActionResult> OnPostGuiKhieuNaiAsync()
        {
            try
            {
                var kh = await LayKhachHangDangNhapAsync();
                if (kh == null) return RedirectToPage();

                if (string.IsNullOrWhiteSpace(TieuDeKhieuNai) || string.IsNullOrWhiteSpace(NoiDungKhieuNai))
                {
                    TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ Tiêu đề và Nội dung khiếu nại!";
                    return RedirectToPage();
                }

                string? anhUrl = null;
                if (AnhMinhChungKN != null && AnhMinhChungKN.Length > 0)
                {
                    string folder = Path.Combine(_env.WebRootPath, "uploads", "khieunai");
                    var (ok, ketQua) = await BaoMatHelper.LuuAnhAnToanAsync(AnhMinhChungKN, folder, "KN");
                    if (!ok)
                    {
                        TempData["ErrorMessage"] = ketQua;
                        return RedirectToPage();
                    }
                    anhUrl = $"/uploads/khieunai/{ketQua}";
                }

                string? soPhong = await LaySoPhongTheoDonAsync(MaDatPhongKhieuNai, kh.MaKH);
                string mucDo = string.IsNullOrWhiteSpace(MucDoNghiemTrongKN) ? "Trung bình" : MucDoNghiemTrongKN.Trim();

                var kn = new DANH_GIA_KHIEU_NAI
                {
                    MaPhanHoi = BaoMatHelper.SinhMaNgauNhien("KN"),
                    LoaiPhanHoi = "Khiếu nại",
                    KHACH_HANGMaKH = kh.MaKH,
                    TenKhachHang = kh.HoTen ?? User.Identity?.Name ?? "Khách hàng",
                    SDTKhachHang = kh.SDT,
                    DAT_PHONGMaDatPhong = string.IsNullOrWhiteSpace(MaDatPhongKhieuNai) ? null : MaDatPhongKhieuNai.Trim(),
                    SoPhong = soPhong,
                    MucDoNghiemTrong = mucDo,
                    TieuDe = TieuDeKhieuNai.Trim(),
                    NoiDung = NoiDungKhieuNai.Trim(),
                    HinhAnhMinhChung = anhUrl,
                    TrangThai = "Chờ xử lý",
                    ThoiGianTao = DateTime.Now,
                    HienThiCongKhai = false
                };

                _context.DANH_GIA_KHIEU_NAI.Add(kn);

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Khách hàng",
                    HanhDong = "Khách hàng gửi Khiếu nại",
                    ChiTiet = $"[Lễ tân/Quản lý] KHIẾU NẠI ({mucDo}) mã {kn.MaPhanHoi} từ {kn.TenKhachHang}: {kn.TieuDe}",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã tiếp nhận phiếu khiếu nại {kn.MaPhanHoi}. Bộ phận Lễ tân & Quản lý sẽ khẩn trương xử lý và phản hồi quý khách!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi gửi khiếu nại của khách hàng.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi gửi khiếu nại.";
            }

            return RedirectToPage();
        }

        private async Task<string?> LaySoPhongTheoDonAsync(string? maDatPhong, string maKH)
        {
            if (string.IsNullOrWhiteSpace(maDatPhong)) return null;

            return await (from dp in _context.DAT_PHONG.AsNoTracking()
                          join ct in _context.CHI_TIET_DAT_PHONG.AsNoTracking() on dp.MaDatPhong equals ct.DAT_PHONGMaDatPhong
                          join p in _context.PHONG.AsNoTracking() on ct.PHONGMaPhong equals p.MaPhong
                          where dp.MaDatPhong == maDatPhong.Trim() && dp.KHACH_HANGMaKH == maKH
                          select p.SoPhong ?? p.MaPhong).FirstOrDefaultAsync();
        }
    }
}
