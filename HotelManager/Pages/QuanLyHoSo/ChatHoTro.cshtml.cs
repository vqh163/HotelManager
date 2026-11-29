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
using System.Security.Claims;
using System.Threading.Tasks;

namespace HotelManager.Pages.QuanLyHoSo
{
    /// <summary>
    /// Trung tâm Chat Hỗ trợ Trực tuyến dành cho Lễ tân, Sales, Quản lý và Giám đốc (UC_05).
    /// Tự động đồng bộ danh sách hội thoại & tin nhắn mới từ khách hàng mỗi 3 giây bằng AJAX + SQL Server.
    /// </summary>
    [Authorize(Policy = HangSoHeThong.PolicyHoSoNoiBo)]
    public class ChatHoTroModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ChatHoTroModel> _logger;

        public ChatHoTroModel(ApplicationDbContext context, ILogger<ChatHoTroModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        public class PhienChatTomTatDto
        {
            public string MaPhienChat { get; set; } = string.Empty;
            public string? MaKH { get; set; }
            public string TenKhachHang { get; set; } = string.Empty;
            public string SDTKhachHang { get; set; } = string.Empty;
            public string HangThanhVien { get; set; } = string.Empty;
            public bool LaBlacklist { get; set; }
            public string TinNhanCuoi { get; set; } = string.Empty;
            public string ThoiGianCuoi { get; set; } = string.Empty;
            public int SoTinChuaDoc { get; set; }
        }

        [BindProperty(SupportsGet = true)]
        public string? PhienChon { get; set; }

        public string TenNhanVienHienTai { get; set; } = string.Empty;
        public string VaiTroHienTai { get; set; } = string.Empty;
        public List<PhienChatTomTatDto> DanhSachPhienChat { get; set; } = new List<PhienChatTomTatDto>();

        private async Task<string> LayTenNhanVienAsync()
        {
            string username = User.Identity?.Name ?? "Hỗ trợ viên";
            var tk = await _context.TAI_KHOAN.AsNoTracking().FirstOrDefaultAsync(t => t.TenDangNhap == username);
            if (tk != null && !string.IsNullOrWhiteSpace(tk.NHAN_VIENMaNV))
            {
                var nv = await _context.NHAN_VIEN.AsNoTracking().FirstOrDefaultAsync(n => n.MaNV == tk.NHAN_VIENMaNV);
                if (nv != null && !string.IsNullOrWhiteSpace(nv.HoTen)) return nv.HoTen;
            }
            return username;
        }

        private async Task<List<PhienChatTomTatDto>> LayDanhSachPhienAsync()
        {
            var allMsgs = await _context.TIN_NHAN_HO_TRO.AsNoTracking()
                .OrderByDescending(t => t.ThoiGianGui)
                .ToListAsync();

            var khDict = await _context.KHACH_HANG.AsNoTracking()
                .ToDictionaryAsync(k => k.MaKH);

            return allMsgs
                .GroupBy(t => t.MaPhienChat)
                .Select(g =>
                {
                    var moiNhat = g.First();
                    var tinKhach = g.FirstOrDefault(x => x.LaTuKhachHang) ?? moiNhat;
                    string? maKH = tinKhach.KHACH_HANGMaKH;
                    string hangTV = string.Empty;
                    bool laBL = false;

                    if (!string.IsNullOrWhiteSpace(maKH) && khDict.TryGetValue(maKH, out var kh))
                    {
                        hangTV = kh.HangThanhVien ?? "Thành viên";
                        laBL = string.Equals(kh.Blacklist?.Trim(), "Có", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(kh.Blacklist?.Trim(), "True", StringComparison.OrdinalIgnoreCase);
                    }

                    return new PhienChatTomTatDto
                    {
                        MaPhienChat = g.Key,
                        MaKH = maKH,
                        TenKhachHang = tinKhach.TenKhachHang,
                        SDTKhachHang = tinKhach.SDTKhachHang ?? string.Empty,
                        HangThanhVien = hangTV,
                        LaBlacklist = laBL,
                        TinNhanCuoi = moiNhat.NoiDung,
                        ThoiGianCuoi = moiNhat.ThoiGianGui.ToString("HH:mm dd/MM"),
                        SoTinChuaDoc = g.Count(x => x.LaTuKhachHang && !x.DaDoc)
                    };
                })
                .OrderByDescending(p => p.SoTinChuaDoc > 0)
                .ToList();
        }

        public async Task<IActionResult> OnGetAsync()
        {
            TenNhanVienHienTai = await LayTenNhanVienAsync();
            VaiTroHienTai = User.FindFirst(ClaimTypes.Role)?.Value ?? "Nhân viên";
            DanhSachPhienChat = await LayDanhSachPhienAsync();

            if (string.IsNullOrWhiteSpace(PhienChon) && DanhSachPhienChat.Any())
            {
                PhienChon = DanhSachPhienChat.First().MaPhienChat;
            }

            return Page();
        }

        // AJAX GET: Lấy danh sách phiên chat mới nhất (mỗi 3 giây)
        public async Task<IActionResult> OnGetDanhSachPhienAsync()
        {
            var ds = await LayDanhSachPhienAsync();
            return new JsonResult(new { success = true, sessions = ds });
        }

        // AJAX GET: Lấy toàn bộ tin nhắn của 1 phiên chat & đánh dấu đã đọc tin từ khách
        public async Task<IActionResult> OnGetChiTietPhienAsync(string maPhien)
        {
            if (string.IsNullOrWhiteSpace(maPhien))
                return new JsonResult(new { success = false });

            try
            {
                var dsTin = await _context.TIN_NHAN_HO_TRO
                    .Where(t => t.MaPhienChat == maPhien)
                    .OrderBy(t => t.ThoiGianGui)
                    .ToListAsync();

                var chuaDoc = dsTin.Where(t => t.LaTuKhachHang && !t.DaDoc).ToList();
                if (chuaDoc.Any())
                {
                    foreach (var t in chuaDoc) t.DaDoc = true;
                    await _context.SaveChangesAsync();
                }

                var tinKhach = dsTin.FirstOrDefault(t => t.LaTuKhachHang) ?? dsTin.FirstOrDefault();
                object? hoSoKhach = null;

                if (tinKhach != null && !string.IsNullOrWhiteSpace(tinKhach.KHACH_HANGMaKH))
                {
                    var kh = await _context.KHACH_HANG.AsNoTracking()
                        .FirstOrDefaultAsync(k => k.MaKH == tinKhach.KHACH_HANGMaKH);
                    if (kh != null)
                    {
                        hoSoKhach = new
                        {
                            maKH = kh.MaKH,
                            hoTen = kh.HoTen,
                            sdt = kh.SDT,
                            email = kh.Email,
                            hangThanhVien = kh.HangThanhVien ?? "Thành viên mới",
                            diemThuong = kh.DiemThuong ?? 0,
                            blacklist = kh.Blacklist ?? "Không",
                            ghiChuDacBiet = kh.GhiChuDacBiet ?? ""
                        };
                    }
                }

                return new JsonResult(new
                {
                    success = true,
                    tenKhach = tinKhach?.TenKhachHang ?? "Khách hàng",
                    sdtKhach = tinKhach?.SDTKhachHang ?? "",
                    hoSoKhach,
                    messages = dsTin.Select(t => new
                    {
                        maTinNhan = t.MaTinNhan,
                        laTuKhachHang = t.LaTuKhachHang,
                        nguoiGuiTen = t.NguoiGuiTen,
                        vaiTro = t.VaiTroNguoiGui,
                        noiDung = t.NoiDung,
                        thoiGian = t.ThoiGianGui.ToString("HH:mm dd/MM")
                    })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tải chi tiết phiên chat {MaPhien}", maPhien);
                return new JsonResult(new { success = false });
            }
        }

        // AJAX POST: Nhân viên Lễ tân / Sales / Quản lý gửi tin nhắn trả lời khách hàng
        public async Task<IActionResult> OnPostTraLoiKhachAsync(string maPhien, string noiDung)
        {
            if (string.IsNullOrWhiteSpace(maPhien) || string.IsNullOrWhiteSpace(noiDung))
                return new JsonResult(new { success = false, message = "Thiếu nội dung tin nhắn." });

            try
            {
                var tinMau = await _context.TIN_NHAN_HO_TRO.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.MaPhienChat == maPhien);

                if (tinMau == null)
                    return new JsonResult(new { success = false, message = "Không tìm thấy phiên hội thoại." });

                string tenNV = await LayTenNhanVienAsync();
                string vaiTro = User.FindFirst(ClaimTypes.Role)?.Value ?? "Lễ tân";
                string cleanMsg = noiDung.Trim();
                if (cleanMsg.Length > 1000) cleanMsg = cleanMsg.Substring(0, 1000);

                var tinTraLoi = new TIN_NHAN_HO_TRO
                {
                    MaTinNhan = BaoMatHelper.SinhMaNgauNhien("TN"),
                    MaPhienChat = maPhien,
                    KHACH_HANGMaKH = tinMau.KHACH_HANGMaKH,
                    TenKhachHang = tinMau.TenKhachHang,
                    SDTKhachHang = tinMau.SDTKhachHang,
                    LaTuKhachHang = false,
                    NguoiGuiTen = tenNV,
                    VaiTroNguoiGui = vaiTro,
                    NoiDung = cleanMsg,
                    ThoiGianGui = DateTime.Now,
                    DaDoc = false
                };

                _context.TIN_NHAN_HO_TRO.Add(tinTraLoi);
                await _context.SaveChangesAsync();

                return new JsonResult(new
                {
                    success = true,
                    message = new
                    {
                        maTinNhan = tinTraLoi.MaTinNhan,
                        laTuKhachHang = false,
                        nguoiGuiTen = tinTraLoi.NguoiGuiTen,
                        vaiTro = tinTraLoi.VaiTroNguoiGui,
                        noiDung = tinTraLoi.NoiDung,
                        thoiGian = tinTraLoi.ThoiGianGui.ToString("HH:mm dd/MM")
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi nhân viên trả lời chat {MaPhien}", maPhien);
                return new JsonResult(new { success = false, message = "Lỗi hệ thống khi gửi phản hồi." });
            }
        }
    }
}
