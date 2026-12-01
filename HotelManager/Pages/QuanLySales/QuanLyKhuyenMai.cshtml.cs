using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace HotelManager.Pages.QuanLySales
{
    public class QuanLyKhuyenMaiModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<QuanLyKhuyenMaiModel> _logger;

        public QuanLyKhuyenMaiModel(ApplicationDbContext context, ILogger<QuanLyKhuyenMaiModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        public List<KHUYEN_MAI> DanhSachKhuyenMai { get; set; } = new();

        // Thống kê KPI tổng quan
        public int TongChienDich { get; set; }
        public int DangHoatDong { get; set; }
        public int TongLuotDaDung { get; set; }
        public int TamDungHoacHetHan { get; set; }

        // Bộ lọc GET
        [BindProperty(SupportsGet = true)]
        public string? TuKhoa { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? LocPhamVi { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? LocTrangThai { get; set; }

        // Dữ liệu biểu mẫu Tạo / Sửa chiến dịch
        [BindProperty]
        public KHUYEN_MAI FormModel { get; set; } = new();

        public async Task OnGetAsync()
        {
            var tatCa = await _context.KHUYEN_MAI
                .AsNoTracking()
                .OrderByDescending(k => k.ThoiGianTao)
                .ToListAsync();

            TongChienDich = tatCa.Count;
            DangHoatDong = tatCa.Count(k => k.TrangThaiThucTe == "Đang chạy");
            TongLuotDaDung = tatCa.Sum(k => k.DaSuDung);
            TamDungHoacHetHan = tatCa.Count(k => k.TrangThaiThucTe is "Tạm dừng" or "Hết hạn" or "Hết lượt");

            IEnumerable<KHUYEN_MAI> ketQua = tatCa;

            if (!string.IsNullOrWhiteSpace(TuKhoa))
            {
                string kw = TuKhoa.Trim();
                ketQua = ketQua.Where(k =>
                    k.MaCode.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    k.TenChuongTrinh.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    (k.MoTa ?? string.Empty).Contains(kw, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(LocPhamVi) && LocPhamVi != "Tất cả phạm vi")
            {
                ketQua = ketQua.Where(k => string.Equals(k.PhamViApDung, LocPhamVi, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(LocTrangThai) && LocTrangThai != "Tất cả")
            {
                ketQua = ketQua.Where(k => string.Equals(k.TrangThaiThucTe, LocTrangThai, StringComparison.OrdinalIgnoreCase));
            }

            DanhSachKhuyenMai = ketQua.ToList();
        }

        // Tạo mới hoặc Cập nhật chiến dịch Khuyến mãi / Mã Voucher
        public async Task<IActionResult> OnPostLuuKhuyenMaiAsync()
        {
            string codeChuan = (FormModel.MaCode ?? string.Empty).Trim().ToUpperInvariant();
            string tenChuan = (FormModel.TenChuongTrinh ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(codeChuan) || !Regex.IsMatch(codeChuan, "^[A-Z0-9_-]{3,30}$"))
            {
                TempData["ErrorMessage"] = "Mã Voucher phải từ 3–30 ký tự, chỉ gồm chữ cái in hoa không dấu, chữ số, dấu gạch ngang (-) hoặc gạch dưới (_).";
                return RedirectToPage();
            }

            if (string.IsNullOrWhiteSpace(tenChuan))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập tên chương trình khuyến mãi.";
                return RedirectToPage();
            }

            if (FormModel.NgayKetThuc.Date < FormModel.NgayBatDau.Date)
            {
                TempData["ErrorMessage"] = "Ngày kết thúc phải lớn hơn hoặc bằng ngày bắt đầu áp dụng.";
                return RedirectToPage();
            }

            string loaiGiam = FormModel.LoaiGiam == "Số tiền" ? "Số tiền" : "Phần trăm";
            if (loaiGiam == "Phần trăm" && (FormModel.GiaTriGiam <= 0 || FormModel.GiaTriGiam > 100))
            {
                TempData["ErrorMessage"] = "Giá trị giảm theo Phần trăm phải nằm trong khoảng từ 1% đến 100%.";
                return RedirectToPage();
            }

            if (loaiGiam == "Số tiền" && FormModel.GiaTriGiam <= 0)
            {
                TempData["ErrorMessage"] = "Số tiền giảm phải lớn hơn 0 VNĐ.";
                return RedirectToPage();
            }

            if ((FormModel.GiamToiDa ?? 0) < 0 || (FormModel.DonToiThieu ?? 0) < 0 || (FormModel.SoLuongToiDa ?? 0) < 0)
            {
                TempData["ErrorMessage"] = "Giảm tối đa, đơn tối thiểu và số lượt sử dụng không được là số âm.";
                return RedirectToPage();
            }

            string phamVi = FormModel.PhamViApDung is "Phòng" or "Nhà hàng" ? FormModel.PhamViApDung : "Tất cả";
            string trangThai = FormModel.TrangThai == "Tạm dừng" ? "Tạm dừng" : "Hoạt động";

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                bool laTaoMoi = string.IsNullOrWhiteSpace(FormModel.MaKhuyenMai);

                bool trungMa = await _context.KHUYEN_MAI.AsNoTracking()
                    .AnyAsync(k => k.MaCode == codeChuan && (laTaoMoi || k.MaKhuyenMai != FormModel.MaKhuyenMai));
                if (trungMa)
                {
                    TempData["ErrorMessage"] = $"Mã Voucher '{codeChuan}' đã tồn tại trong hệ thống. Vui lòng chọn mã khác!";
                    return RedirectToPage();
                }

                string nguoiThucHien = User.Identity?.Name ?? "Sales";

                if (laTaoMoi)
                {
                    var kmMoi = new KHUYEN_MAI
                    {
                        MaKhuyenMai = BaoMatHelper.SinhMaNgauNhien("KM"),
                        MaCode = codeChuan,
                        TenChuongTrinh = tenChuan,
                        PhamViApDung = phamVi,
                        LoaiGiam = loaiGiam,
                        GiaTriGiam = FormModel.GiaTriGiam,
                        GiamToiDa = loaiGiam == "Phần trăm" && (FormModel.GiamToiDa ?? 0) > 0 ? FormModel.GiamToiDa : null,
                        DonToiThieu = (FormModel.DonToiThieu ?? 0) > 0 ? FormModel.DonToiThieu : null,
                        NgayBatDau = FormModel.NgayBatDau.Date,
                        NgayKetThuc = FormModel.NgayKetThuc.Date,
                        SoLuongToiDa = (FormModel.SoLuongToiDa ?? 0) > 0 ? FormModel.SoLuongToiDa : null,
                        DaSuDung = 0,
                        TrangThai = trangThai,
                        MoTa = string.IsNullOrWhiteSpace(FormModel.MoTa) ? null : FormModel.MoTa.Trim(),
                        NguoiTao = nguoiThucHien,
                        ThoiGianTao = DateTime.Now
                    };
                    _context.KHUYEN_MAI.Add(kmMoi);

                    _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                    {
                        MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                        TenDangNhap = nguoiThucHien,
                        HanhDong = "Tạo mã khuyến mãi / Voucher",
                        ChiTiet = $"Tạo mã {codeChuan} ({tenChuan}) — Phạm vi: {phamVi}, Giảm: {(loaiGiam == "Phần trăm" ? $"{FormModel.GiaTriGiam:0.##}%" : $"{FormModel.GiaTriGiam:N0} đ")}.",
                        ThoiGian = DateTime.Now
                    });

                    TempData["SuccessMessage"] = $"Đã phát hành mã Voucher '{codeChuan}' ({tenChuan}) thành công!";
                }
                else
                {
                    var kmCu = await _context.KHUYEN_MAI.FirstOrDefaultAsync(k => k.MaKhuyenMai == FormModel.MaKhuyenMai);
                    if (kmCu == null)
                    {
                        TempData["ErrorMessage"] = "Không tìm thấy chương trình khuyến mãi cần cập nhật.";
                        return RedirectToPage();
                    }

                    kmCu.MaCode = codeChuan;
                    kmCu.TenChuongTrinh = tenChuan;
                    kmCu.PhamViApDung = phamVi;
                    kmCu.LoaiGiam = loaiGiam;
                    kmCu.GiaTriGiam = FormModel.GiaTriGiam;
                    kmCu.GiamToiDa = loaiGiam == "Phần trăm" && (FormModel.GiamToiDa ?? 0) > 0 ? FormModel.GiamToiDa : null;
                    kmCu.DonToiThieu = (FormModel.DonToiThieu ?? 0) > 0 ? FormModel.DonToiThieu : null;
                    kmCu.NgayBatDau = FormModel.NgayBatDau.Date;
                    kmCu.NgayKetThuc = FormModel.NgayKetThuc.Date;
                    kmCu.SoLuongToiDa = (FormModel.SoLuongToiDa ?? 0) > 0 ? FormModel.SoLuongToiDa : null;
                    kmCu.TrangThai = trangThai;
                    kmCu.MoTa = string.IsNullOrWhiteSpace(FormModel.MoTa) ? null : FormModel.MoTa.Trim();

                    _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                    {
                        MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                        TenDangNhap = nguoiThucHien,
                        HanhDong = "Cập nhật mã khuyến mãi",
                        ChiTiet = $"Cập nhật mã {codeChuan} ({tenChuan}) — Trạng thái: {trangThai}.",
                        ThoiGian = DateTime.Now
                    });

                    TempData["SuccessMessage"] = $"Đã cập nhật chiến dịch '{codeChuan}' thành công!";
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi lưu khuyến mãi {Code}", codeChuan);
                TempData["ErrorMessage"] = "Không thể lưu chương trình khuyến mãi do lỗi hệ thống.";
            }

            return RedirectToPage();
        }

        // Bật / Tạm dừng nhanh một chiến dịch khuyến mãi
        public async Task<IActionResult> OnPostDoiTrangThaiAsync(string maKhuyenMai)
        {
            if (string.IsNullOrWhiteSpace(maKhuyenMai)) return RedirectToPage();

            try
            {
                var km = await _context.KHUYEN_MAI.FirstOrDefaultAsync(k => k.MaKhuyenMai == maKhuyenMai);
                if (km == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy chương trình khuyến mãi.";
                    return RedirectToPage();
                }

                km.TrangThai = km.TrangThai == "Hoạt động" ? "Tạm dừng" : "Hoạt động";

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                    TenDangNhap = User.Identity?.Name ?? "Sales",
                    HanhDong = "Đổi trạng thái Voucher",
                    ChiTiet = $"Chuyển mã {km.MaCode} sang trạng thái '{km.TrangThai}'.",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã chuyển mã '{km.MaCode}' sang trạng thái {km.TrangThai}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi đổi trạng thái khuyến mãi {MaKM}", maKhuyenMai);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi khi cập nhật trạng thái mã khuyến mãi.";
            }

            return RedirectToPage();
        }

        // Xóa mã khuyến mãi chưa có lượt sử dụng (mã đã dùng chỉ được Tạm dừng để bảo toàn đối soát)
        public async Task<IActionResult> OnPostXoaAsync(string maKhuyenMai)
        {
            if (string.IsNullOrWhiteSpace(maKhuyenMai)) return RedirectToPage();

            try
            {
                var km = await _context.KHUYEN_MAI.FirstOrDefaultAsync(k => k.MaKhuyenMai == maKhuyenMai);
                if (km == null) return RedirectToPage();

                if (km.DaSuDung > 0)
                {
                    TempData["ErrorMessage"] = $"Không thể xóa mã '{km.MaCode}' vì đã có {km.DaSuDung} lượt sử dụng thực tế. Vui lòng chọn 'Tạm dừng' để ngừng áp dụng.";
                    return RedirectToPage();
                }

                _context.KHUYEN_MAI.Remove(km);
                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                    TenDangNhap = User.Identity?.Name ?? "Sales",
                    HanhDong = "Xóa mã khuyến mãi",
                    ChiTiet = $"Xóa mã Voucher chưa sử dụng: {km.MaCode} ({km.TenChuongTrinh}).",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã xóa mã Voucher '{km.MaCode}'.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xóa khuyến mãi {MaKM}", maKhuyenMai);
                TempData["ErrorMessage"] = "Không thể xóa chương trình khuyến mãi do lỗi hệ thống.";
            }

            return RedirectToPage();
        }
    }
}
