using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;

namespace HotelManager.Pages.Auth
{
    /// <summary>
    /// Trang Cài đặt Tài khoản & Giao diện hệ thống cho mọi người dùng đã đăng nhập:
    /// đổi ảnh đại diện (Avatar), đổi mật khẩu an toàn (SHA-256), chuyển chế độ Sáng/Tối.
    /// </summary>
    [Authorize]
    public class CaiDatTaiKhoanModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public CaiDatTaiKhoanModel(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // Thông tin hiển thị tài khoản hiện tại
        public string MaTaiKhoan { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string VaiTro { get; set; } = string.Empty;
        public string HoTenHienThi { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = "Chưa cập nhật";
        public string Email { get; set; } = "Chưa cập nhật";
        public string MaHoSoLienKet { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }

        // Thuộc tính Binding cho Form Đổi mật khẩu
        [BindProperty]
        public string MatKhauHienTai { get; set; } = string.Empty;

        [BindProperty]
        public string MatKhauMoi { get; set; } = string.Empty;

        [BindProperty]
        public string XacNhanMatKhauMoi { get; set; } = string.Empty;

        // Thuộc tính Binding cho Form Tải lên Ảnh đại diện
        [BindProperty]
        public IFormFile? TepAnhDaiDien { get; set; }

        [TempData]
        public string? ThongBaoThanhCong { get; set; }

        [TempData]
        public string? ThongBaoLoi { get; set; }

        private async Task<TAI_KHOAN?> TaiThongTinTaiKhoanAsync()
        {
            string? maTK = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            string? tenDN = User.Identity?.Name;

            var tk = !string.IsNullOrWhiteSpace(maTK)
                ? await _context.TAI_KHOAN.FirstOrDefaultAsync(t => t.MaTaiKhoan == maTK)
                : await _context.TAI_KHOAN.FirstOrDefaultAsync(t => t.TenDangNhap == tenDN);

            if (tk == null) return null;

            MaTaiKhoan = tk.MaTaiKhoan;
            TenDangNhap = tk.TenDangNhap;
            VaiTro = tk.VaiTro ?? HangSoHeThong.VaiTroKhachHang;
            HoTenHienThi = tk.TenDangNhap;
            AvatarUrl = BaoMatHelper.LayDuongDanAvatar(_env.WebRootPath, tk.MaTaiKhoan);

            if (!string.IsNullOrWhiteSpace(tk.NHAN_VIENMaNV))
            {
                var nv = await _context.NHAN_VIEN.AsNoTracking()
                    .FirstOrDefaultAsync(n => n.MaNV == tk.NHAN_VIENMaNV);
                if (nv != null)
                {
                    HoTenHienThi = string.IsNullOrWhiteSpace(nv.HoTen) ? tk.TenDangNhap : nv.HoTen;
                    SoDienThoai = string.IsNullOrWhiteSpace(nv.SDT) ? "Chưa cập nhật" : nv.SDT;
                    Email = string.IsNullOrWhiteSpace(nv.Email) ? "Chưa cập nhật" : nv.Email;
                    MaHoSoLienKet = nv.MaNV;
                }
            }
            else if (!string.IsNullOrWhiteSpace(tk.KHACH_HANGMaKH))
            {
                var kh = await _context.KHACH_HANG.AsNoTracking()
                    .FirstOrDefaultAsync(k => k.MaKH == tk.KHACH_HANGMaKH);
                if (kh != null)
                {
                    HoTenHienThi = string.IsNullOrWhiteSpace(kh.HoTen) ? tk.TenDangNhap : kh.HoTen;
                    SoDienThoai = string.IsNullOrWhiteSpace(kh.SDT) ? "Chưa cập nhật" : kh.SDT;
                    Email = string.IsNullOrWhiteSpace(kh.Email) ? "Chưa cập nhật" : kh.Email;
                    MaHoSoLienKet = kh.MaKH;
                }
            }

            return tk;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var tk = await TaiThongTinTaiKhoanAsync();
            if (tk == null) return RedirectToPage("/Auth/DangNhap");
            return Page();
        }

        public async Task<IActionResult> OnPostCapNhatAvatarAsync()
        {
            try
            {
                var tk = await TaiThongTinTaiKhoanAsync();
                if (tk == null) return RedirectToPage("/Auth/DangNhap");

                if (TepAnhDaiDien == null || TepAnhDaiDien.Length == 0)
                {
                    ThongBaoLoi = "Vui lòng chọn một tệp ảnh (.jpg, .png, .webp) để cập nhật ảnh đại diện!";
                    return RedirectToPage();
                }

                string safeId = string.Concat(tk.MaTaiKhoan.Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-'));
                string avatarDir = Path.Combine(_env.WebRootPath, "uploads", "avatars");

                // Kiểm tra và lưu ảnh an toàn bằng BaoMatHelper (chặn giả mạo đuôi tệp qua Magic Bytes)
                var (ok, ketQua) = await BaoMatHelper.LuuAnhAnToanAsync(TepAnhDaiDien, avatarDir, $"AVT_{safeId}");
                if (!ok)
                {
                    ThongBaoLoi = ketQua;
                    return RedirectToPage();
                }

                // Dọn dẹp các tệp ảnh đại diện cũ (giữ lại đúng tệp vừa lưu)
                foreach (var oldFile in Directory.EnumerateFiles(avatarDir, $"AVT_{safeId}_*"))
                {
                    if (!string.Equals(Path.GetFileName(oldFile), ketQua, StringComparison.OrdinalIgnoreCase))
                    {
                        try { System.IO.File.Delete(oldFile); } catch { }
                    }
                }

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = tk.TenDangNhap,
                    HanhDong = "Cập nhật ảnh đại diện",
                    ChiTiet = $"Tài khoản {tk.TenDangNhap} đã thay đổi ảnh đại diện cá nhân.",
                    ThoiGian = DateTime.Now
                });
                await _context.SaveChangesAsync();

                ThongBaoThanhCong = "Đã cập nhật ảnh đại diện thành công!";
            }
            catch (Exception ex)
            {
                ThongBaoLoi = $"Lỗi khi cập nhật ảnh đại diện: {ex.Message}";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostXoaAvatarAsync()
        {
            try
            {
                var tk = await TaiThongTinTaiKhoanAsync();
                if (tk == null) return RedirectToPage("/Auth/DangNhap");

                BaoMatHelper.XoaAvatarCu(_env.WebRootPath, tk.MaTaiKhoan);

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = tk.TenDangNhap,
                    HanhDong = "Gỡ ảnh đại diện",
                    ChiTiet = $"Tài khoản {tk.TenDangNhap} đã gỡ ảnh đại diện về mặc định.",
                    ThoiGian = DateTime.Now
                });
                await _context.SaveChangesAsync();

                ThongBaoThanhCong = "Đã gỡ ảnh đại diện và khôi phục biểu tượng mặc định.";
            }
            catch (Exception ex)
            {
                ThongBaoLoi = $"Lỗi khi gỡ ảnh đại diện: {ex.Message}";
            }

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostDoiMatKhauAsync()
        {
            try
            {
                var tk = await TaiThongTinTaiKhoanAsync();
                if (tk == null) return RedirectToPage("/Auth/DangNhap");

                if (string.IsNullOrWhiteSpace(MatKhauHienTai) || string.IsNullOrWhiteSpace(MatKhauMoi) || string.IsNullOrWhiteSpace(XacNhanMatKhauMoi))
                {
                    ThongBaoLoi = "Vui lòng nhập đầy đủ Mật khẩu hiện tại, Mật khẩu mới và Xác nhận mật khẩu!";
                    return RedirectToPage();
                }

                if (!BaoMatHelper.XacThucMatKhau(tk.MatKhau, MatKhauHienTai, out _))
                {
                    ThongBaoLoi = "Mật khẩu hiện tại không chính xác! Vui lòng kiểm tra lại.";
                    return RedirectToPage();
                }

                if (MatKhauMoi.Length < 6)
                {
                    ThongBaoLoi = "Mật khẩu mới phải có độ dài tối thiểu 6 ký tự!";
                    return RedirectToPage();
                }

                if (MatKhauMoi != XacNhanMatKhauMoi)
                {
                    ThongBaoLoi = "Mật khẩu mới và Xác nhận mật khẩu không khớp!";
                    return RedirectToPage();
                }

                if (MatKhauMoi == MatKhauHienTai)
                {
                    ThongBaoLoi = "Mật khẩu mới phải khác với mật khẩu hiện tại!";
                    return RedirectToPage();
                }

                tk.MatKhau = BaoMatHelper.BamMatKhauSHA256(MatKhauMoi);
                _context.TAI_KHOAN.Update(tk);

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = tk.TenDangNhap,
                    HanhDong = "Đổi mật khẩu",
                    ChiTiet = $"Tài khoản {tk.TenDangNhap} ({tk.VaiTro}) đã đổi mật khẩu thành công trong Cài đặt tài khoản.",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                ThongBaoThanhCong = "Đổi mật khẩu thành công! Mật khẩu mới đã được mã hóa SHA-256 và áp dụng ngay.";
            }
            catch (Exception ex)
            {
                ThongBaoLoi = $"Lỗi khi đổi mật khẩu: {ex.Message}";
            }

            return RedirectToPage();
        }
    }
}
