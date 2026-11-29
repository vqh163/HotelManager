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
using System.Threading.Tasks;

namespace HotelManager.Pages.QuanLyHoSo
{
    /// <summary>
    /// Trang Quản lý Hồ sơ & Công nợ Doanh nghiệp (B2B) dành cho Sales, Quản lý, Giám đốc và Kế toán (UC_05).
    /// Hỗ trợ CRUD DOI_TAC, thiết lập chiết khấu & hạn mức công nợ, cảnh báo vượt hạn mức,
    /// xem lịch sử booking của đối tác và lập phiếu Ghi nợ / Thu hồi công nợ nguyên tử (Atomic Transaction).
    /// </summary>
    [Authorize(Policy = HangSoHeThong.PolicyDoiTacB2B)]
    public class QuanLyDoiTacB2BModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<QuanLyDoiTacB2BModel> _logger;

        public QuanLyDoiTacB2BModel(ApplicationDbContext context, ILogger<QuanLyDoiTacB2BModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        public class DoiTacB2BViewModel
        {
            public string MaDoiTac { get; set; } = string.Empty;
            public string TenDoiTac { get; set; } = string.Empty;
            public string LoaiDoiTac { get; set; } = string.Empty;
            public string NguoiLienHe { get; set; } = string.Empty;
            public string SDT { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public double ChietKhau { get; set; }
            public decimal HanMucCongNo { get; set; }
            public decimal SoDuCongNo { get; set; }
            public decimal TyLeSuDungHanMuc => HanMucCongNo > 0 ? Math.Round((SoDuCongNo / HanMucCongNo) * 100m, 1) : 0m;
            public bool VuotHanMuc => HanMucCongNo > 0 && SoDuCongNo > HanMucCongNo;
            public bool CanHanMuc => HanMucCongNo > 0 && !VuotHanMuc && SoDuCongNo >= HanMucCongNo * 0.8m;
            public int SoBooking { get; set; }
            public decimal TongDoanhThuBooking { get; set; }
            public string LichSuCongNoJson { get; set; } = "[]";
            public string LichSuBookingJson { get; set; } = "[]";
        }

        // === BỘ LỌC TÌM KIẾM ===
        [BindProperty(SupportsGet = true)]
        public string? TuKhoa { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? LoaiDoiTacLoc { get; set; } = "Tất cả";

        [BindProperty(SupportsGet = true)]
        public string? TrangThaiNoLoc { get; set; } = "Tất cả";

        // === BINDING CRUD ĐỐI TÁC ===
        [BindProperty]
        public string? MaDoiTacInput { get; set; }

        [BindProperty]
        public string TenDoiTacInput { get; set; } = string.Empty;

        [BindProperty]
        public string LoaiDoiTacInput { get; set; } = "Công ty lữ hành";

        [BindProperty]
        public string? NguoiLienHeInput { get; set; }

        [BindProperty]
        public string? SDTInput { get; set; }

        [BindProperty]
        public string? EmailInput { get; set; }

        [BindProperty]
        public double ChietKhauInput { get; set; } = 10;

        [BindProperty]
        public decimal HanMucCongNoInput { get; set; } = 50000000m;

        // === BINDING GHI NỢ / THU HỒI CÔNG NỢ ===
        [BindProperty]
        public string MaDoiTacCongNo { get; set; } = string.Empty;

        [BindProperty]
        public string? MaDatPhongCongNo { get; set; }

        [BindProperty]
        public decimal SoTienCongNo { get; set; }

        [BindProperty]
        public string PhuongThucCongNo { get; set; } = "Chuyển khoản";

        [BindProperty]
        public string? MaChungTuCongNo { get; set; }

        [BindProperty]
        public string? GhiChuCongNo { get; set; }

        // === DỮ LIỆU VIEW & KPI ===
        public List<DoiTacB2BViewModel> DanhSachDoiTac { get; set; } = new List<DoiTacB2BViewModel>();
        public int TongSoDoiTac { get; set; }
        public decimal TongDuNoToanHeThong { get; set; }
        public int SoDoiTacVuotHoacCanHanMuc { get; set; }
        public decimal TongDoanhThuB2B { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            try
            {
                var dsDoiTacDb = await _context.DOI_TAC.AsNoTracking()
                    .OrderBy(d => d.TenDoiTac)
                    .ToListAsync();

                var dsBookingB2B = await _context.DAT_PHONG.AsNoTracking()
                    .Where(dp => !string.IsNullOrEmpty(dp.DOI_TACMaDoiTac))
                    .OrderByDescending(dp => dp.NgayDat)
                    .ToListAsync();

                var maDatPhongs = dsBookingB2B.Select(b => b.MaDatPhong).ToList();
                var dsChiTietDP = await _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                    .Where(c => c.DAT_PHONGMaDatPhong != null && maDatPhongs.Contains(c.DAT_PHONGMaDatPhong))
                    .ToListAsync();

                var dsHoaDonB2B = await _context.HOA_DON.AsNoTracking()
                    .Where(h => h.DAT_PHONGMaDatPhong != null && maDatPhongs.Contains(h.DAT_PHONGMaDatPhong))
                    .ToListAsync();

                var dsGiaoDichCongNo = await _context.GIAO_DICH_CONG_NO_B2B.AsNoTracking()
                    .OrderByDescending(g => g.ThoiGianGiaoDich)
                    .ToListAsync();

                var allViewModels = new List<DoiTacB2BViewModel>();

                foreach (var dt in dsDoiTacDb)
                {
                    var bookings = dsBookingB2B.Where(b => b.DOI_TACMaDoiTac == dt.MaDoiTac).ToList();
                    decimal tongDoanhThu = 0m;
                    var bookingDtos = new List<object>();

                    foreach (var b in bookings)
                    {
                        var hd = dsHoaDonB2B.FirstOrDefault(h => h.DAT_PHONGMaDatPhong == b.MaDatPhong);
                        decimal giaTri = hd != null
                            ? (hd.TongTienThanhToan ?? 0m) + (hd.TienCocDaTru ?? 0m)
                            : dsChiTietDP.Where(c => c.DAT_PHONGMaDatPhong == b.MaDatPhong)
                                         .Sum(c => (c.DonGia ?? 0m) * Math.Max(1, c.SoNgayO));

                        if (b.TrangThaiDatPhong != HangSoHeThong.DatPhongDaHuy)
                            tongDoanhThu += giaTri;

                        bookingDtos.Add(new
                        {
                            maDatPhong = b.MaDatPhong,
                            ngayNhan = b.NgayNhan?.ToString("dd/MM/yyyy") ?? "--",
                            ngayTra = b.NgayTra?.ToString("dd/MM/yyyy") ?? "--",
                            soKhach = b.SoLuongKhach ?? 1,
                            giaTri,
                            trangThai = b.TrangThaiDatPhong ?? ""
                        });
                    }

                    var logs = dsGiaoDichCongNo
                        .Where(g => g.DOI_TACMaDoiTac == dt.MaDoiTac)
                        .Take(30)
                        .Select(g => new
                        {
                            maGiaoDich = g.MaGiaoDich,
                            loai = g.LoaiGiaoDich,
                            soTien = g.SoTien,
                            soDuSau = g.SoDuSauGiaoDich,
                            phuongThuc = g.PhuongThuc ?? "",
                            maChungTu = g.MaChungTu ?? "",
                            maDatPhong = g.DAT_PHONGMaDatPhong ?? "",
                            ghiChu = g.GhiChu ?? "",
                            nguoiThucHien = g.NguoiThucHien ?? "",
                            thoiGian = g.ThoiGianGiaoDich.ToString("dd/MM/yyyy HH:mm")
                        }).ToList();

                    allViewModels.Add(new DoiTacB2BViewModel
                    {
                        MaDoiTac = dt.MaDoiTac,
                        TenDoiTac = dt.TenDoiTac ?? dt.MaDoiTac,
                        LoaiDoiTac = dt.LoaiDoiTac ?? "Doanh nghiệp",
                        NguoiLienHe = dt.NguoiLienHe ?? string.Empty,
                        SDT = dt.SDT ?? string.Empty,
                        Email = dt.Email ?? string.Empty,
                        ChietKhau = dt.ChietKhau ?? 0,
                        HanMucCongNo = dt.HanMucCongNo ?? 0m,
                        SoDuCongNo = dt.SoDuCongNo ?? 0m,
                        SoBooking = bookings.Count,
                        TongDoanhThuBooking = tongDoanhThu,
                        LichSuCongNoJson = Uri.EscapeDataString(JsonSerializer.Serialize(logs)),
                        LichSuBookingJson = Uri.EscapeDataString(JsonSerializer.Serialize(bookingDtos))
                    });
                }

                // Tính KPI tổng quan
                TongSoDoiTac = allViewModels.Count;
                TongDuNoToanHeThong = allViewModels.Sum(x => x.SoDuCongNo);
                SoDoiTacVuotHoacCanHanMuc = allViewModels.Count(x => x.VuotHanMuc || x.CanHanMuc);
                TongDoanhThuB2B = allViewModels.Sum(x => x.TongDoanhThuBooking);

                // Áp dụng bộ lọc
                var filtered = allViewModels.AsEnumerable();

                if (!string.IsNullOrWhiteSpace(LoaiDoiTacLoc) && LoaiDoiTacLoc != "Tất cả")
                    filtered = filtered.Where(x => x.LoaiDoiTac.Equals(LoaiDoiTacLoc, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(TrangThaiNoLoc) && TrangThaiNoLoc != "Tất cả")
                {
                    if (TrangThaiNoLoc == "VuotHanMuc") filtered = filtered.Where(x => x.VuotHanMuc || x.CanHanMuc);
                    else if (TrangThaiNoLoc == "CoNo") filtered = filtered.Where(x => x.SoDuCongNo > 0);
                    else if (TrangThaiNoLoc == "KhongNo") filtered = filtered.Where(x => x.SoDuCongNo <= 0);
                }

                if (!string.IsNullOrWhiteSpace(TuKhoa))
                {
                    string kw = TuKhoa.Trim();
                    filtered = filtered.Where(x =>
                        x.MaDoiTac.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.TenDoiTac.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.NguoiLienHe.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.SDT.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                        x.Email.Contains(kw, StringComparison.OrdinalIgnoreCase));
                }

                DanhSachDoiTac = filtered
                    .OrderByDescending(x => x.VuotHanMuc)
                    .ThenByDescending(x => x.SoDuCongNo)
                    .ThenBy(x => x.TenDoiTac)
                    .ToList();

                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tải danh sách đối tác B2B.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi khi tải danh sách đối tác & công nợ B2B.";
                return Page();
            }
        }

        // 1. Thêm mới hồ sơ đối tác B2B
        public async Task<IActionResult> OnPostThemDoiTacAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(TenDoiTacInput))
                {
                    TempData["ErrorMessage"] = "Vui lòng nhập Tên doanh nghiệp / đối tác!";
                    return RedirectToPage();
                }

                string maDT = string.IsNullOrWhiteSpace(MaDoiTacInput)
                    ? BaoMatHelper.SinhMaNgauNhien("DT")
                    : MaDoiTacInput.Trim().ToUpperInvariant();

                if (maDT.Length > 20) maDT = maDT.Substring(0, 20);

                bool trungMa = await _context.DOI_TAC.AsNoTracking().AnyAsync(d => d.MaDoiTac == maDT);
                if (trungMa)
                {
                    TempData["ErrorMessage"] = $"Mã đối tác '{maDT}' đã tồn tại trong hệ thống!";
                    return RedirectToPage();
                }

                string? sdt = string.IsNullOrWhiteSpace(SDTInput) ? null : SDTInput.Trim();
                if (!string.IsNullOrEmpty(sdt) && sdt.Length > 10) sdt = sdt.Substring(0, 10);

                var dtMoi = new DOI_TAC
                {
                    MaDoiTac = maDT,
                    TenDoiTac = TenDoiTacInput.Trim(),
                    LoaiDoiTac = string.IsNullOrWhiteSpace(LoaiDoiTacInput) ? "Doanh nghiệp" : LoaiDoiTacInput.Trim(),
                    NguoiLienHe = NguoiLienHeInput?.Trim(),
                    SDT = sdt,
                    Email = EmailInput?.Trim(),
                    ChietKhau = Math.Clamp(ChietKhauInput, 0, 50),
                    HanMucCongNo = Math.Max(0, HanMucCongNoInput),
                    SoDuCongNo = 0m
                };

                _context.DOI_TAC.Add(dtMoi);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã thêm đối tác B2B '{dtMoi.TenDoiTac}' ({dtMoi.MaDoiTac}) thành công!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi thêm đối tác B2B.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi thêm đối tác B2B.";
            }

            return RedirectToPage();
        }

        // 2. Cập nhật thông tin hồ sơ & hạn mức công nợ đối tác B2B
        public async Task<IActionResult> OnPostSuaDoiTacAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(MaDoiTacInput) || string.IsNullOrWhiteSpace(TenDoiTacInput))
                {
                    TempData["ErrorMessage"] = "Thiếu mã hoặc tên đối tác cần cập nhật!";
                    return RedirectToPage();
                }

                var dt = await _context.DOI_TAC.FirstOrDefaultAsync(d => d.MaDoiTac == MaDoiTacInput.Trim());
                if (dt == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy đối tác B2B cần chỉnh sửa!";
                    return RedirectToPage();
                }

                string? sdt = string.IsNullOrWhiteSpace(SDTInput) ? null : SDTInput.Trim();
                if (!string.IsNullOrEmpty(sdt) && sdt.Length > 10) sdt = sdt.Substring(0, 10);

                dt.TenDoiTac = TenDoiTacInput.Trim();
                dt.LoaiDoiTac = string.IsNullOrWhiteSpace(LoaiDoiTacInput) ? dt.LoaiDoiTac : LoaiDoiTacInput.Trim();
                dt.NguoiLienHe = NguoiLienHeInput?.Trim();
                dt.SDT = sdt;
                dt.Email = EmailInput?.Trim();
                dt.ChietKhau = Math.Clamp(ChietKhauInput, 0, 50);
                dt.HanMucCongNo = Math.Max(0, HanMucCongNoInput);

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã cập nhật hồ sơ đối tác '{dt.TenDoiTac}' ({dt.MaDoiTac})!";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi cập nhật đối tác {MaDT}", MaDoiTacInput);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi cập nhật đối tác.";
            }

            return RedirectToPage();
        }

        // 3. Xóa đối tác (chặn xóa nếu còn dư nợ hoặc đã phát sinh đơn đặt phòng / lịch sử công nợ)
        public async Task<IActionResult> OnPostXoaDoiTacAsync(string maDoiTac)
        {
            try
            {
                var dt = await _context.DOI_TAC.FirstOrDefaultAsync(d => d.MaDoiTac == maDoiTac);
                if (dt == null) return RedirectToPage();

                if ((dt.SoDuCongNo ?? 0m) > 0)
                {
                    TempData["ErrorMessage"] = $"Không thể xóa đối tác '{dt.TenDoiTac}' vì vẫn còn số dư công nợ {(dt.SoDuCongNo ?? 0m):N0} đ!";
                    return RedirectToPage();
                }

                bool coBooking = await _context.DAT_PHONG.AsNoTracking().AnyAsync(b => b.DOI_TACMaDoiTac == maDoiTac);
                bool coLichSuNo = await _context.GIAO_DICH_CONG_NO_B2B.AsNoTracking().AnyAsync(g => g.DOI_TACMaDoiTac == maDoiTac);
                if (coBooking || coLichSuNo)
                {
                    TempData["ErrorMessage"] = $"Không thể xóa đối tác '{dt.TenDoiTac}' vì đã có lịch sử đặt phòng hoặc giao dịch công nợ phục vụ đối soát!";
                    return RedirectToPage();
                }

                _context.DOI_TAC.Remove(dt);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Đã xóa đối tác '{dt.TenDoiTac}' thành công.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xóa đối tác {MaDT}", maDoiTac);
                TempData["ErrorMessage"] = "Không thể xóa đối tác do lỗi hệ thống.";
            }

            return RedirectToPage();
        }

        // 4. Lập phiếu Ghi nợ mới cho đối tác B2B (Transaction nguyên tử + cảnh báo vượt hạn mức)
        public async Task<IActionResult> OnPostGhiNoAsync()
        {
            if (SoTienCongNo <= 0)
            {
                TempData["ErrorMessage"] = "Số tiền ghi nợ phải lớn hơn 0!";
                return RedirectToPage();
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var dt = await _context.DOI_TAC.FirstOrDefaultAsync(d => d.MaDoiTac == MaDoiTacCongNo);
                if (dt == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy đối tác B2B!";
                    return RedirectToPage();
                }

                decimal soDuMoi = (dt.SoDuCongNo ?? 0m) + SoTienCongNo;
                dt.SoDuCongNo = soDuMoi;

                var gd = new GIAO_DICH_CONG_NO_B2B
                {
                    MaGiaoDich = BaoMatHelper.SinhMaNgauNhien("CN"),
                    DOI_TACMaDoiTac = dt.MaDoiTac,
                    DAT_PHONGMaDatPhong = string.IsNullOrWhiteSpace(MaDatPhongCongNo) ? null : MaDatPhongCongNo.Trim(),
                    LoaiGiaoDich = "Ghi nợ",
                    SoTien = SoTienCongNo,
                    SoDuSauGiaoDich = soDuMoi,
                    PhuongThuc = "Ghi nợ hợp đồng B2B",
                    MaChungTu = MaChungTuCongNo?.Trim(),
                    GhiChu = GhiChuCongNo?.Trim(),
                    NguoiThucHien = User.Identity?.Name ?? "Sales/Kế toán",
                    ThoiGianGiaoDich = DateTime.Now
                };
                _context.GIAO_DICH_CONG_NO_B2B.Add(gd);

                string canhBaoHanMuc = (dt.HanMucCongNo ?? 0m) > 0 && soDuMoi > dt.HanMucCongNo
                    ? $" (CẢNH BÁO: Dư nợ {soDuMoi:N0} đ đã vượt hạn mức {dt.HanMucCongNo:N0} đ!)"
                    : string.Empty;

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Nhân viên",
                    HanhDong = "Ghi nợ công nợ B2B",
                    ChiTiet = $"Ghi nợ +{SoTienCongNo:N0} đ cho {dt.TenDoiTac} ({dt.MaDoiTac}). Dư nợ mới: {soDuMoi:N0} đ",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"Đã ghi nợ +{SoTienCongNo:N0} đ cho đối tác '{dt.TenDoiTac}'. Số dư công nợ hiện tại: {soDuMoi:N0} đ.{canhBaoHanMuc}";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi ghi nợ B2B cho {MaDT}", MaDoiTacCongNo);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi ghi nợ B2B.";
            }

            return RedirectToPage();
        }

        // 5. Lập phiếu Thu hồi công nợ B2B (Transaction nguyên tử + chống thu vượt số dư + ghi sổ THANH_TOAN)
        public async Task<IActionResult> OnPostThuNoAsync()
        {
            if (SoTienCongNo <= 0)
            {
                TempData["ErrorMessage"] = "Số tiền thu hồi công nợ phải lớn hơn 0!";
                return RedirectToPage();
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var dt = await _context.DOI_TAC.FirstOrDefaultAsync(d => d.MaDoiTac == MaDoiTacCongNo);
                if (dt == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy đối tác B2B!";
                    return RedirectToPage();
                }

                decimal duNoHienTai = dt.SoDuCongNo ?? 0m;
                if (SoTienCongNo > duNoHienTai)
                {
                    TempData["ErrorMessage"] = $"Số tiền thu ({SoTienCongNo:N0} đ) không được vượt quá dư nợ hiện tại ({duNoHienTai:N0} đ) của '{dt.TenDoiTac}'!";
                    return RedirectToPage();
                }

                decimal soDuMoi = Math.Max(0m, duNoHienTai - SoTienCongNo);
                dt.SoDuCongNo = soDuMoi;

                string phuongThuc = string.IsNullOrWhiteSpace(PhuongThucCongNo) ? "Chuyển khoản" : PhuongThucCongNo.Trim();
                string maChungTu = string.IsNullOrWhiteSpace(MaChungTuCongNo)
                    ? BaoMatHelper.SinhMaNgauNhien("B2B")
                    : MaChungTuCongNo.Trim();
                DateTime now = DateTime.Now;

                _context.GIAO_DICH_CONG_NO_B2B.Add(new GIAO_DICH_CONG_NO_B2B
                {
                    MaGiaoDich = BaoMatHelper.SinhMaNgauNhien("CN"),
                    DOI_TACMaDoiTac = dt.MaDoiTac,
                    DAT_PHONGMaDatPhong = string.IsNullOrWhiteSpace(MaDatPhongCongNo) ? null : MaDatPhongCongNo.Trim(),
                    LoaiGiaoDich = "Thu hồi công nợ",
                    SoTien = SoTienCongNo,
                    SoDuSauGiaoDich = soDuMoi,
                    PhuongThuc = phuongThuc,
                    MaChungTu = maChungTu,
                    GhiChu = GhiChuCongNo?.Trim(),
                    NguoiThucHien = User.Identity?.Name ?? "Kế toán/Sales",
                    ThoiGianGiaoDich = now
                });

                // Đồng bộ dòng tiền thực thu vào sổ cái THANH_TOAN phục vụ Kế toán đối soát
                _context.THANH_TOAN.Add(new THANH_TOAN
                {
                    MaThanhToan = BaoMatHelper.SinhMaNgauNhien("TT"),
                    SoTien = SoTienCongNo,
                    PhuongThucThanhToan = $"{phuongThuc} (Thu nợ B2B - {dt.MaDoiTac})",
                    MaGiaoDichNgoai = maChungTu,
                    ThoiGianGiaoDich = now,
                    TrangThaiGiaoDich = "Thành công"
                });

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Nhân viên",
                    HanhDong = "Thu hồi công nợ B2B",
                    ChiTiet = $"Thu hồi {SoTienCongNo:N0} đ từ {dt.TenDoiTac} ({dt.MaDoiTac}) - CT: {maChungTu}. Dư nợ còn lại: {soDuMoi:N0} đ",
                    ThoiGian = now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"Đã thu hồi {SoTienCongNo:N0} đ công nợ của '{dt.TenDoiTac}' (Chứng từ: {maChungTu}). Dư nợ còn lại: {soDuMoi:N0} đ!";
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi thu hồi công nợ B2B cho {MaDT}", MaDoiTacCongNo);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi thu hồi công nợ B2B.";
            }

            return RedirectToPage();
        }
    }
}
