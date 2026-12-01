using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HotelManager.Pages.QuanLySales
{
    public class DatPhongDoanB2BModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DatPhongDoanB2BModel> _logger;

        public DatPhongDoanB2BModel(ApplicationDbContext context, ILogger<DatPhongDoanB2BModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Bộ lọc ngày lưu trú (GET + POST)
        [BindProperty(SupportsGet = true)]
        public DateTime? NgayNhan { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? NgayTra { get; set; }

        // Dữ liệu hiển thị trên giao diện
        public List<DOI_TAC> DanhSachDoiTac { get; set; } = new();
        public List<PHONG> DanhSachPhongTrong { get; set; } = new();
        public List<KHUYEN_MAI> DanhSachVoucherPhong { get; set; } = new();
        public List<BookingDoanItem> DanhSachBookingGanDay { get; set; } = new();
        public int SoDem { get; set; } = 1;
        public int TongSoPhongHeThong { get; set; }

        // Dữ liệu biểu mẫu đặt phòng khách đoàn
        [BindProperty]
        public string? MaDoiTacChon { get; set; }

        [BindProperty]
        public List<string> DanhSachMaPhongChon { get; set; } = new();

        [BindProperty]
        public string HoTenTruongDoan { get; set; } = string.Empty;

        [BindProperty]
        public string SoCCCDTruongDoan { get; set; } = string.Empty;

        [BindProperty]
        public string SDTTruongDoan { get; set; } = string.Empty;

        [BindProperty]
        public string? EmailTruongDoan { get; set; }

        [BindProperty]
        public int SoLuongKhach { get; set; } = 2;

        [BindProperty]
        public decimal TienCoc { get; set; } = 0m;

        [BindProperty]
        public string? MaVoucher { get; set; }

        [BindProperty]
        public bool GhiNoDoiTac { get; set; } = false;

        [BindProperty]
        public string? GhiChu { get; set; }

        public class BookingDoanItem
        {
            public string MaDatPhong { get; set; } = string.Empty;
            public string TenDoiTac { get; set; } = string.Empty;
            public string TenTruongDoan { get; set; } = string.Empty;
            public string DanhSachPhong { get; set; } = string.Empty;
            public int SoPhong { get; set; }
            public DateTime? NgayNhan { get; set; }
            public DateTime? NgayTra { get; set; }
            public int SoKhach { get; set; }
            public decimal TongGiaTri { get; set; }
            public decimal TienCoc { get; set; }
            public string TrangThai { get; set; } = string.Empty;
            public string? GhiChu { get; set; }
        }

        public async Task OnGetAsync()
        {
            ChuanHoaNgayMacDinh();
            await TaiDuLieuTrangAsync();
        }

        public async Task<IActionResult> OnPostDatPhongDoanAsync()
        {
            ChuanHoaNgayMacDinh();

            DateTime requestedIn = NgayNhan!.Value.Date.AddHours(14);
            DateTime requestedOut = NgayTra!.Value.Date.AddHours(12);

            // 1. Kiểm tra dữ liệu đầu vào cơ bản
            if (requestedIn.Date < DateTime.Today)
            {
                TempData["ErrorMessage"] = "Ngày nhận phòng không được nằm trong quá khứ.";
                await TaiDuLieuTrangAsync();
                return Page();
            }

            if (requestedOut.Date <= requestedIn.Date)
            {
                TempData["ErrorMessage"] = "Ngày trả phòng phải sau ngày nhận phòng ít nhất 1 đêm.";
                await TaiDuLieuTrangAsync();
                return Page();
            }

            if (string.IsNullOrWhiteSpace(MaDoiTacChon))
            {
                TempData["ErrorMessage"] = "Vui lòng chọn Đối tác B2B / Doanh nghiệp đại diện đặt đoàn.";
                await TaiDuLieuTrangAsync();
                return Page();
            }

            var maPhongSach = (DanhSachMaPhongChon ?? new List<string>())
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Select(m => m.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (!maPhongSach.Any())
            {
                TempData["ErrorMessage"] = "Vui lòng tích chọn ít nhất 1 phòng trống cho đoàn.";
                await TaiDuLieuTrangAsync();
                return Page();
            }

            if (string.IsNullOrWhiteSpace(HoTenTruongDoan) ||
                string.IsNullOrWhiteSpace(SoCCCDTruongDoan) ||
                string.IsNullOrWhiteSpace(SDTTruongDoan))
            {
                TempData["ErrorMessage"] = "Vui lòng điền đầy đủ Họ tên, Số CCCD/Hộ chiếu và SĐT của Trưởng đoàn.";
                await TaiDuLieuTrangAsync();
                return Page();
            }

            if (TienCoc < 0m) TienCoc = 0m;
            if (SoLuongKhach < 1) SoLuongKhach = maPhongSach.Count;

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // 2. Xác thực Đối tác B2B
                var doiTac = await _context.DOI_TAC.FirstOrDefaultAsync(d => d.MaDoiTac == MaDoiTacChon);
                if (doiTac == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy đối tác B2B đã chọn trong hệ thống.";
                    await TaiDuLieuTrangAsync();
                    return Page();
                }

                // 3. Tải các phòng được chọn và kiểm tra bảo trì / trùng lịch nguyên tử trong Transaction
                var cacPhongChon = await _context.PHONG
                    .Where(p => maPhongSach.Contains(p.MaPhong))
                    .OrderBy(p => p.SoPhong)
                    .ToListAsync();

                if (cacPhongChon.Count != maPhongSach.Count)
                {
                    TempData["ErrorMessage"] = "Một số phòng đã chọn không còn tồn tại trong hệ thống.";
                    await TaiDuLieuTrangAsync();
                    return Page();
                }

                var maTrangThaiBaoTri = await _context.TRANG_THAI_PHONG.AsNoTracking()
                    .Where(t => t.TrangThaiPhong == "Bảo trì")
                    .Select(t => t.MaTrangThai)
                    .ToListAsync();

                var phongBaoTri = cacPhongChon
                    .Where(p => p.MaTrangThai == "TT04" || (!string.IsNullOrEmpty(p.MaTrangThai) && maTrangThaiBaoTri.Contains(p.MaTrangThai)))
                    .Select(p => p.SoPhong ?? p.MaPhong)
                    .ToList();

                if (phongBaoTri.Any())
                {
                    TempData["ErrorMessage"] = $"Phòng {string.Join(", ", phongBaoTri)} đang ở trạng thái Bảo trì, không thể đặt.";
                    await TaiDuLieuTrangAsync();
                    return Page();
                }

                var phongBiTrungLich = await (from dp in _context.DAT_PHONG
                                              join ct in _context.CHI_TIET_DAT_PHONG on dp.MaDatPhong equals ct.DAT_PHONGMaDatPhong
                                              join p in _context.PHONG on ct.PHONGMaPhong equals p.MaPhong
                                              where ct.PHONGMaPhong != null && maPhongSach.Contains(ct.PHONGMaPhong)
                                                 && !HangSoHeThong.TrangThaiDaKetThuc.Contains(dp.TrangThaiDatPhong ?? "")
                                                 && dp.NgayNhan < requestedOut
                                                 && dp.NgayTra > requestedIn
                                              select p.SoPhong ?? p.MaPhong)
                                              .Distinct()
                                              .ToListAsync();

                if (phongBiTrungLich.Any())
                {
                    TempData["ErrorMessage"] = $"Rất tiếc! Phòng {string.Join(", ", phongBiTrungLich)} vừa có đơn đặt trùng lịch trong giai đoạn {requestedIn:dd/MM} – {requestedOut:dd/MM}. Vui lòng bỏ chọn hoặc đổi ngày.";
                    await TaiDuLieuTrangAsync();
                    return Page();
                }

                int tongSucChua = cacPhongChon.Sum(p => Math.Max(1, p.SucChuaToiDa ?? 2));
                if (SoLuongKhach > tongSucChua)
                {
                    TempData["ErrorMessage"] = $"Tổng số khách ({SoLuongKhach}) vượt quá sức chứa tối đa của {cacPhongChon.Count} phòng đã chọn ({tongSucChua} khách). Vui lòng chọn thêm phòng!";
                    await TaiDuLieuTrangAsync();
                    return Page();
                }

                // 4. Kiểm tra / tạo hồ sơ KHACH_HANG cho Trưởng đoàn (chặn Blacklist)
                string hoTenChuan = HoTenTruongDoan.Trim();
                string cccdChuan = SoCCCDTruongDoan.Trim();
                string sdtChuan = SDTTruongDoan.Trim();
                string emailChuan = (EmailTruongDoan ?? string.Empty).Trim();

                var khachHang = await _context.KHACH_HANG
                    .FirstOrDefaultAsync(k => k.SoCCCD == cccdChuan || k.SDT == sdtChuan);

                string maKhachChot;
                if (khachHang != null)
                {
                    if (khachHang.Blacklist == "Có" || khachHang.Blacklist == "True")
                    {
                        TempData["ErrorMessage"] = $"Cảnh báo an ninh: Trưởng đoàn {khachHang.HoTen} (CCCD: {cccdChuan}) đang nằm trong danh sách hạn chế (Blacklist)!";
                        await TaiDuLieuTrangAsync();
                        return Page();
                    }

                    maKhachChot = khachHang.MaKH;
                    khachHang.HoTen = hoTenChuan;
                    khachHang.SoCCCD = cccdChuan;
                    khachHang.SDT = sdtChuan;
                    if (!string.IsNullOrWhiteSpace(emailChuan)) khachHang.Email = emailChuan;
                }
                else
                {
                    maKhachChot = BaoMatHelper.SinhMaNgauNhien("KH");
                    _context.KHACH_HANG.Add(new KHACH_HANG
                    {
                        MaKH = maKhachChot,
                        HoTen = hoTenChuan,
                        SoCCCD = cccdChuan,
                        SDT = sdtChuan,
                        Email = emailChuan,
                        HangThanhVien = "Thành viên mới",
                        DiemThuong = 0,
                        Blacklist = "Không"
                    });
                }

                // 5. Tính giá phòng & xác thực Voucher (nếu Sales nhập mã khuyến mãi)
                int soDem = Math.Max(1, (requestedOut.Date - requestedIn.Date).Days);
                decimal tongTienGoc = cacPhongChon.Sum(p => (p.GiaTheoNgay ?? 0m) * soDem);
                decimal tienGiamVoucher = 0m;
                string ghiChuVoucher = string.Empty;

                if (!string.IsNullOrWhiteSpace(MaVoucher))
                {
                    string codeChuan = MaVoucher.Trim().ToUpperInvariant();
                    var km = await _context.KHUYEN_MAI.FirstOrDefaultAsync(k => k.MaCode == codeChuan);
                    if (km == null)
                    {
                        TempData["ErrorMessage"] = $"Mã Voucher '{codeChuan}' không tồn tại trong hệ thống khuyến mãi!";
                        await TaiDuLieuTrangAsync();
                        return Page();
                    }

                    var (hopLe, loi) = km.KiemTraHopLe("Phòng", tongTienGoc, DateTime.Now);
                    if (!hopLe)
                    {
                        TempData["ErrorMessage"] = loi;
                        await TaiDuLieuTrangAsync();
                        return Page();
                    }

                    tienGiamVoucher = km.TinhSoTienGiam(tongTienGoc);
                    km.DaSuDung += 1;
                    ghiChuVoucher = $"[Voucher {km.MaCode}: -{tienGiamVoucher:N0}đ]";
                }

                decimal tongSauVoucher = Math.Max(0m, tongTienGoc - tienGiamVoucher);
                decimal tyLeGiuLai = tongTienGoc > 0 ? (tongSauVoucher / tongTienGoc) : 1m;

                // Chuẩn hóa % chiết khấu/hoa hồng đối tác B2B (khớp công thức BaoCaoSalesB2B)
                decimal tyLeChietKhauB2B = LayTyLeChietKhauPhanTram(doiTac.ChietKhau);
                decimal tienHoaHongB2B = Math.Round(tongSauVoucher * (tyLeChietKhauB2B / 100m), 0);
                decimal soTienPhaiThuB2B = Math.Max(0m, tongSauVoucher - tienHoaHongB2B - TienCoc);

                // 6. Nếu chọn Ghi nợ Đối tác B2B -> Kiểm tra Hạn mức công nợ nghiêm ngặt
                if (GhiNoDoiTac && soTienPhaiThuB2B > 0m)
                {
                    decimal duNoHienTai = doiTac.SoDuCongNo ?? 0m;
                    decimal hanMuc = doiTac.HanMucCongNo ?? 0m;
                    if (hanMuc > 0m && duNoHienTai + soTienPhaiThuB2B > hanMuc)
                    {
                        TempData["ErrorMessage"] = $"Không thể ghi công nợ cho '{doiTac.TenDoiTac}': Dư nợ sau khi ghi (+{soTienPhaiThuB2B:N0}đ = {(duNoHienTai + soTienPhaiThuB2B):N0}đ) vượt quá hạn mức tín dụng ({hanMuc:N0}đ)! Hãy thu thêm tiền cọc hoặc bỏ chọn ghi nợ.";
                        await TaiDuLieuTrangAsync();
                        return Page();
                    }
                }

                // 7. Tạo đơn DAT_PHONG (1 đơn đại diện đoàn) + nhiều CHI_TIET_DAT_PHONG (mỗi phòng 1 dòng)
                string maDatPhong = BaoMatHelper.SinhMaNgauNhien("DP");
                var ghiChuParts = new List<string> { $"[Đoàn B2B: {doiTac.TenDoiTac} - {cacPhongChon.Count} phòng]" };
                if (!string.IsNullOrWhiteSpace(ghiChuVoucher)) ghiChuParts.Add(ghiChuVoucher);
                if (GhiNoDoiTac && soTienPhaiThuB2B > 0m) ghiChuParts.Add($"[Ghi nợ B2B: {soTienPhaiThuB2B:N0}đ]");
                if (!string.IsNullOrWhiteSpace(GhiChu)) ghiChuParts.Add(GhiChu.Trim());

                string ghiChuTongHop = string.Join(" ", ghiChuParts);
                if (ghiChuTongHop.Length > 255) ghiChuTongHop = ghiChuTongHop.Substring(0, 255);

                var datPhong = new DAT_PHONG
                {
                    MaDatPhong = maDatPhong,
                    KHACH_HANGMaKH = maKhachChot,
                    DOI_TACMaDoiTac = doiTac.MaDoiTac,
                    NgayDat = DateTime.Now,
                    NgayNhan = requestedIn,
                    NgayTra = requestedOut,
                    SoLuongKhach = SoLuongKhach,
                    TienCoc = TienCoc,
                    TrangThaiDatPhong = HangSoHeThong.DatPhongDaXacNhan,
                    KenhDatPhong = "Sales B2B",
                    GhiChu = ghiChuTongHop
                };
                _context.DAT_PHONG.Add(datPhong);

                foreach (var phong in cacPhongChon)
                {
                    decimal donGiaLuu = Math.Round((phong.GiaTheoNgay ?? 0m) * tyLeGiuLai, 0);
                    _context.CHI_TIET_DAT_PHONG.Add(new CHI_TIET_DAT_PHONG
                    {
                        MaChiTietDatPhong = BaoMatHelper.SinhMaNgauNhien("CT"),
                        DAT_PHONGMaDatPhong = maDatPhong,
                        PHONGMaPhong = phong.MaPhong,
                        DonGia = donGiaLuu,
                        SoNgayO = soDem
                    });
                }

                // 8. Ghi sổ Công nợ B2B nếu Sales chọn ghi nợ hợp đồng
                string nguoiThucHien = User.Identity?.Name ?? "Sales";
                if (GhiNoDoiTac && soTienPhaiThuB2B > 0m)
                {
                    decimal soDuMoi = (doiTac.SoDuCongNo ?? 0m) + soTienPhaiThuB2B;
                    doiTac.SoDuCongNo = soDuMoi;

                    _context.GIAO_DICH_CONG_NO_B2B.Add(new GIAO_DICH_CONG_NO_B2B
                    {
                        MaGiaoDich = BaoMatHelper.SinhMaNgauNhien("CN"),
                        DOI_TACMaDoiTac = doiTac.MaDoiTac,
                        DAT_PHONGMaDatPhong = maDatPhong,
                        LoaiGiaoDich = "Ghi nợ",
                        SoTien = soTienPhaiThuB2B,
                        SoDuSauGiaoDich = soDuMoi,
                        PhuongThuc = "Đặt phòng Đoàn B2B",
                        MaChungTu = maDatPhong,
                        GhiChu = $"Đặt đoàn {cacPhongChon.Count} phòng ({string.Join(", ", cacPhongChon.Select(p => p.SoPhong))}) · {soDem} đêm",
                        NguoiThucHien = nguoiThucHien,
                        ThoiGianGiaoDich = DateTime.Now
                    });
                }

                // 9. Ghi Nhật ký kiểm toán hệ thống
                string dsSoPhong = string.Join(", ", cacPhongChon.Select(p => p.SoPhong ?? p.MaPhong));
                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                    TenDangNhap = nguoiThucHien,
                    HanhDong = "Đặt phòng Khách đoàn B2B",
                    ChiTiet = $"Tạo đơn {maDatPhong} cho {doiTac.TenDoiTac} ({cacPhongChon.Count} phòng: {dsSoPhong}, {soDem} đêm). Giá trị sau ưu đãi: {tongSauVoucher:N0}đ{(GhiNoDoiTac && soTienPhaiThuB2B > 0 ? $" · Đã ghi nợ B2B {soTienPhaiThuB2B:N0}đ" : "")}.",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = $"Đã chốt thành công đơn Khách đoàn {maDatPhong} cho đối tác '{doiTac.TenDoiTac}' gồm {cacPhongChon.Count} phòng ({dsSoPhong}) — {soDem} đêm!{(GhiNoDoiTac && soTienPhaiThuB2B > 0 ? $" Đã ghi nhận công nợ B2B +{soTienPhaiThuB2B:N0} VNĐ." : "")}";
                return RedirectToPage(new { NgayNhan = NgayNhan.Value.ToString("yyyy-MM-dd"), NgayTra = NgayTra.Value.ToString("yyyy-MM-dd") });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi tạo booking Khách đoàn B2B");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi xử lý đặt phòng đoàn: " + ex.Message;
                await TaiDuLieuTrangAsync();
                return Page();
            }
        }

        public static decimal LayTyLeChietKhauPhanTram(double? chietKhau)
        {
            if (!chietKhau.HasValue || chietKhau.Value <= 0) return 0m;
            return chietKhau.Value < 1
                ? Math.Round((decimal)(chietKhau.Value * 100), 2)
                : Math.Round((decimal)chietKhau.Value, 2);
        }

        private void ChuanHoaNgayMacDinh()
        {
            if (!NgayNhan.HasValue || NgayNhan.Value.Date < DateTime.Today)
                NgayNhan = DateTime.Today.AddDays(1);

            if (!NgayTra.HasValue || NgayTra.Value.Date <= NgayNhan.Value.Date)
                NgayTra = NgayNhan.Value.Date.AddDays(1);

            SoDem = Math.Max(1, (NgayTra.Value.Date - NgayNhan.Value.Date).Days);
        }

        private async Task TaiDuLieuTrangAsync()
        {
            DateTime requestedIn = NgayNhan!.Value.Date.AddHours(14);
            DateTime requestedOut = NgayTra!.Value.Date.AddHours(12);

            DanhSachDoiTac = await _context.DOI_TAC.AsNoTracking()
                .OrderBy(d => d.TenDoiTac)
                .ToListAsync();

            var tatCaPhong = await _context.PHONG.AsNoTracking()
                .OrderBy(p => p.SoPhong)
                .ToListAsync();
            TongSoPhongHeThong = tatCaPhong.Count;

            var maTrangThaiBaoTri = await _context.TRANG_THAI_PHONG.AsNoTracking()
                .Where(t => t.TrangThaiPhong == "Bảo trì")
                .Select(t => t.MaTrangThai)
                .ToListAsync();

            var maPhongDaDat = await (from dp in _context.DAT_PHONG.AsNoTracking()
                                      join ct in _context.CHI_TIET_DAT_PHONG.AsNoTracking() on dp.MaDatPhong equals ct.DAT_PHONGMaDatPhong
                                      where !HangSoHeThong.TrangThaiDaKetThuc.Contains(dp.TrangThaiDatPhong ?? "")
                                         && dp.NgayNhan < requestedOut
                                         && dp.NgayTra > requestedIn
                                      select ct.PHONGMaPhong)
                                      .Distinct()
                                      .ToListAsync();

            DanhSachPhongTrong = tatCaPhong
                .Where(p => p.MaTrangThai != "TT04"
                         && (string.IsNullOrEmpty(p.MaTrangThai) || !maTrangThaiBaoTri.Contains(p.MaTrangThai))
                         && !maPhongDaDat.Contains(p.MaPhong))
                .ToList();

            // Tải các mã Voucher phòng còn hiệu lực để Sales gợi ý / áp dụng nhanh
            DateTime today = DateTime.Today;
            var allVouchers = await _context.KHUYEN_MAI.AsNoTracking()
                .Where(k => k.TrangThai == "Hoạt động"
                         && k.NgayBatDau <= today
                         && k.NgayKetThuc >= today
                         && (k.PhamViApDung == "Tất cả" || k.PhamViApDung == "Phòng"))
                .OrderByDescending(k => k.ThoiGianTao)
                .ToListAsync();
            DanhSachVoucherPhong = allVouchers
                .Where(k => !k.SoLuongToiDa.HasValue || k.SoLuongToiDa.Value <= 0 || k.DaSuDung < k.SoLuongToiDa.Value)
                .ToList();

            // Tải 15 đơn Đặt phòng Khách đoàn / B2B gần nhất
            var dsDpB2B = await _context.DAT_PHONG.AsNoTracking()
                .Where(dp => !string.IsNullOrEmpty(dp.DOI_TACMaDoiTac) || dp.KenhDatPhong == "Sales B2B")
                .OrderByDescending(dp => dp.NgayDat)
                .Take(15)
                .ToListAsync();

            if (dsDpB2B.Any())
            {
                var maDps = dsDpB2B.Select(d => d.MaDatPhong).ToList();
                var chiTiets = await _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                    .Where(c => c.DAT_PHONGMaDatPhong != null && maDps.Contains(c.DAT_PHONGMaDatPhong))
                    .ToListAsync();
                var phongMap = tatCaPhong.ToDictionary(p => p.MaPhong);
                var doiTacMap = DanhSachDoiTac.ToDictionary(d => d.MaDoiTac);
                var maKhs = dsDpB2B.Where(d => !string.IsNullOrEmpty(d.KHACH_HANGMaKH)).Select(d => d.KHACH_HANGMaKH!).Distinct().ToList();
                var khMap = await _context.KHACH_HANG.AsNoTracking()
                    .Where(k => maKhs.Contains(k.MaKH))
                    .ToDictionaryAsync(k => k.MaKH);

                DanhSachBookingGanDay = dsDpB2B.Select(dp =>
                {
                    var cts = chiTiets.Where(c => c.DAT_PHONGMaDatPhong == dp.MaDatPhong).ToList();
                    var soPhongs = cts.Select(c => phongMap.TryGetValue(c.PHONGMaPhong, out var p) ? (p.SoPhong ?? p.MaPhong) : c.PHONGMaPhong).ToList();
                    decimal tongGiaTri = cts.Sum(c => (c.DonGia ?? 0m) * Math.Max(1, c.SoNgayO));

                    string tenDt = (!string.IsNullOrEmpty(dp.DOI_TACMaDoiTac) && doiTacMap.TryGetValue(dp.DOI_TACMaDoiTac, out var dt))
                        ? (dt.TenDoiTac ?? dt.MaDoiTac)
                        : (dp.KenhDatPhong ?? "Sales B2B");

                    string tenKh = (!string.IsNullOrEmpty(dp.KHACH_HANGMaKH) && khMap.TryGetValue(dp.KHACH_HANGMaKH, out var kh))
                        ? (kh.HoTen ?? kh.MaKH)
                        : "Khách đoàn";

                    return new BookingDoanItem
                    {
                        MaDatPhong = dp.MaDatPhong,
                        TenDoiTac = tenDt,
                        TenTruongDoan = tenKh,
                        DanhSachPhong = soPhongs.Any() ? string.Join(", ", soPhongs) : "—",
                        SoPhong = soPhongs.Count,
                        NgayNhan = dp.NgayNhan,
                        NgayTra = dp.NgayTra,
                        SoKhach = dp.SoLuongKhach ?? 1,
                        TongGiaTri = tongGiaTri,
                        TienCoc = dp.TienCoc ?? 0m,
                        TrangThai = dp.TrangThaiDatPhong ?? "Đã xác nhận",
                        GhiChu = dp.GhiChu
                    };
                }).ToList();
            }
        }
    }
}
