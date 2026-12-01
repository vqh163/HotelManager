using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HotelManager.Pages.QuanTriHeThong
{
    // Bắt buộc phải là Quản trị viên mới được truy cập tính năng này
    [Authorize(Policy = HangSoHeThong.PolicyQuanTri)]
    public class BaoMatMaHoaModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<BaoMatMaHoaModel> _logger;

        public BaoMatMaHoaModel(
            ApplicationDbContext context,
            IWebHostEnvironment env,
            ILogger<BaoMatMaHoaModel> logger)
        {
            _context = context;
            _env = env;
            _logger = logger;
        }

        [BindProperty]
        public CauHinhBaoMatInput Input { get; set; } = new CauHinhBaoMatInput();

        public ThongTinSucKhoeHeThong Health { get; set; } = new ThongTinSucKhoeHeThong();

        public class CauHinhBaoMatInput
        {
            public int SessionTimeout { get; set; } = 60;
            public bool YeuCauMatKhauManh { get; set; } = true;
            public int MaxLoginAttempts { get; set; } = 5;
            public bool BatLogKiemToan { get; set; } = true;
            public DateTime? CapNhatLanCuoi { get; set; }
            public string? NguoiCapNhat { get; set; }
        }

        public class ThongTinSucKhoeHeThong
        {
            public bool DatabaseKetNoi { get; set; }
            public long DatabaseLatencyMs { get; set; }
            public int TongTaiKhoan { get; set; }
            public int TaiKhoanHoatDong { get; set; }
            public int TaiKhoanChuaMaHoa { get; set; }
            public int TongPhong { get; set; }
            public int TongDatPhong { get; set; }
            public int TongHoaDon { get; set; }
            public int TongNhatKy { get; set; }
            public int SoFileUploads { get; set; }
            public double DungLuongUploadsKB { get; set; }
            public int SoFileBackups { get; set; }
            public double DungLuongBackupsKB { get; set; }
            public string DotNetVersion { get; set; } = "";
            public string HeDieuHanh { get; set; } = "";
            public double RamDangDungMB { get; set; }
            public string UptimeText { get; set; } = "";
            public DateTime ThoiDiemKiemTra { get; set; } = DateTime.Now;
        }

        private string LayDuongDanFileCauHinh() => Path.Combine(_env.ContentRootPath, "security_policy.json");

        public async Task OnGetAsync()
        {
            Input = DocCauHinhTuFile();
            await KiemTraSucKhoeHeThongAsync();
        }

        public async Task<IActionResult> OnPostLuuCauHinhAsync()
        {
            try
            {
                Input.SessionTimeout = Math.Clamp(Input.SessionTimeout, 15, 120);
                Input.MaxLoginAttempts = Math.Clamp(Input.MaxLoginAttempts, 3, 10);
                Input.CapNhatLanCuoi = DateTime.Now;
                Input.NguoiCapNhat = User.Identity?.Name ?? "Admin";

                string json = JsonSerializer.Serialize(Input, new JsonSerializerOptions { WriteIndented = true });
                await System.IO.File.WriteAllTextAsync(LayDuongDanFileCauHinh(), json);

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Admin",
                    HanhDong = "Cập nhật chính sách bảo mật",
                    ChiTiet = $"Lưu security_policy.json: Timeout={Input.SessionTimeout} phút, Mật khẩu mạnh={Input.YeuCauMatKhauManh}, Đăng nhập sai tối đa={Input.MaxLoginAttempts}, AuditLog={Input.BatLogKiemToan}.",
                    ThoiGian = DateTime.Now
                });
                await _context.SaveChangesAsync();

                TempData["ThongBao"] = $"Đã lưu thành công chính sách bảo mật (Timeout {Input.SessionTimeout} phút, tối đa {Input.MaxLoginAttempts} lần sai) vào cấu hình hệ thống!";
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi lưu cấu hình bảo mật.");
                TempData["Loi"] = "Đã xảy ra lỗi hệ thống khi lưu cấu hình bảo mật.";
                return RedirectToPage();
            }
        }

        // Xử lý Mã hóa đồng loạt các mật khẩu cũ còn dạng Plaintext sang chuẩn SHA-256 Base64 (KHÔNG băm đè mật khẩu đã băm)
        public async Task<IActionResult> OnPostMaHoaDongLoatAsync()
        {
            try
            {
                var tatCaTaiKhoan = await _context.TAI_KHOAN.ToListAsync();
                int soLuongDaMaHoa = 0;
                int soLuongHexCu = 0;

                foreach (var tk in tatCaTaiKhoan)
                {
                    if (BaoMatHelper.LaChuoiDaBamBase64(tk.MatKhau))
                    {
                        continue;
                    }

                    if (BaoMatHelper.LaChuoiDaBamHex(tk.MatKhau))
                    {
                        soLuongHexCu++;
                        continue;
                    }

                    tk.MatKhau = BaoMatHelper.BamMatKhauSHA256(tk.MatKhau);
                    _context.TAI_KHOAN.Update(tk);
                    soLuongDaMaHoa++;
                }

                if (soLuongDaMaHoa > 0)
                {
                    _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                    {
                        MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                        TenDangNhap = User.Identity?.Name ?? "Admin",
                        HanhDong = "Mã hóa mật khẩu đồng loạt",
                        ChiTiet = $"Đã nâng cấp mã hóa SHA-256 Base64 cho {soLuongDaMaHoa} tài khoản Plaintext.",
                        ThoiGian = DateTime.Now
                    });

                    await _context.SaveChangesAsync();
                    TempData["ThongBao"] = $"Đã mã hóa an toàn {soLuongDaMaHoa} tài khoản Plaintext sang chuẩn SHA-256 Base64.";
                }
                else
                {
                    string ghiChuHex = soLuongHexCu > 0
                        ? $" (Có {soLuongHexCu} tài khoản dùng chuẩn Hex cũ sẽ tự động chuyển sang Base64 khi người dùng đăng nhập)."
                        : "";
                    TempData["ThongBao"] = "Tất cả tài khoản đều đã được mã hóa an toàn, không có mật khẩu Plaintext." + ghiChuHex;
                }

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi mã hóa mật khẩu đồng loạt.");
                TempData["Loi"] = "Đã xảy ra lỗi hệ thống khi mã hóa dữ liệu.";
                return RedirectToPage();
            }
        }

        private CauHinhBaoMatInput DocCauHinhTuFile()
        {
            try
            {
                string path = LayDuongDanFileCauHinh();
                if (System.IO.File.Exists(path))
                {
                    string raw = System.IO.File.ReadAllText(path);
                    var parsed = JsonSerializer.Deserialize<CauHinhBaoMatInput>(raw);
                    if (parsed != null) return parsed;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không đọc được security_policy.json, dùng cấu hình mặc định.");
            }
            return new CauHinhBaoMatInput();
        }

        private async Task KiemTraSucKhoeHeThongAsync()
        {
            Health = new ThongTinSucKhoeHeThong
            {
                DotNetVersion = RuntimeInformation.FrameworkDescription,
                HeDieuHanh = RuntimeInformation.OSDescription,
                ThoiDiemKiemTra = DateTime.Now
            };

            try
            {
                using var proc = Process.GetCurrentProcess();
                Health.RamDangDungMB = Math.Round(proc.WorkingSet64 / 1024d / 1024d, 1);
                var uptime = DateTime.Now - proc.StartTime;
                Health.UptimeText = uptime.TotalHours >= 1
                    ? $"{(int)uptime.TotalHours} giờ {uptime.Minutes} phút"
                    : $"{Math.Max(1, (int)uptime.TotalMinutes)} phút {uptime.Seconds} giây";
            }
            catch
            {
                Health.UptimeText = "Đang hoạt động";
            }

            try
            {
                var sw = Stopwatch.StartNew();
                Health.DatabaseKetNoi = await _context.Database.CanConnectAsync();
                if (Health.DatabaseKetNoi)
                {
                    var taiKhoans = await _context.TAI_KHOAN.AsNoTracking()
                        .Select(t => new { t.TrangThai, t.MatKhau })
                        .ToListAsync();
                    sw.Stop();
                    Health.DatabaseLatencyMs = sw.ElapsedMilliseconds;

                    Health.TongTaiKhoan = taiKhoans.Count;
                    Health.TaiKhoanHoatDong = taiKhoans.Count(t => string.Equals(t.TrangThai, "Hoạt động", StringComparison.OrdinalIgnoreCase));
                    Health.TaiKhoanChuaMaHoa = taiKhoans.Count(t => !BaoMatHelper.LaChuoiDaBamBase64(t.MatKhau) && !BaoMatHelper.LaChuoiDaBamHex(t.MatKhau));

                    Health.TongPhong = await _context.PHONG.AsNoTracking().CountAsync();
                    Health.TongDatPhong = await _context.DAT_PHONG.AsNoTracking().CountAsync();
                    Health.TongHoaDon = await _context.HOA_DON.AsNoTracking().CountAsync();
                    Health.TongNhatKy = await _context.NHAT_KY_HE_THONG.AsNoTracking().CountAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi kiểm tra sức khỏe CSDL.");
                Health.DatabaseKetNoi = false;
            }

            (Health.SoFileUploads, Health.DungLuongUploadsKB) = ThongKeThuMuc(Path.Combine(_env.WebRootPath ?? "", "uploads"));
            (Health.SoFileBackups, Health.DungLuongBackupsKB) = ThongKeThuMuc(Path.Combine(_env.ContentRootPath, "backups"));
        }

        private static (int SoFile, double DungLuongKB) ThongKeThuMuc(string dirPath)
        {
            if (string.IsNullOrWhiteSpace(dirPath) || !Directory.Exists(dirPath))
                return (0, 0);

            try
            {
                var files = Directory.GetFiles(dirPath, "*", SearchOption.AllDirectories);
                long bytes = 0;
                foreach (var f in files)
                {
                    try { bytes += new FileInfo(f).Length; } catch { }
                }
                return (files.Length, Math.Round(bytes / 1024d, 1));
            }
            catch
            {
                return (0, 0);
            }
        }
    }
}
