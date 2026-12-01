using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;

namespace HotelManager.Pages.Auth
{
    public class DangKyModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DangKyModel> _logger;

        public DangKyModel(ApplicationDbContext context, ILogger<DangKyModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        // Đóng gói dữ liệu đầu vào với BindProperty chuẩn PascalCase
        [BindProperty]
        public DangKyInputModel Input { get; set; } = new DangKyInputModel();

        public string ThongBaoLoi { get; set; } = string.Empty;

        public class DangKyInputModel
        {
            [Required(ErrorMessage = "Vui lòng nhập Họ và tên.")]
            [StringLength(100, ErrorMessage = "Họ tên không vượt quá 100 ký tự.")]
            public string HoTen { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập Số điện thoại.")]
            [RegularExpression(@"^0\d{9}$", ErrorMessage = "Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng số 0.")]
            public string SDT { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập Địa chỉ Email.")]
            [EmailAddress(ErrorMessage = "Địa chỉ Email không hợp lệ.")]
            public string Email { get; set; } = string.Empty;

            [RegularExpression(@"^(\d{9}|\d{12}|[A-Za-z0-9]{9})$", ErrorMessage = "Số CCCD/Hộ chiếu phải gồm 9 hoặc 12 chữ số (hoặc 9 ký tự hộ chiếu).")]
            public string? SoCCCD { get; set; }

            [Required(ErrorMessage = "Vui lòng nhập Tên đăng nhập.")]
            [StringLength(50, MinimumLength = 4, ErrorMessage = "Tên đăng nhập phải từ 4 đến 50 ký tự.")]
            public string TenDangNhap { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập Mật khẩu.")]
            [StringLength(50, MinimumLength = 6, ErrorMessage = "Mật khẩu phải từ 6 ký tự trở lên.")]
            public string MatKhau { get; set; } = string.Empty;

            [Required(ErrorMessage = "Vui lòng nhập Xác nhận mật khẩu.")]
            [Compare("MatKhau", ErrorMessage = "Mật khẩu xác nhận không khớp!")]
            public string XacNhanMatKhau { get; set; } = string.Empty;
        }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                ThongBaoLoi = "Vui lòng kiểm tra lại các thông tin đăng ký chưa hợp lệ!";
                return Page();
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                string tenDangNhapChuan = Input.TenDangNhap.Trim();
                string hoTenChuan = Input.HoTen.Trim();
                string sdtChuan = Input.SDT.Trim();
                string emailChuan = Input.Email.Trim();
                string? cccdChuan = string.IsNullOrWhiteSpace(Input.SoCCCD)
                    ? null
                    : Input.SoCCCD.Trim().ToUpperInvariant();

                // Kiểm tra trùng lặp Tên đăng nhập không phân biệt hoa thường bằng LINQ
                bool taiKhoanTonTai = await _context.TAI_KHOAN
                    .AnyAsync(t => t.TenDangNhap.ToLower() == tenDangNhapChuan.ToLower());

                if (taiKhoanTonTai)
                {
                    ThongBaoLoi = "Tên đăng nhập này đã được sử dụng. Vui lòng chọn tên khác!";
                    return Page();
                }

                // Lấy tập MaKH đã có tài khoản đang hoạt động để KHÔNG BAO GIỜ chiếm quyền hồ sơ người khác
                var maKhDaCoTaiKhoan = await _context.TAI_KHOAN.AsNoTracking()
                    .Where(t => !string.IsNullOrEmpty(t.KHACH_HANGMaKH) && t.TrangThai == "Hoạt động")
                    .Select(t => t.KHACH_HANGMaKH!)
                    .ToListAsync();

                // 1. Đối chiếu tìm hồ sơ khách vãng lai cũ chưa có tài khoản để tự động kế thừa lịch sử đặt phòng & điểm thưởng
                KHACH_HANG? khachVangLaiCu = null;

                // Ưu tiên 1: Khớp chính xác Số CCCD/Hộ chiếu (nếu khách có nhập)
                if (!string.IsNullOrEmpty(cccdChuan))
                {
                    var khTheoCccd = await _context.KHACH_HANG
                        .FirstOrDefaultAsync(k => k.SoCCCD == cccdChuan);

                    if (khTheoCccd != null)
                    {
                        if (maKhDaCoTaiKhoan.Contains(khTheoCccd.MaKH))
                        {
                            ThongBaoLoi = "Số CCCD/Hộ chiếu này đã được liên kết với một tài khoản khác. Vui lòng đăng nhập hoặc dùng Quên mật khẩu!";
                            return Page();
                        }
                        khachVangLaiCu = khTheoCccd;
                    }
                }

                // Ưu tiên 2: Khớp SĐT với hồ sơ vãng lai chưa có tài khoản (khớp Email hoặc hồ sơ vãng lai tại quầy chưa lưu Email)
                if (khachVangLaiCu == null)
                {
                    var dsKhTheoSdt = await _context.KHACH_HANG
                        .Where(k => k.SDT == sdtChuan && !maKhDaCoTaiKhoan.Contains(k.MaKH))
                        .ToListAsync();

                    khachVangLaiCu = dsKhTheoSdt.FirstOrDefault(k =>
                        !string.IsNullOrWhiteSpace(k.Email) &&
                        string.Equals(k.Email.Trim(), emailChuan, StringComparison.OrdinalIgnoreCase))
                        ?? dsKhTheoSdt.FirstOrDefault(k => string.IsNullOrWhiteSpace(k.Email));
                }

                string maKhachHangLienKet;
                bool daDongBoHoSoCu = false;

                if (khachVangLaiCu != null)
                {
                    // Kế thừa nguyên vẹn hồ sơ khách vãng lai cũ (giữ nguyên MaKH, Lịch sử DAT_PHONG, Điểm thưởng, Hạng VIP, Blacklist)
                    maKhachHangLienKet = khachVangLaiCu.MaKH;
                    daDongBoHoSoCu = true;

                    if (string.IsNullOrWhiteSpace(khachVangLaiCu.HoTen))
                        khachVangLaiCu.HoTen = hoTenChuan;
                    if (string.IsNullOrWhiteSpace(khachVangLaiCu.SDT))
                        khachVangLaiCu.SDT = sdtChuan;
                    if (string.IsNullOrWhiteSpace(khachVangLaiCu.Email))
                        khachVangLaiCu.Email = emailChuan;
                    if (string.IsNullOrWhiteSpace(khachVangLaiCu.SoCCCD) && !string.IsNullOrEmpty(cccdChuan))
                        khachVangLaiCu.SoCCCD = cccdChuan;

                    _context.KHACH_HANG.Update(khachVangLaiCu);

                    _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                    {
                        MaNhatKy = BaoMatHelper.SinhMaNgauNhien("NK"),
                        TenDangNhap = tenDangNhapChuan,
                        HanhDong = "Liên kết hồ sơ khách vãng lai",
                        ChiTiet = $"Tài khoản mới '{tenDangNhapChuan}' tự động đồng bộ với hồ sơ khách hàng cũ {khachVangLaiCu.MaKH} ({khachVangLaiCu.HoTen} - SĐT: {sdtChuan}).",
                        ThoiGian = DateTime.Now
                    });
                }
                else
                {
                    // Không tìm thấy hồ sơ cũ phù hợp -> Tạo bản ghi Khách hàng mới
                    maKhachHangLienKet = BaoMatHelper.SinhMaNgauNhien("KH");
                    var khachHang = new KHACH_HANG
                    {
                        MaKH = maKhachHangLienKet,
                        HoTen = hoTenChuan,
                        SDT = sdtChuan,
                        Email = emailChuan,
                        SoCCCD = cccdChuan,
                        HangThanhVien = "Thành viên mới",
                        DiemThuong = 0,
                        Blacklist = "Không"
                    };
                    _context.KHACH_HANG.Add(khachHang);
                }

                // 2. Tạo bản ghi Tài khoản với mật khẩu đã băm chuẩn SHA-256 Base64 (Chờ xác thực OTP trước khi kích hoạt)
                string maTaiKhoanMoi = BaoMatHelper.SinhMaNgauNhien("TK");
                var taiKhoan = new TAI_KHOAN
                {
                    MaTaiKhoan = maTaiKhoanMoi,
                    KHACH_HANGMaKH = maKhachHangLienKet,
                    TenDangNhap = tenDangNhapChuan,
                    MatKhau = BaoMatHelper.BamMatKhauSHA256(Input.MatKhau),
                    VaiTro = HangSoHeThong.VaiTroKhachHang,
                    TrangThai = "Chờ xác thực"
                };
                _context.TAI_KHOAN.Add(taiKhoan);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                // 3. Khởi tạo phiên OTP hợp lệ trong Session (kèm cờ đồng bộ hồ sơ cũ để hiển thị thông báo sau khi kích hoạt)
                string generatedOtp = "123456"; // Giữ mã demo 123456 theo cấu hình đồ án
                string expIso = DateTime.UtcNow.AddMinutes(5).ToString("O");
                string linkedFlag = daDongBoHoSoCu ? "1" : "0";
                HttpContext.Session.SetString($"OTP_DATA_{tenDangNhapChuan}", $"{generatedOtp}|DangKy|{expIso}|0|{linkedFlag}");

                return RedirectToPage("/Auth/XacThucOTP", new
                {
                    Loai = "DangKy",
                    TaiKhoan = tenDangNhapChuan
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Lỗi hệ thống trong quá trình đăng ký tài khoản.");
                ThongBaoLoi = "Đã xảy ra lỗi hệ thống trong quá trình đăng ký. Vui lòng thử lại sau!";
                return Page();
            }
        }
    }
}
