using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HotelManager.Pages.QuanLyLichCaNhan
{
    [Authorize(Policy = HangSoHeThong.PolicyNoiBo)]
    public class NhatKyCaVaHoTroModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<NhatKyCaVaHoTroModel> _logger;

        public static readonly string[] DanhSachBoPhan =
        {
            "Lễ tân",
            "Buồng phòng",
            "Kỹ thuật",
            "Nhà hàng",
            "Bếp",
            "Thu ngân Nhà hàng",
            "Kho",
            "Sales",
            "Kế toán",
            "Quản lý"
        };

        public NhatKyCaVaHoTroModel(ApplicationDbContext context, ILogger<NhatKyCaVaHoTroModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        [BindProperty(SupportsGet = true)]
        public string Tab { get; set; } = "nhatky"; // "nhatky" | "hotro"

        [BindProperty(SupportsGet = true)]
        public string? BoPhanLoc { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? TrangThaiHoTroLoc { get; set; }

        [BindProperty(SupportsGet = true)]
        public string PhamViHoTro { get; set; } = "tatca"; // "tatca" | "den" | "di"

        public string TenNhanVienHienTai { get; set; } = string.Empty;
        public string BoPhanHienTai { get; set; } = "Nội bộ";
        public bool LaQuanLy { get; set; }

        public List<NHAT_KY_CA_TRUC> DanhSachNhatKy { get; set; } = new();
        public List<YEU_CAU_HO_TRO_NOI_BO> DanhSachYeuCau { get; set; } = new();

        public int SoNhatKyChoNhan { get; set; }
        public int SoYeuCauChoBoPhanToi { get; set; }

        public static string QuyDoiVaiTroSangBoPhan(string? vaiTro)
        {
            return (vaiTro ?? string.Empty).Trim() switch
            {
                HangSoHeThong.VaiTroLeTan => "Lễ tân",
                HangSoHeThong.VaiTroBuongPhong or HangSoHeThong.VaiTroBuongPhongCu => "Buồng phòng",
                HangSoHeThong.VaiTroKyThuat or HangSoHeThong.VaiTroKyThuatCu => "Kỹ thuật",
                HangSoHeThong.VaiTroPhucVu => "Nhà hàng",
                HangSoHeThong.VaiTroDauBep => "Bếp",
                HangSoHeThong.VaiTroThuNgan => "Thu ngân Nhà hàng",
                HangSoHeThong.VaiTroThuKho => "Kho",
                HangSoHeThong.VaiTroSales => "Sales",
                HangSoHeThong.VaiTroKeToan => "Kế toán",
                HangSoHeThong.VaiTroQuanLy or HangSoHeThong.VaiTroGiamDoc => "Quản lý",
                _ => "Quản lý"
            };
        }

        private async Task<(string? MaNV, string HoTen, string BoPhan)> LayThongTinNhanVienAsync()
        {
            string username = User.Identity?.Name ?? "Nhân viên";
            string role = User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
            string boPhan = QuyDoiVaiTroSangBoPhan(role);
            string? maNV = User.FindFirst("MaNV")?.Value;

            if (string.IsNullOrWhiteSpace(maNV))
            {
                var tk = await _context.TAI_KHOAN.AsNoTracking().FirstOrDefaultAsync(t => t.TenDangNhap == username);
                maNV = tk?.NHAN_VIENMaNV;
            }

            if (!string.IsNullOrWhiteSpace(maNV))
            {
                var nv = await _context.NHAN_VIEN.AsNoTracking().FirstOrDefaultAsync(n => n.MaNV == maNV);
                if (nv != null && !string.IsNullOrWhiteSpace(nv.HoTen))
                    return (maNV, nv.HoTen, boPhan);
            }

            return (maNV, username, boPhan);
        }

        public async Task OnGetAsync()
        {
            LaQuanLy = User.IsInRole(HangSoHeThong.VaiTroQuanLy) || User.IsInRole(HangSoHeThong.VaiTroGiamDoc);
            var (_, hoTen, boPhan) = await LayThongTinNhanVienAsync();
            TenNhanVienHienTai = hoTen;
            BoPhanHienTai = boPhan;

            if (Tab != "hotro") Tab = "nhatky";

            try
            {
                // 1. Nhật ký ca trực (Shift Handover Logbook)
                var nkQuery = _context.NHAT_KY_CA_TRUC.AsNoTracking().AsQueryable();
                if (!string.IsNullOrWhiteSpace(BoPhanLoc) && BoPhanLoc != "Tất cả")
                {
                    nkQuery = nkQuery.Where(n => n.BoPhan == BoPhanLoc);
                }
                else if (!LaQuanLy)
                {
                    // Nhân viên mặc định xem nhật ký bộ phận mình (hoặc chọn bộ phận khác qua bộ lọc)
                    nkQuery = nkQuery.Where(n => n.BoPhan == boPhan || n.BoPhan == "Quản lý");
                }

                DanhSachNhatKy = await nkQuery
                    .OrderByDescending(n => n.ThoiGianTao)
                    .Take(60)
                    .ToListAsync();

                SoNhatKyChoNhan = await _context.NHAT_KY_CA_TRUC.AsNoTracking()
                    .CountAsync(n => n.TrangThaiXacNhan == "Chờ ca sau nhận" && (LaQuanLy || n.BoPhan == boPhan));

                // 2. Yêu cầu hỗ trợ liên bộ phận (Cross-Department Support Requests)
                var ycQuery = _context.YEU_CAU_HO_TRO_NOI_BO.AsNoTracking().AsQueryable();

                if (PhamViHoTro == "den")
                {
                    ycQuery = ycQuery.Where(y => y.BoPhanNhan == boPhan);
                }
                else if (PhamViHoTro == "di")
                {
                    ycQuery = ycQuery.Where(y => y.BoPhanGui == boPhan);
                }
                else if (!LaQuanLy)
                {
                    ycQuery = ycQuery.Where(y => y.BoPhanNhan == boPhan || y.BoPhanGui == boPhan);
                }

                if (!string.IsNullOrWhiteSpace(TrangThaiHoTroLoc) && TrangThaiHoTroLoc != "Tất cả")
                {
                    ycQuery = ycQuery.Where(y => y.TrangThai == TrangThaiHoTroLoc);
                }

                DanhSachYeuCau = await ycQuery
                    .OrderByDescending(y => y.TrangThai == "Mới gửi" || y.TrangThai == "Đang xử lý")
                    .ThenByDescending(y => y.ThoiGianTao)
                    .Take(80)
                    .ToListAsync();

                SoYeuCauChoBoPhanToi = await _context.YEU_CAU_HO_TRO_NOI_BO.AsNoTracking()
                    .CountAsync(y => (y.TrangThai == "Mới gửi" || y.TrangThai == "Đang xử lý")
                                     && (LaQuanLy || y.BoPhanNhan == boPhan));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tải dữ liệu Nhật ký ca trực & Hỗ trợ nội bộ.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi khi tải dữ liệu vận hành nội bộ.";
            }
        }

        // Tạo mới Nhật ký bàn giao ca trực
        public async Task<IActionResult> OnPostTaoNhatKyCaAsync(
            DateTime ngayTruc,
            string caLamViec,
            string boPhan,
            string mucDoQuanTrong,
            string noiDungBanGiao,
            string? luuYCaSau)
        {
            if (string.IsNullOrWhiteSpace(noiDungBanGiao))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập nội dung bàn giao ca trực.";
                return RedirectToPage(new { Tab = "nhatky" });
            }

            try
            {
                var (maNV, hoTen, boPhanMacDinh) = await LayThongTinNhanVienAsync();
                string bp = string.IsNullOrWhiteSpace(boPhan) ? boPhanMacDinh : boPhan.Trim();
                var entry = new NHAT_KY_CA_TRUC
                {
                    MaNhatKyCa = BaoMatHelper.SinhMaNgauNhien("NKC"),
                    NgayTruc = ngayTruc == default ? DateTime.Today : ngayTruc.Date,
                    CaLamViec = string.IsNullOrWhiteSpace(caLamViec) ? "Ca Sáng" : caLamViec.Trim(),
                    BoPhan = bp,
                    NHAN_VIENMaNV = maNV,
                    NguoiGhiTen = hoTen,
                    NoiDungBanGiao = noiDungBanGiao.Trim(),
                    LuuYCaSau = string.IsNullOrWhiteSpace(luuYCaSau) ? null : luuYCaSau.Trim(),
                    MucDoQuanTrong = string.IsNullOrWhiteSpace(mucDoQuanTrong) ? "Bình thường" : mucDoQuanTrong.Trim(),
                    TrangThaiXacNhan = "Chờ ca sau nhận",
                    ThoiGianTao = DateTime.Now
                };

                _context.NHAT_KY_CA_TRUC.Add(entry);
                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                    TenDangNhap = User.Identity?.Name ?? hoTen,
                    HanhDong = "Ghi Nhật ký ca trực",
                    ChiTiet = $"[{bp} - {entry.CaLamViec}] {hoTen} đã ghi sổ bàn giao ca ({entry.MucDoQuanTrong}).",
                    ThoiGian = DateTime.Now
                });
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã lưu Nhật ký giao ca ({entry.CaLamViec} - {bp}) thành công!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi lưu Nhật ký ca trực.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi lưu Nhật ký ca trực.";
            }

            return RedirectToPage(new { Tab = "nhatky" });
        }

        // Xác nhận nhận bàn giao từ ca trước
        public async Task<IActionResult> OnPostXacNhanNhanCaAsync(string maNhatKyCa)
        {
            try
            {
                var entry = await _context.NHAT_KY_CA_TRUC.FirstOrDefaultAsync(n => n.MaNhatKyCa == maNhatKyCa);
                if (entry == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy bản ghi nhật ký ca cần xác nhận.";
                    return RedirectToPage(new { Tab = "nhatky" });
                }

                var (_, hoTen, _) = await LayThongTinNhanVienAsync();
                entry.TrangThaiXacNhan = "Đã nhận bàn giao";
                entry.NguoiNhanCaTen = hoTen;
                entry.ThoiGianNhanCa = DateTime.Now;

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                    TenDangNhap = User.Identity?.Name ?? hoTen,
                    HanhDong = "Xác nhận nhận ca trực",
                    ChiTiet = $"{hoTen} đã xác nhận nhận bàn giao Nhật ký {entry.MaNhatKyCa} ({entry.BoPhan} - {entry.CaLamViec}).",
                    ThoiGian = DateTime.Now
                });
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã xác nhận nhận bàn giao ca ({entry.CaLamViec} - {entry.BoPhan})!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xác nhận nhận ca {MaNK}", maNhatKyCa);
                TempData["ErrorMessage"] = "Không thể xác nhận bàn giao ca.";
            }

            return RedirectToPage(new { Tab = "nhatky" });
        }

        // Gửi Yêu cầu hỗ trợ liên bộ phận mới
        public async Task<IActionResult> OnPostTaoYeuCauHoTroAsync(
            string boPhanNhan,
            string? viTriPhongBan,
            string mucDoUuTien,
            string tieuDe,
            string noiDung)
        {
            if (string.IsNullOrWhiteSpace(boPhanNhan) || string.IsNullOrWhiteSpace(tieuDe) || string.IsNullOrWhiteSpace(noiDung))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ Bộ phận nhận, Tiêu đề và Nội dung yêu cầu hỗ trợ.";
                return RedirectToPage(new { Tab = "hotro" });
            }

            try
            {
                var (maNV, hoTen, boPhanGui) = await LayThongTinNhanVienAsync();
                var yc = new YEU_CAU_HO_TRO_NOI_BO
                {
                    MaYeuCau = BaoMatHelper.SinhMaNgauNhien("HT"),
                    BoPhanGui = boPhanGui,
                    NguoiGuiMaNV = maNV,
                    NguoiGuiTen = hoTen,
                    BoPhanNhan = boPhanNhan.Trim(),
                    ViTriPhongBan = string.IsNullOrWhiteSpace(viTriPhongBan) ? null : viTriPhongBan.Trim(),
                    MucDoUuTien = string.IsNullOrWhiteSpace(mucDoUuTien) ? "Bình thường" : mucDoUuTien.Trim(),
                    TieuDe = tieuDe.Trim(),
                    NoiDung = noiDung.Trim(),
                    TrangThai = "Mới gửi",
                    ThoiGianTao = DateTime.Now
                };

                _context.YEU_CAU_HO_TRO_NOI_BO.Add(yc);
                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                    TenDangNhap = User.Identity?.Name ?? hoTen,
                    HanhDong = "Gửi yêu cầu hỗ trợ nội bộ",
                    ChiTiet = $"[{yc.BoPhanGui} -> {yc.BoPhanNhan}] ({yc.MucDoUuTien}) {yc.TieuDe}" +
                              (!string.IsNullOrEmpty(yc.ViTriPhongBan) ? $" tại {yc.ViTriPhongBan}" : ""),
                    ThoiGian = DateTime.Now
                });
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã gửi yêu cầu hỗ trợ '{yc.TieuDe}' tới bộ phận {yc.BoPhanNhan}! Thông báo đã được đẩy tới chuông hệ thống của bộ phận nhận.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi gửi yêu cầu hỗ trợ nội bộ.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi gửi yêu cầu hỗ trợ.";
            }

            return RedirectToPage(new { Tab = "hotro" });
        }

        // Cập nhật trạng thái Yêu cầu hỗ trợ (Tiếp nhận / Hoàn thành / Hủy)
        public async Task<IActionResult> OnPostCapNhatYeuCauAsync(string maYeuCau, string trangThaiMoi, string? phanHoiXuLy)
        {
            try
            {
                var yc = await _context.YEU_CAU_HO_TRO_NOI_BO.FirstOrDefaultAsync(y => y.MaYeuCau == maYeuCau);
                if (yc == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy yêu cầu hỗ trợ cần cập nhật.";
                    return RedirectToPage(new { Tab = "hotro" });
                }

                var (_, hoTen, _) = await LayThongTinNhanVienAsync();
                string tt = (trangThaiMoi ?? string.Empty).Trim();
                if (tt != "Đang xử lý" && tt != "Hoàn thành" && tt != "Đã hủy")
                {
                    TempData["ErrorMessage"] = "Trạng thái cập nhật không hợp lệ.";
                    return RedirectToPage(new { Tab = "hotro" });
                }

                yc.TrangThai = tt;
                yc.NguoiXuLyTen = hoTen;
                if (!string.IsNullOrWhiteSpace(phanHoiXuLy))
                    yc.PhanHoiXuLy = phanHoiXuLy.Trim();
                if (tt == "Hoàn thành")
                    yc.ThoiGianHoanThanh = DateTime.Now;

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                    TenDangNhap = User.Identity?.Name ?? hoTen,
                    HanhDong = $"Cập nhật hỗ trợ nội bộ ({tt})",
                    ChiTiet = $"YC {yc.MaYeuCau} ({yc.TieuDe}): {hoTen} chuyển sang '{tt}'.",
                    ThoiGian = DateTime.Now
                });
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã cập nhật yêu cầu '{yc.TieuDe}' sang trạng thái {tt}!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi cập nhật yêu cầu hỗ trợ {MaYC}", maYeuCau);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi khi cập nhật yêu cầu hỗ trợ.";
            }

            return RedirectToPage(new { Tab = "hotro" });
        }
    }
}
