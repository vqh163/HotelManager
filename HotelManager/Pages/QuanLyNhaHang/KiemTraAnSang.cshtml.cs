using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HotelManager.Pages.QuanLyNhaHang
{
    [Authorize(Policy = HangSoHeThong.PolicyNhaHang)]
    public class KiemTraAnSangModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<KiemTraAnSangModel> _logger;

        public const decimal DonGiaSuatAnSangThem = 150000m;
        public const string MaDichVuAnSangThem = "DV_ANSANG_THEM";

        public KiemTraAnSangModel(ApplicationDbContext context, ILogger<KiemTraAnSangModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        [BindProperty(SupportsGet = true)]
        public string? TuKhoa { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? NgayLoc { get; set; }

        public DateTime NgayDangXem { get; set; } = DateTime.Today;

        public List<PhongAnSangDto> DanhSachPhongLuuTru { get; set; } = new();
        public List<SUAT_AN_SANG> LichSuHomNay { get; set; } = new();

        public int TongPhongDangO { get; set; }
        public int TongSuatMienPhi { get; set; }
        public int TongSuatDaDung { get; set; }
        public int TongSuatConLai { get; set; }
        public int TongSuatTinhPhiThem { get; set; }

        public class PhongAnSangDto
        {
            public string MaDatPhong { get; set; } = string.Empty;
            public string MaPhong { get; set; } = string.Empty;
            public string SoPhong { get; set; } = string.Empty;
            public string LoaiPhong { get; set; } = string.Empty;
            public string MaKH { get; set; } = string.Empty;
            public string TenKhach { get; set; } = string.Empty;
            public string SoDienThoai { get; set; } = string.Empty;
            public string HangThanhVien { get; set; } = "Thành viên mới";
            public DateTime? NgayNhan { get; set; }
            public DateTime? NgayTra { get; set; }
            public int SoSuatToiDa { get; set; }
            public int DaDungHomNay { get; set; }
            public int ConLaiHomNay => Math.Max(0, SoSuatToiDa - DaDungHomNay);
            public int SuatThemHomNay { get; set; }
        }

        public async Task OnGetAsync()
        {
            NgayDangXem = (NgayLoc ?? DateTime.Today).Date;
            try
            {
                // 1. Tải toàn bộ phòng đang lưu trú (DANG_O)
                var dsDangO = await (from ct in _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                                     join dp in _context.DAT_PHONG.AsNoTracking() on ct.DAT_PHONGMaDatPhong equals dp.MaDatPhong
                                     join p in _context.PHONG.AsNoTracking() on ct.PHONGMaPhong equals p.MaPhong
                                     join kh in _context.KHACH_HANG.AsNoTracking() on dp.KHACH_HANGMaKH equals kh.MaKH
                                     where dp.TrangThaiDatPhong == HangSoHeThong.DatPhongDangO
                                     orderby p.SoPhong
                                     select new
                                     {
                                         dp.MaDatPhong,
                                         p.MaPhong,
                                         SoPhong = p.SoPhong ?? p.MaPhong,
                                         LoaiPhong = p.LoaiPhong ?? "Standard",
                                         p.SucChuaToiDa,
                                         dp.NgayNhan,
                                         dp.NgayTra,
                                         kh.MaKH,
                                         TenKhach = kh.HoTen ?? kh.MaKH,
                                         SoDienThoai = kh.SDT ?? string.Empty,
                                         HangThanhVien = kh.HangThanhVien ?? "Thành viên mới"
                                     }).ToListAsync();

                // Đếm số phiếu lưu trú đang ở thực tế theo từng phòng để xác định chính xác định mức suất ăn sáng
                var phieuLuuTruDangO = await _context.PHIEU_LUU_TRU.AsNoTracking()
                    .Where(pl => pl.PHONGMaPhong != null && (pl.TrangThaiLuuTru == "Đang ở" || pl.TrangThaiLuuTru == "DANG_O"))
                    .GroupBy(pl => pl.PHONGMaPhong!)
                    .Select(g => new { MaPhong = g.Key, SoKhach = g.Count() })
                    .ToDictionaryAsync(x => x.MaPhong, x => x.SoKhach);

                // Đếm số phòng thuộc cùng 1 đơn đặt phòng
                var soPhongTheoDon = dsDangO.GroupBy(x => x.MaDatPhong).ToDictionary(g => g.Key, g => g.Count());

                // 2. Tải lịch sử check-in ăn sáng trong ngày đang xem
                LichSuHomNay = await _context.SUAT_AN_SANG.AsNoTracking()
                    .Where(s => s.NgayAn.Date == NgayDangXem)
                    .OrderByDescending(s => s.ThoiGianCheckIn)
                    .ToListAsync();

                var suDungTheoPhong = LichSuHomNay
                    .GroupBy(s => new { s.DAT_PHONGMaDatPhong, s.PHONGMaPhong })
                    .ToDictionary(
                        g => (g.Key.DAT_PHONGMaDatPhong, g.Key.PHONGMaPhong),
                        g => (MienPhi: g.Sum(x => x.SoSuatSuDung), TinhPhi: g.Sum(x => x.SoSuatTinhPhiThem)));

                var allRows = new List<PhongAnSangDto>();
                foreach (var item in dsDangO.GroupBy(x => new { x.MaDatPhong, x.MaPhong }).Select(g => g.First()))
                {
                    int soKhachThucTe = phieuLuuTruDangO.TryGetValue(item.MaPhong, out int cnt) && cnt > 0
                        ? cnt
                        : (item.SucChuaToiDa ?? 2);
                    int dinhMuc = Math.Max(1, soKhachThucTe);

                    suDungTheoPhong.TryGetValue((item.MaDatPhong, item.MaPhong), out var usage);

                    allRows.Add(new PhongAnSangDto
                    {
                        MaDatPhong = item.MaDatPhong,
                        MaPhong = item.MaPhong,
                        SoPhong = item.SoPhong,
                        LoaiPhong = item.LoaiPhong,
                        MaKH = item.MaKH,
                        TenKhach = item.TenKhach,
                        SoDienThoai = item.SoDienThoai,
                        HangThanhVien = item.HangThanhVien,
                        NgayNhan = item.NgayNhan,
                        NgayTra = item.NgayTra,
                        SoSuatToiDa = dinhMuc,
                        DaDungHomNay = usage.MienPhi,
                        SuatThemHomNay = usage.TinhPhi
                    });
                }

                // Thống kê KPI tổng quan trước khi lọc từ khóa
                TongPhongDangO = allRows.Count;
                TongSuatMienPhi = allRows.Sum(x => x.SoSuatToiDa);
                TongSuatDaDung = allRows.Sum(x => x.DaDungHomNay);
                TongSuatConLai = allRows.Sum(x => x.ConLaiHomNay);
                TongSuatTinhPhiThem = allRows.Sum(x => x.SuatThemHomNay);

                if (!string.IsNullOrWhiteSpace(TuKhoa))
                {
                    string q = TuKhoa.Trim();
                    allRows = allRows.Where(x =>
                        x.SoPhong.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || x.TenKhach.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || x.SoDienThoai.Contains(q, StringComparison.OrdinalIgnoreCase)
                        || x.MaDatPhong.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                DanhSachPhongLuuTru = allRows;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tải danh sách kiểm tra suất ăn sáng.");
                TempData["ErrorMessage"] = "Đã xảy ra lỗi khi tải dữ liệu suất ăn sáng.";
            }
        }

        public async Task<IActionResult> OnPostCheckInAnSangAsync(
            string maDatPhong,
            string maPhong,
            int soSuatMienPhi,
            int soSuatTinhPhiThem,
            string? ghiChu,
            DateTime? ngayLoc)
        {
            DateTime ngay = (ngayLoc ?? DateTime.Today).Date;
            try
            {
                if (string.IsNullOrWhiteSpace(maDatPhong) || string.IsNullOrWhiteSpace(maPhong))
                {
                    TempData["ErrorMessage"] = "Thiếu thông tin phòng hoặc mã đặt phòng.";
                    return RedirectToPage(new { NgayLoc = ngay.ToString("yyyy-MM-dd") });
                }

                soSuatMienPhi = Math.Max(0, soSuatMienPhi);
                soSuatTinhPhiThem = Math.Max(0, soSuatTinhPhiThem);
                if (soSuatMienPhi == 0 && soSuatTinhPhiThem == 0)
                {
                    TempData["ErrorMessage"] = "Vui lòng nhập ít nhất 1 suất ăn sáng (miễn phí hoặc tính phí thêm).";
                    return RedirectToPage(new { NgayLoc = ngay.ToString("yyyy-MM-dd") });
                }

                var thongTinPhong = await (from ct in _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                                           join dp in _context.DAT_PHONG.AsNoTracking() on ct.DAT_PHONGMaDatPhong equals dp.MaDatPhong
                                           join p in _context.PHONG.AsNoTracking() on ct.PHONGMaPhong equals p.MaPhong
                                           join kh in _context.KHACH_HANG.AsNoTracking() on dp.KHACH_HANGMaKH equals kh.MaKH
                                           where dp.MaDatPhong == maDatPhong
                                              && p.MaPhong == maPhong
                                              && dp.TrangThaiDatPhong == HangSoHeThong.DatPhongDangO
                                           select new
                                           {
                                               dp.MaDatPhong,
                                               p.MaPhong,
                                               SoPhong = p.SoPhong ?? p.MaPhong,
                                               p.SucChuaToiDa,
                                               kh.MaKH,
                                               TenKhach = kh.HoTen ?? kh.MaKH
                                           }).FirstOrDefaultAsync();

                if (thongTinPhong == null)
                {
                    TempData["ErrorMessage"] = "Phòng này hiện không ở trạng thái Đang lưu trú (DANG_O), không đủ điều kiện ăn sáng miễn phí.";
                    return RedirectToPage(new { NgayLoc = ngay.ToString("yyyy-MM-dd") });
                }

                int soKhachLuuTru = await _context.PHIEU_LUU_TRU.AsNoTracking()
                    .CountAsync(pl => pl.PHONGMaPhong == maPhong && (pl.TrangThaiLuuTru == "Đang ở" || pl.TrangThaiLuuTru == "DANG_O"));
                int dinhMuc = Math.Max(1, soKhachLuuTru > 0 ? soKhachLuuTru : (thongTinPhong.SucChuaToiDa ?? 2));

                int daDung = await _context.SUAT_AN_SANG.AsNoTracking()
                    .Where(s => s.NgayAn.Date == ngay && s.DAT_PHONGMaDatPhong == maDatPhong && s.PHONGMaPhong == maPhong)
                    .SumAsync(s => s.SoSuatSuDung);

                int conLai = Math.Max(0, dinhMuc - daDung);
                if (soSuatMienPhi > conLai)
                {
                    TempData["ErrorMessage"] = $"Phòng {thongTinPhong.SoPhong} chỉ còn {conLai}/{dinhMuc} suất ăn sáng miễn phí hôm nay! Nếu có khách đi cùng, vui lòng nhập vào ô 'Suất tính phí thêm'.";
                    return RedirectToPage(new { NgayLoc = ngay.ToString("yyyy-MM-dd") });
                }

                decimal tongPhuThu = soSuatTinhPhiThem * DonGiaSuatAnSangThem;
                string nhanVien = User.Identity?.Name ?? "Nhân viên NH";

                using var tx = await _context.Database.BeginTransactionAsync();
                try
                {
                    // Nếu có suất ăn sáng tính phí thêm -> tự động tạo dịch vụ phụ thu vào folio phòng
                    if (soSuatTinhPhiThem > 0)
                    {
                        var dvAnSang = await _context.DICH_VU.FirstOrDefaultAsync(d => d.MaDichVu == MaDichVuAnSangThem);
                        if (dvAnSang == null)
                        {
                            dvAnSang = new DICH_VU
                            {
                                MaDichVu = MaDichVuAnSangThem,
                                TenDichVu = "Phụ thu Buffet Sáng (Khách thêm)",
                                LoaiDichVu = "Phụ thu",
                                DonGia = DonGiaSuatAnSangThem,
                                DonViTinh = "Suất",
                                MoTa = "Phụ thu suất ăn sáng vượt định mức miễn phí của phòng.",
                                ConMon = true
                            };
                            _context.DICH_VU.Add(dvAnSang);
                            await _context.SaveChangesAsync();
                        }

                        _context.CHI_TIET_DICH_VU.Add(new CHI_TIET_DICH_VU
                        {
                            MaChiTietDichVu = BaoMatHelper.SinhMaNgauNhien("AS"),
                            DAT_PHONGMaDatPhong = maDatPhong,
                            PHONGMaPhong = maPhong,
                            KHACH_HANGMaKH = thongTinPhong.MaKH,
                            DICH_VUMaDichVu = MaDichVuAnSangThem,
                            SoLuong = soSuatTinhPhiThem,
                            DonGia = DonGiaSuatAnSangThem,
                            ThanhTien = tongPhuThu,
                            ThoiGianSuDung = DateTime.Now
                        });
                    }

                    _context.SUAT_AN_SANG.Add(new SUAT_AN_SANG
                    {
                        MaCheckInAnSang = BaoMatHelper.SinhMaNgauNhien("BF"),
                        DAT_PHONGMaDatPhong = maDatPhong,
                        PHONGMaPhong = maPhong,
                        SoPhong = thongTinPhong.SoPhong,
                        KHACH_HANGMaKH = thongTinPhong.MaKH,
                        TenKhachDaiDien = thongTinPhong.TenKhach,
                        NgayAn = ngay,
                        SoSuatSuDung = soSuatMienPhi,
                        SoSuatToiDa = dinhMuc,
                        SoSuatTinhPhiThem = soSuatTinhPhiThem,
                        TongPhuThuThem = tongPhuThu,
                        NhanVienXacNhan = nhanVien,
                        ThoiGianCheckIn = DateTime.Now,
                        GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim()
                    });

                    _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                    {
                        MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                        TenDangNhap = nhanVien,
                        HanhDong = "Xác nhận suất ăn sáng",
                        ChiTiet = $"Phòng {thongTinPhong.SoPhong} ({thongTinPhong.TenKhach}): {soSuatMienPhi} suất miễn phí" +
                                  (soSuatTinhPhiThem > 0 ? $" + {soSuatTinhPhiThem} suất phụ thu ({tongPhuThu:N0} VND ghi vào folio)." : "."),
                        ThoiGian = DateTime.Now
                    });

                    await _context.SaveChangesAsync();
                    await tx.CommitAsync();

                    TempData["SuccessMessage"] = $"Đã check-in bữa sáng cho Phòng {thongTinPhong.SoPhong} ({thongTinPhong.TenKhach}): " +
                        $"{soSuatMienPhi} suất miễn phí" +
                        (soSuatTinhPhiThem > 0 ? $" + {soSuatTinhPhiThem} suất phụ thu ({tongPhuThu:N0} VND đã tự động cộng vào hóa đơn phòng)." : " (0 VND).");
                }
                catch
                {
                    await tx.RollbackAsync();
                    throw;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi xác nhận suất ăn sáng cho phòng {MaPhong}", maPhong);
                TempData["ErrorMessage"] = "Đã xảy ra lỗi hệ thống khi xác nhận suất ăn sáng.";
            }

            return RedirectToPage(new { NgayLoc = ngay.ToString("yyyy-MM-dd") });
        }

        public async Task<IActionResult> OnPostHoanTacCheckInAsync(string maCheckInAnSang, DateTime? ngayLoc)
        {
            DateTime ngay = (ngayLoc ?? DateTime.Today).Date;
            try
            {
                var record = await _context.SUAT_AN_SANG.FirstOrDefaultAsync(s => s.MaCheckInAnSang == maCheckInAnSang);
                if (record == null)
                {
                    TempData["ErrorMessage"] = "Không tìm thấy lượt check-in ăn sáng cần hoàn tác.";
                    return RedirectToPage(new { NgayLoc = ngay.ToString("yyyy-MM-dd") });
                }

                string soPhong = record.SoPhong;

                // Xóa luôn khoản phụ thu ăn sáng phát sinh (nếu lượt check-in đó có tính phí thêm 150.000đ/suất)
                if (record.SoSuatTinhPhiThem > 0 && !string.IsNullOrWhiteSpace(record.DAT_PHONGMaDatPhong))
                {
                    var phuThuLienQuan = await _context.CHI_TIET_DICH_VU
                        .Where(c => c.DAT_PHONGMaDatPhong == record.DAT_PHONGMaDatPhong
                                 && c.DICH_VUMaDichVu == "DV_ANSANG_THEM"
                                 && c.SoLuong == record.SoSuatTinhPhiThem)
                        .OrderByDescending(c => c.ThoiGianSuDung)
                        .FirstOrDefaultAsync();
                    if (phuThuLienQuan != null)
                    {
                        _context.CHI_TIET_DICH_VU.Remove(phuThuLienQuan);
                    }
                }

                _context.SUAT_AN_SANG.Remove(record);
                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                    TenDangNhap = User.Identity?.Name ?? "Nhân viên NH",
                    HanhDong = "Hoàn tác check-in ăn sáng",
                    ChiTiet = $"Đã hủy lượt check-in {record.MaCheckInAnSang} của Phòng {soPhong} ({record.SoSuatSuDung} suất miễn phí).",
                    ThoiGian = DateTime.Now
                });
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Đã hoàn tác lượt check-in ăn sáng của Phòng {soPhong}.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi hoàn tác check-in ăn sáng {Id}", maCheckInAnSang);
                TempData["ErrorMessage"] = "Không thể hoàn tác lượt check-in ăn sáng.";
            }

            return RedirectToPage(new { NgayLoc = ngay.ToString("yyyy-MM-dd") });
        }
    }
}
