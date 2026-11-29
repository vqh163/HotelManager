using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace HotelManager.Pages.QuanLyHoSo
{
    /// <summary>
    /// Razor Page Handler phục vụ Bong bóng Chat hỗ trợ trực tuyến cho Khách hàng (AJAX đồng bộ 3 giây + SQL Server).
    /// Hỗ trợ cả Khách hàng đã đăng nhập (nhận diện tự động MaKH) và khách vãng lai (định danh qua Session).
    /// </summary>
    public class ChatKhachHangApiModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ChatKhachHangApiModel> _logger;

        public ChatKhachHangApiModel(ApplicationDbContext context, ILogger<ChatKhachHangApiModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        private async Task<(string MaPhien, string? MaKH, string TenKhach, string? SDT, bool CanNhapThongTin)> LayThongTinPhienKhachAsync()
        {
            // 1. Nếu là Khách hàng đã đăng nhập -> dùng khóa phiên cố định theo MaKH
            if (User.Identity != null && User.Identity.IsAuthenticated && User.IsInRole(HangSoHeThong.VaiTroKhachHang))
            {
                string? maKH = User.FindFirst("MaKH")?.Value;
                if (string.IsNullOrWhiteSpace(maKH))
                {
                    var tk = await _context.TAI_KHOAN.AsNoTracking()
                        .FirstOrDefaultAsync(t => t.TenDangNhap == User.Identity.Name);
                    maKH = tk?.KHACH_HANGMaKH;
                }

                if (!string.IsNullOrWhiteSpace(maKH))
                {
                    var kh = await _context.KHACH_HANG.AsNoTracking().FirstOrDefaultAsync(k => k.MaKH == maKH);
                    string ten = kh?.HoTen ?? User.Identity.Name ?? "Khách hàng";
                    return ($"KH_{maKH}", maKH, ten, kh?.SDT, false);
                }
            }

            // 2. Khách vãng lai trên website -> định danh theo Session
            string? guestId = HttpContext.Session.GetString("ChatGuestId");
            string? guestName = HttpContext.Session.GetString("ChatGuestName");
            string? guestPhone = HttpContext.Session.GetString("ChatGuestPhone");

            if (string.IsNullOrWhiteSpace(guestId) || string.IsNullOrWhiteSpace(guestName))
            {
                return (string.Empty, null, string.Empty, null, true);
            }

            return ($"GUEST_{guestId}", null, guestName, guestPhone, false);
        }

        // GET: Lấy toàn bộ tin nhắn trong phiên của khách hiện tại (đồng bộ mỗi 3 giây)
        public async Task<IActionResult> OnGetLayTinNhanAsync(bool markRead = false)
        {
            try
            {
                var (maPhien, _, tenKhach, sdt, canNhapThongTin) = await LayThongTinPhienKhachAsync();
                if (canNhapThongTin || string.IsNullOrEmpty(maPhien))
                {
                    return new JsonResult(new
                    {
                        success = true,
                        canNhapThongTin = true,
                        unreadCount = 0,
                        messages = Array.Empty<object>()
                    });
                }

                var dsTin = await _context.TIN_NHAN_HO_TRO
                    .Where(t => t.MaPhienChat == maPhien)
                    .OrderBy(t => t.ThoiGianGui)
                    .Take(100)
                    .ToListAsync();

                int chuaDoc = dsTin.Count(t => !t.LaTuKhachHang && !t.DaDoc);

                if (markRead && chuaDoc > 0)
                {
                    foreach (var t in dsTin.Where(x => !x.LaTuKhachHang && !x.DaDoc))
                    {
                        t.DaDoc = true;
                    }
                    await _context.SaveChangesAsync();
                    chuaDoc = 0;
                }

                return new JsonResult(new
                {
                    success = true,
                    canNhapThongTin = false,
                    tenKhach,
                    sdt,
                    unreadCount = chuaDoc,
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
                _logger.LogError(ex, "Lỗi tải tin nhắn hỗ trợ phía khách hàng.");
                return new JsonResult(new { success = false, message = "Không thể tải tin nhắn." });
            }
        }

        // POST: Khách vãng lai đăng ký nhanh Tên + SĐT để bắt đầu chat
        public IActionResult OnPostKhoiTaoPhienKhach(string tenKhach, string? sdtKhach)
        {
            if (string.IsNullOrWhiteSpace(tenKhach))
            {
                return new JsonResult(new { success = false, message = "Vui lòng nhập họ tên của quý khách." });
            }

            string guestId = HttpContext.Session.GetString("ChatGuestId") ?? Guid.NewGuid().ToString("N").Substring(0, 10).ToUpper();
            HttpContext.Session.SetString("ChatGuestId", guestId);
            HttpContext.Session.SetString("ChatGuestName", tenKhach.Trim());
            HttpContext.Session.SetString("ChatGuestPhone", (sdtKhach ?? string.Empty).Trim());

            return new JsonResult(new { success = true });
        }

        // POST: Khách hàng gửi tin nhắn mới tới Lễ tân / Sales / Quản lý
        public async Task<IActionResult> OnPostGuiTinNhanAsync(string noiDung)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(noiDung))
                {
                    return new JsonResult(new { success = false, message = "Vui lòng nhập nội dung tin nhắn." });
                }

                string cleanMsg = noiDung.Trim();
                if (cleanMsg.Length > 1000) cleanMsg = cleanMsg.Substring(0, 1000);

                var (maPhien, maKH, tenKhach, sdt, canNhapThongTin) = await LayThongTinPhienKhachAsync();
                if (canNhapThongTin || string.IsNullOrEmpty(maPhien))
                {
                    return new JsonResult(new { success = false, canNhapThongTin = true, message = "Vui lòng nhập thông tin liên hệ trước khi gửi tin nhắn." });
                }

                var tinMoi = new TIN_NHAN_HO_TRO
                {
                    MaTinNhan = BaoMatHelper.SinhMaNgauNhien("TN"),
                    MaPhienChat = maPhien,
                    KHACH_HANGMaKH = maKH,
                    TenKhachHang = tenKhach,
                    SDTKhachHang = sdt,
                    LaTuKhachHang = true,
                    NguoiGuiTen = tenKhach,
                    VaiTroNguoiGui = "Khách hàng",
                    NoiDung = cleanMsg,
                    ThoiGianGui = DateTime.Now,
                    DaDoc = false
                };

                _context.TIN_NHAN_HO_TRO.Add(tinMoi);
                await _context.SaveChangesAsync();

                return new JsonResult(new
                {
                    success = true,
                    message = new
                    {
                        maTinNhan = tinMoi.MaTinNhan,
                        laTuKhachHang = true,
                        nguoiGuiTen = tinMoi.NguoiGuiTen,
                        vaiTro = tinMoi.VaiTroNguoiGui,
                        noiDung = tinMoi.NoiDung,
                        thoiGian = tinMoi.ThoiGianGui.ToString("HH:mm dd/MM")
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi gửi tin nhắn hỗ trợ từ khách hàng.");
                return new JsonResult(new { success = false, message = "Đã xảy ra lỗi khi gửi tin nhắn." });
            }
        }
    }
}
