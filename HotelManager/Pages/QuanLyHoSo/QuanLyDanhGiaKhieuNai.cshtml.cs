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
using System.Threading.Tasks;

namespace HotelManager.Pages.QuanLyHoSo
{
    /// <summary>
    /// Trang Quản lý Đánh giá & Khiếu nại dành cho Lễ tân, Sales, Quản lý và Giám đốc (UC_05).
    /// Cho phép tiếp nhận, phân loại, xử lý khiếu nại kèm ảnh minh chứng và gửi phản hồi cho khách hàng.
    /// </summary>
    [Authorize(Policy = HangSoHeThong.PolicyHoSoNoiBo)]
    public class QuanLyDanhGiaKhieuNaiModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<QuanLyDanhGiaKhieuNaiModel> _logger;

        public QuanLyDanhGiaKhieuNaiModel(ApplicationDbContext context, ILogger<QuanLyDanhGiaKhieuNaiModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        // === BỘ LỌC TÌM KIẾM ===
        [BindProperty(SupportsGet = true)]
        public string? TuKhoa { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? LoaiLoc { get; set; } = "Tất cả";

        [BindProperty(SupportsGet = true)]
        public string? TrangThaiLoc { get; set; } = "Tất cả";

        [BindProperty(SupportsGet = true)]
        public int? SoSaoLoc { get; set; }

        // === BINDING FORM PHẢN HỒI ===
        [BindProperty]
        public string MaPhanHoiXuLy { get; set; } = string.Empty;

        [BindProperty]
        public string TrangThaiMoi { get; set; } = "Đã giải quyết";

        [BindProperty]
        public string NoiDungPhanHoiMoi { get; set; } = string.Empty;

        // === DỮ LIỆU VIEW & KPI ===
        public List<DANH_GIA_KHIEU_NAI> DanhSachPhanHoi { get; set; } = new List<DANH_GIA_KHIEU_NAI>();
        public int TongSoPhanHoi { get; set; }
        public int SoKhieuNaiChoXuLy { get; set; }
        public int SoDaGiaiQuyet { get; set; }
        public double DiemTrungBinh { get; set; }

        private async Task<string> LayTenNhanVienHienTaiAsync()
        {
            string username = User.Identity?.Name ?? "Quản lý";
            var tk = await _context.TAI_KHOAN.AsNoTracking().FirstOrDefaultAsync(t => t.TenDangNhap == username);
            if (tk != null && !string.IsNullOrWhiteSpace(tk.NHAN_VIENMaNV))
            {
                var nv = await _context.NHAN_VIEN.AsNoTracking().FirstOrDefaultAsync(n => n.MaNV == tk.NHAN_VIENMaNV);
                if (nv != null && !string.IsNullOrWhiteSpace(nv.HoTen)) return nv.HoTen;
            }
            return username;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var all = await _context.DANH_GIA_KHIEU_NAI.AsNoTracking()
                    .OrderByDescending(x => x.ThoiGianTao)
                    .ToListAsync();

                TongSoPhanHoi = all.Count;
                SoKhieuNaiChoXuLy = all.Count(x => x.LoaiPhanHoi == "Khiếu nại" && (x.TrangThai == "Chờ xử lý" || x.TrangThai == "Đang xử lý"));
                SoDaGiaiQuyet = all.Count(x => x.TrangThai == "Đã giải quyết" || x.TrangThai == "Đã phản hồi");

                var dsDanhGiaCoSao = all.Where(x => x.LoaiPhanHoi == "Đánh giá" && x.SoSao.HasValue).ToList();
                DiemTrungBinh = dsDanhGiaCoSao.Any() ? Math.Round(dsDanhGiaCoSao.Average(x => x.SoSao!.Value), 1) : 0.0;

                var query = all.AsEnumerable();

                if (!string.IsNullOrWhiteSpace(LoaiLoc) && LoaiLoc != "Tất cả")
                    query = query.Where(x => x.LoaiPhanHoi == LoaiLoc);

                if (!string.IsNullOrWhiteSpace(TrangThaiLoc) && TrangThaiLoc != "Tất cả")
                    query = query.Where(x => x.TrangThai == TrangThaiLoc);

                if (SoSaoLoc.HasValue && SoSaoLoc.Value >= 1 && SoSaoLoc.Value <= 5)
                    query = query.Where(x => x.SoSao == SoSaoLoc.Value);

                if (!string.IsNullOrWhiteSpace(TuKhoa))
                {
                    string kw = TuKhoa.Trim();
                    query = query.Where(x =>
                        x.MaPhanHoi.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.TenKhachHang.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        (x.SDTKhachHang != null && x.SDTKhachHang.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                        (x.SoPhong != null && x.SoPhong.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                        x.TieuDe.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.NoiDung.Contains(kw, StringComparison.OrdinalIgnoreCase));
                }

                // Ưu tiên Khiếu nại chưa giải quyết lên đầu để Lễ tân/Quản lý xử lý ngay
                DanhSachPhanHoi = query
                    .OrderBy(x => x.LoaiPhanHoi == "Khiếu nại" && x.TrangThai == "Chờ xử lý" ? 0
                                : x.TrangThai == "Đang xử lý" ? 1
                                : x.TrangThai == "Chờ xử lý" ? 2 : 3)
                    .ThenByDescending(x => x.ThoiGianTao)
                    .ToList();

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tải danh sách Đánh giá & Khiếu nại.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi khi tải danh sách đánh giá và khiếu nại.";
                return Page();
            }
        }

        // Tiếp nhận xử lý (Chờ xử lý -> Đang xử lý)
        public async Task<IActionResult> OnPostTiepNhanAsync(string maPhanHoi)
        {
            try
            {
                var item = await _context.DANH_GIA_KHIEU_NAI.FirstOrDefaultAsync(x => x.MaPhanHoi == maPhanHoi);
                if (item != null && item.TrangThai == "Chờ xử lý")
                {
                    item.TrangThai = "Đang xử lý";
                    item.NguoiXuLyTen = await LayTenNhanVienHienTaiAsync();
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Đã tiếp nhận xử lý phiếu {item.MaPhanHoi} ({item.TenKhachHang}).";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tiếp nhận phiếu {Ma}", maPhanHoi);
                TempData["ErrorMessage"] = "Lỗi hệ thống khi tiếp nhận xử lý.";
            }

            return RedirectToPage(new { TuKhoa, LoaiLoc, TrangThaiLoc, SoSaoLoc });
        }

        // Gửi phản hồi chính thức & cập nhật trạng thái (Đang xử lý / Đã giải quyết / Đã phản hồi)
        public async Task<IActionResult> OnPostPhanHoiAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(NoiDungPhanHoiMoi))
                {
                    TempData["ErrorMessage"] = "Vui lòng nhập nội dung phản hồi gửi lại cho khách hàng!";
                    return RedirectToPage(new { TuKhoa, LoaiLoc, TrangThaiLoc, SoSaoLoc });
                }

                var item = await _context.DANH_GIA_KHIEU_NAI.FirstOrDefaultAsync(x => x.MaPhanHoi == MaPhanHoiXuLy);
                if (item == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy phiếu đánh giá/khiếu nại cần phản hồi!";
                    return RedirectToPage();
                }

                string tenNV = await LayTenNhanVienHienTaiAsync();
                item.NoiDungPhanHoi = NoiDungPhanHoiMoi.Trim();
                item.NguoiXuLyTen = tenNV;
                item.ThoiGianPhanHoi = DateTime.Now;
                item.TrangThai = string.IsNullOrWhiteSpace(TrangThaiMoi)
                    ? (item.LoaiPhanHoi == "Khiếu nại" ? "Đã giải quyết" : "Đã phản hồi")
                    : TrangThaiMoi.Trim();

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Nhân viên",
                    HanhDong = "Phản hồi Đánh giá/Khiếu nại",
                    ChiTiet = $"{tenNV} đã cập nhật {item.MaPhanHoi} -> '{item.TrangThai}'",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã gửi phản hồi và cập nhật phiếu {item.MaPhanHoi} thành '{item.TrangThai}'!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi phản hồi phiếu {Ma}", MaPhanHoiXuLy);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi lưu phản hồi.";
            }

            return RedirectToPage(new { TuKhoa, LoaiLoc, TrangThaiLoc, SoSaoLoc });
        }

        // Bật/tắt hiển thị công khai đối với Đánh giá
        public async Task<IActionResult> OnPostToggleCongKhaiAsync(string maPhanHoi)
        {
            try
            {
                var item = await _context.DANH_GIA_KHIEU_NAI.FirstOrDefaultAsync(x => x.MaPhanHoi == maPhanHoi);
                if (item != null)
                {
                    item.HienThiCongKhai = !item.HienThiCongKhai;
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Đã {(item.HienThiCongKhai ? "bật hiển thị công khai" : "ẩn")} mục {item.MaPhanHoi}.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi đổi trạng thái công khai {Ma}", maPhanHoi);
                TempData["ErrorMessage"] = "Lỗi khi cập nhật trạng thái hiển thị.";
            }

            return RedirectToPage(new { TuKhoa, LoaiLoc, TrangThaiLoc, SoSaoLoc });
        }
    }
}
