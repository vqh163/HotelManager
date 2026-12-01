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
    [Authorize]
    public class LichSuDatPhongModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<LichSuDatPhongModel> _logger;

        public LichSuDatPhongModel(ApplicationDbContext context, ILogger<LichSuDatPhongModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        public class ThongTinLichSu
        {
            public DAT_PHONG DatPhong { get; set; } = default!;
            public CHI_TIET_DAT_PHONG ChiTiet { get; set; } = default!;
            public PHONG Phong { get; set; } = default!;
        }

        public class PhongNangHangOption
        {
            public string MaPhong { get; set; } = "";
            public string SoPhong { get; set; } = "";
            public string LoaiPhong { get; set; } = "";
            public int SucChua { get; set; }
            public decimal GiaTheoNgay { get; set; }
            public decimal ChenhLechMoiDem { get; set; }
        }

        public List<ThongTinLichSu> DanhSachSapToi { get; set; } = new List<ThongTinLichSu>();
        public List<ThongTinLichSu> DanhSachDaHoanTat { get; set; } = new List<ThongTinLichSu>();
        public Dictionary<string, List<PhongNangHangOption>> PhongNangHangTheoChiTiet { get; set; } = new();

        [TempData]
        public string? ThongBao { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (User.Identity == null || !User.Identity.IsAuthenticated) return RedirectToPage("/Auth/DangNhap");

            try
            {
                var tenDangNhap = User.Identity.Name;
                var taiKhoan = await _context.TAI_KHOAN.AsNoTracking().FirstOrDefaultAsync(t => t.TenDangNhap == tenDangNhap);

                if (taiKhoan != null && !string.IsNullOrEmpty(taiKhoan.KHACH_HANGMaKH))
                {
                    var query = from dp in _context.DAT_PHONG
                                join ct in _context.CHI_TIET_DAT_PHONG on dp.MaDatPhong equals ct.DAT_PHONGMaDatPhong
                                join p in _context.PHONG on ct.PHONGMaPhong equals p.MaPhong
                                where dp.KHACH_HANGMaKH == taiKhoan.KHACH_HANGMaKH
                                orderby dp.NgayNhan descending
                                select new ThongTinLichSu { DatPhong = dp, ChiTiet = ct, Phong = p };

                    var tatCaLichSu = await query.AsNoTracking().ToListAsync();

                    // Bao gồm cả đơn chờ nhận phòng và đang lưu trú (DANG_O)
                    DanhSachSapToi = tatCaLichSu.Where(x =>
                        HangSoHeThong.TrangThaiChoCheckIn.Contains(x.DatPhong.TrangThaiDatPhong ?? "")
                        || string.Equals(x.DatPhong.TrangThaiDatPhong, HangSoHeThong.DatPhongDangO, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(x.DatPhong.TrangThaiDatPhong, "Đang ở", StringComparison.OrdinalIgnoreCase)).ToList();

                    var idSapToi = DanhSachSapToi.Select(x => x.ChiTiet.MaChiTietDatPhong).ToHashSet();
                    DanhSachDaHoanTat = tatCaLichSu.Where(x => !idSapToi.Contains(x.ChiTiet.MaChiTietDatPhong)).ToList();

                    // Tải sẵn danh sách phòng hạng cao hơn còn trống cho các đơn chờ check-in (UC_03 Nâng hạng phòng)
                    var donCoTheNangHang = DanhSachSapToi
                        .Where(x => HangSoHeThong.TrangThaiChoCheckIn.Contains(x.DatPhong.TrangThaiDatPhong ?? "")
                                 && x.DatPhong.NgayNhan.HasValue && x.DatPhong.NgayTra.HasValue)
                        .ToList();

                    if (donCoTheNangHang.Any())
                    {
                        var tatCaPhong = await _context.PHONG.AsNoTracking().ToListAsync();
                        var trangThaiBaoTriIds = await _context.TRANG_THAI_PHONG.AsNoTracking()
                            .Where(t => t.MaTrangThai == "TT04" || (t.TrangThaiPhong != null && t.TrangThaiPhong.Contains("Bảo trì")))
                            .Select(t => t.MaTrangThai)
                            .ToListAsync();
                        var setBaoTri = trangThaiBaoTriIds.ToHashSet(StringComparer.OrdinalIgnoreCase);

                        var minNhan = donCoTheNangHang.Min(x => x.DatPhong.NgayNhan!.Value);
                        var maxTra = donCoTheNangHang.Max(x => x.DatPhong.NgayTra!.Value);

                        var lichDangGiu = await (from ct in _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                                                 join dp in _context.DAT_PHONG.AsNoTracking() on ct.DAT_PHONGMaDatPhong equals dp.MaDatPhong
                                                 where dp.NgayNhan < maxTra && dp.NgayTra > minNhan
                                                    && !HangSoHeThong.TrangThaiDaKetThuc.Contains(dp.TrangThaiDatPhong ?? "")
                                                 select new { dp.MaDatPhong, ct.PHONGMaPhong, dp.NgayNhan, dp.NgayTra })
                                                .ToListAsync();

                        foreach (var item in donCoTheNangHang)
                        {
                            decimal giaHienTai = item.ChiTiet.DonGia ?? item.Phong.GiaTheoNgay ?? 0m;
                            var phongTrungLich = lichDangGiu
                                .Where(x => x.MaDatPhong != item.DatPhong.MaDatPhong
                                         && x.NgayNhan < item.DatPhong.NgayTra
                                         && x.NgayTra > item.DatPhong.NgayNhan
                                         && !string.IsNullOrEmpty(x.PHONGMaPhong))
                                .Select(x => x.PHONGMaPhong!)
                                .ToHashSet(StringComparer.OrdinalIgnoreCase);

                            var luaChon = tatCaPhong
                                .Where(p => p.MaPhong != item.Phong.MaPhong
                                         && (p.GiaTheoNgay ?? 0m) > giaHienTai
                                         && !setBaoTri.Contains(p.MaTrangThai ?? "")
                                         && !phongTrungLich.Contains(p.MaPhong))
                                .OrderBy(p => p.GiaTheoNgay)
                                .ThenBy(p => p.SoPhong)
                                .Select(p => new PhongNangHangOption
                                {
                                    MaPhong = p.MaPhong,
                                    SoPhong = p.SoPhong ?? p.MaPhong,
                                    LoaiPhong = p.LoaiPhong ?? "Phòng cao cấp",
                                    SucChua = p.SucChuaToiDa ?? 2,
                                    GiaTheoNgay = p.GiaTheoNgay ?? 0m,
                                    ChenhLechMoiDem = (p.GiaTheoNgay ?? 0m) - giaHienTai
                                })
                                .ToList();

                            PhongNangHangTheoChiTiet[item.ChiTiet.MaChiTietDatPhong] = luaChon;
                        }
                    }
                }
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tải lịch sử đặt phòng.");
                ThongBao = "❌ Đã xảy ra lỗi hệ thống khi tải lịch sử đặt phòng.";
                return Page();
            }
        }

        // UC_03: Xử lý Nâng hạng phòng thật (kiểm tra chống IDOR, chống trùng lịch, cập nhật đơn giá trong Transaction)
        public async Task<IActionResult> OnPostNangHangPhongAsync(string maDatPhong, string maChiTietDatPhong, string maPhongMoi)
        {
            if (User.Identity == null || !User.Identity.IsAuthenticated)
                return RedirectToPage("/Auth/DangNhap");

            if (string.IsNullOrWhiteSpace(maDatPhong) || string.IsNullOrWhiteSpace(maPhongMoi))
            {
                ThongBao = "❌ Vui lòng chọn phòng muốn nâng hạng!";
                return RedirectToPage();
            }

            try
            {
                var taiKhoan = await _context.TAI_KHOAN.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.TenDangNhap == User.Identity.Name);

                var datPhong = await _context.DAT_PHONG.FirstOrDefaultAsync(d => d.MaDatPhong == maDatPhong);
                if (datPhong == null || !datPhong.NgayNhan.HasValue || !datPhong.NgayTra.HasValue)
                {
                    ThongBao = "❌ Không tìm thấy đơn đặt phòng hợp lệ!";
                    return RedirectToPage();
                }

                // 1. Chống IDOR: Chỉ chủ sở hữu đơn đặt phòng mới được nâng hạng
                if (taiKhoan == null || string.IsNullOrEmpty(taiKhoan.KHACH_HANGMaKH) || datPhong.KHACH_HANGMaKH != taiKhoan.KHACH_HANGMaKH)
                {
                    return Forbid();
                }

                // 2. Chỉ cho phép nâng hạng khi đơn đang chờ nhận phòng
                if (!HangSoHeThong.TrangThaiChoCheckIn.Contains(datPhong.TrangThaiDatPhong ?? ""))
                {
                    ThongBao = $"❌ Không thể nâng hạng đơn đặt phòng đang ở trạng thái '{datPhong.TrangThaiDatPhong}'!";
                    return RedirectToPage();
                }

                var chiTiet = !string.IsNullOrWhiteSpace(maChiTietDatPhong)
                    ? await _context.CHI_TIET_DAT_PHONG.FirstOrDefaultAsync(c => c.MaChiTietDatPhong == maChiTietDatPhong && c.DAT_PHONGMaDatPhong == maDatPhong)
                    : await _context.CHI_TIET_DAT_PHONG.FirstOrDefaultAsync(c => c.DAT_PHONGMaDatPhong == maDatPhong);

                if (chiTiet == null)
                {
                    ThongBao = "❌ Không tìm thấy chi tiết phòng để nâng hạng!";
                    return RedirectToPage();
                }

                var phongCu = await _context.PHONG.AsNoTracking().FirstOrDefaultAsync(p => p.MaPhong == chiTiet.PHONGMaPhong);
                var phongMoi = await _context.PHONG.AsNoTracking().FirstOrDefaultAsync(p => p.MaPhong == maPhongMoi);
                if (phongMoi == null)
                {
                    ThongBao = "❌ Phòng nâng hạng không tồn tại trong hệ thống!";
                    return RedirectToPage();
                }

                decimal giaCu = chiTiet.DonGia ?? phongCu?.GiaTheoNgay ?? 0m;
                decimal giaMoi = phongMoi.GiaTheoNgay ?? 0m;
                if (giaMoi <= giaCu)
                {
                    ThongBao = "❌ Phòng được chọn không thuộc hạng cao hơn phòng hiện tại!";
                    return RedirectToPage();
                }

                // 3. Kiểm tra phòng mới có đang bảo trì hay trùng lịch đặt không
                bool dangBaoTri = await _context.TRANG_THAI_PHONG.AsNoTracking()
                    .AnyAsync(t => t.MaTrangThai == phongMoi.MaTrangThai
                                && (t.MaTrangThai == "TT04" || (t.TrangThaiPhong != null && t.TrangThaiPhong.Contains("Bảo trì"))));
                if (dangBaoTri)
                {
                    ThongBao = $"❌ Phòng {phongMoi.SoPhong} hiện đang bảo trì, vui lòng chọn phòng khác!";
                    return RedirectToPage();
                }

                bool biTrungLich = await (from ct in _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                                          join dp in _context.DAT_PHONG.AsNoTracking() on ct.DAT_PHONGMaDatPhong equals dp.MaDatPhong
                                          where ct.PHONGMaPhong == phongMoi.MaPhong
                                             && dp.MaDatPhong != datPhong.MaDatPhong
                                             && dp.NgayNhan < datPhong.NgayTra
                                             && dp.NgayTra > datPhong.NgayNhan
                                             && !HangSoHeThong.TrangThaiDaKetThuc.Contains(dp.TrangThaiDatPhong ?? "")
                                          select ct.MaChiTietDatPhong).AnyAsync();
                if (biTrungLich)
                {
                    ThongBao = $"❌ Phòng {phongMoi.SoPhong} vừa có khách khác đặt trong khoảng thời gian này. Vui lòng chọn phòng khác!";
                    return RedirectToPage();
                }

                int soNgay = chiTiet.SoNgayO > 0
                    ? chiTiet.SoNgayO
                    : Math.Max(1, (datPhong.NgayTra.Value.Date - datPhong.NgayNhan.Value.Date).Days);
                decimal chenhLechTong = (giaMoi - giaCu) * soNgay;

                await using var transaction = await _context.Database.BeginTransactionAsync();

                chiTiet.PHONGMaPhong = phongMoi.MaPhong;
                chiTiet.DonGia = giaMoi;
                _context.CHI_TIET_DAT_PHONG.Update(chiTiet);

                string ghiChuNangHang = $"[Nâng hạng: P.{phongCu?.SoPhong ?? chiTiet.PHONGMaPhong} -> P.{phongMoi.SoPhong} (+{chenhLechTong:N0}đ/{soNgay} đêm)]";
                string ghiChuMoi = string.IsNullOrEmpty(datPhong.GhiChu) ? ghiChuNangHang : $"{datPhong.GhiChu} | {ghiChuNangHang}";
                datPhong.GhiChu = ghiChuMoi.Length > 255 ? ghiChuMoi.Substring(ghiChuMoi.Length - 255) : ghiChuMoi;
                _context.DAT_PHONG.Update(datPhong);

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "KhachHang",
                    HanhDong = "Khách hàng nâng hạng phòng",
                    ChiTiet = $"Đơn {datPhong.MaDatPhong}: Nâng hạng từ P.{phongCu?.SoPhong} ({giaCu:N0}đ) lên P.{phongMoi.SoPhong} - {phongMoi.LoaiPhong} ({giaMoi:N0}đ/đêm), chênh lệch +{chenhLechTong:N0}đ.",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                ThongBao = $"✅ Nâng hạng phòng thành công lên Phòng {phongMoi.SoPhong} ({phongMoi.LoaiPhong})! Chênh lệch dự kiến: +{chenhLechTong:N0} đ cho {soNgay} đêm (thanh toán khi Check-out).";
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi nâng hạng phòng cho đơn {MaDP}", maDatPhong);
                ThongBao = "❌ Đã xảy ra lỗi hệ thống khi xử lý nâng hạng phòng.";
                return RedirectToPage();
            }
        }

        // Hủy đơn đặt phòng: Bắt buộc kiểm tra đăng nhập, kiểm tra quyền sở hữu (chống IDOR) và trạng thái hợp lệ
        public async Task<IActionResult> OnPostHuyPhongAsync(string maDatPhong)
        {
            if (User.Identity == null || !User.Identity.IsAuthenticated)
                return RedirectToPage("/Auth/DangNhap");

            try
            {
                var taiKhoan = await _context.TAI_KHOAN.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.TenDangNhap == User.Identity.Name);

                var datPhong = await _context.DAT_PHONG.FirstOrDefaultAsync(d => d.MaDatPhong == maDatPhong);
                if (datPhong == null || !datPhong.NgayNhan.HasValue)
                {
                    ThongBao = "Không tìm thấy dữ liệu đơn đặt phòng hợp lệ!";
                    return RedirectToPage();
                }

                // 1. Chống IDOR: Chỉ chủ sở hữu đơn đặt phòng mới được phép tự hủy
                if (taiKhoan == null || string.IsNullOrEmpty(taiKhoan.KHACH_HANGMaKH) || datPhong.KHACH_HANGMaKH != taiKhoan.KHACH_HANGMaKH)
                {
                    return Forbid();
                }

                // 2. Chỉ cho phép hủy các đơn ở trạng thái chờ nhận phòng (chặn hủy đơn đang ở hoặc đã check-out)
                if (!HangSoHeThong.TrangThaiChoCheckIn.Contains(datPhong.TrangThaiDatPhong ?? ""))
                {
                    ThongBao = $"Không thể hủy đơn đặt phòng đang ở trạng thái '{datPhong.TrangThaiDatPhong}'!";
                    return RedirectToPage();
                }

                // 3. Tính số ngày còn lại và chính sách hoàn cọc
                int soNgayConLai = (datPhong.NgayNhan.Value.Date - DateTime.Now.Date).Days;
                decimal tienCoc = datPhong.TienCoc.GetValueOrDefault(0m);
                decimal tienHoan = 0m;
                string ghiChuHoanTien;

                if (soNgayConLai >= 7)
                {
                    tienHoan = tienCoc;
                    ghiChuHoanTien = $"Hoàn 100% cọc: {tienHoan:N0} đ (Hủy trước {soNgayConLai} ngày).";
                }
                else if (soNgayConLai >= 5)
                {
                    tienHoan = tienCoc * 0.5m;
                    ghiChuHoanTien = $"Hoàn 50% cọc: {tienHoan:N0} đ (Hủy trước {soNgayConLai} ngày).";
                }
                else
                {
                    ghiChuHoanTien = "Không hoàn cọc (Hủy dưới 5 ngày).";
                }

                await using var transaction = await _context.Database.BeginTransactionAsync();

                datPhong.TrangThaiDatPhong = HangSoHeThong.DatPhongDaHuy;
                if (tienHoan > 0)
                {
                    datPhong.TienCoc = Math.Max(0m, tienCoc - tienHoan);
                    _context.THANH_TOAN.Add(new THANH_TOAN
                    {
                        MaThanhToan = BaoMatHelper.SinhMaNgauNhien("TT"),
                        HOA_DONMaHoaDon = null,
                        SoTien = -tienHoan,
                        PhuongThucThanhToan = "Hoàn cọc hủy phòng",
                        MaGiaoDichNgoai = datPhong.MaDatPhong,
                        ThoiGianGiaoDich = DateTime.Now,
                        TrangThaiGiaoDich = "Đã hoàn tiền"
                    });
                }

                string ghiChuCapNhat = string.IsNullOrEmpty(datPhong.GhiChu) ? ghiChuHoanTien : $"{datPhong.GhiChu} | {ghiChuHoanTien}";
                datPhong.GhiChu = ghiChuCapNhat.Length > 255 ? ghiChuCapNhat.Substring(ghiChuCapNhat.Length - 255) : ghiChuCapNhat;
                _context.DAT_PHONG.Update(datPhong);

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "KhachHang",
                    HanhDong = "Khách hàng hủy đặt phòng",
                    ChiTiet = $"Hủy đơn {datPhong.MaDatPhong}. {ghiChuHoanTien}",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                ThongBao = "✅ Hủy phòng thành công! " + ghiChuHoanTien;
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi hủy đơn đặt phòng {MaDP}", maDatPhong);
                ThongBao = "❌ Đã xảy ra lỗi hệ thống khi hủy phòng.";
                return RedirectToPage();
            }
        }
    }
}
