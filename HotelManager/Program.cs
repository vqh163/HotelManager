using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// 1. Cấu hình kết nối CSDL SQL Server (Entity Framework Core Code-First)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Cấu hình Cookie Authentication tự code (KHÔNG dùng Identity mặc định)
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(options =>
{
    options.LoginPath = "/Auth/DangNhap";
    options.AccessDeniedPath = "/Index";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

    // Kiểm tra trạng thái tài khoản thực tế trong CSDL để lập tức thu hồi phiên nếu tài khoản bị Khóa/Xóa/Đổi quyền
    options.Events = new CookieAuthenticationEvents
    {
        OnValidatePrincipal = async context =>
        {
            try
            {
                var maTaiKhoan = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var vaiTroCookie = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;
                if (string.IsNullOrWhiteSpace(maTaiKhoan))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
                var taiKhoan = await db.TAI_KHOAN
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.MaTaiKhoan == maTaiKhoan);

                if (taiKhoan == null
                    || !string.Equals(taiKhoan.TrangThai?.Trim(), "Hoạt động", StringComparison.OrdinalIgnoreCase)
                    || !string.Equals((taiKhoan.VaiTro ?? HangSoHeThong.VaiTroKhachHang).Trim(), (vaiTroCookie ?? "").Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                }
            }
            catch
            {
                // Giữ an toàn nếu có lỗi kết nối tạm thời
            }
        }
    };
});

// 3. Kích hoạt Session phục vụ OTP và luồng xác thực
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// 4. Cấu hình Phân quyền tập trung theo Chính sách (Authorization Policies) cho toàn bộ thư mục/trang nội bộ
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(HangSoHeThong.PolicyQuanTri, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroQuanTri, HangSoHeThong.VaiTroQuanTriCu))
    .AddPolicy(HangSoHeThong.PolicyQuanLyCap, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc))
    .AddPolicy(HangSoHeThong.PolicyNhanSu, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc, HangSoHeThong.VaiTroQuanTri, HangSoHeThong.VaiTroQuanTriCu))
    .AddPolicy(HangSoHeThong.PolicyNoiBo, policy =>
        policy.RequireRole(
            HangSoHeThong.VaiTroQuanTri, HangSoHeThong.VaiTroQuanTriCu,
            HangSoHeThong.VaiTroGiamDoc, HangSoHeThong.VaiTroQuanLy,
            HangSoHeThong.VaiTroLeTan, HangSoHeThong.VaiTroBuongPhong, HangSoHeThong.VaiTroBuongPhongCu,
            HangSoHeThong.VaiTroKyThuat, HangSoHeThong.VaiTroKyThuatCu,
            HangSoHeThong.VaiTroThuNgan, HangSoHeThong.VaiTroPhucVu, HangSoHeThong.VaiTroDauBep,
            HangSoHeThong.VaiTroThuKho, HangSoHeThong.VaiTroSales, HangSoHeThong.VaiTroKeToan))
    .AddPolicy(HangSoHeThong.PolicyKho, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroThuKho, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc))
    .AddPolicy(HangSoHeThong.PolicyNhaHang, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroPhucVu, HangSoHeThong.VaiTroThuNgan, HangSoHeThong.VaiTroDauBep, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc))
    .AddPolicy(HangSoHeThong.PolicyThucDon, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroDauBep, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc))
    .AddPolicy(HangSoHeThong.PolicyThuNgan, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroThuNgan, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc))
    .AddPolicy(HangSoHeThong.PolicySoDoPhong, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc, HangSoHeThong.VaiTroLeTan, HangSoHeThong.VaiTroSales, HangSoHeThong.VaiTroBuongPhong, HangSoHeThong.VaiTroBuongPhongCu))
    .AddPolicy(HangSoHeThong.PolicyTienSanh, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroLeTan, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc))
    .AddPolicy(HangSoHeThong.PolicySuCo, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc, HangSoHeThong.VaiTroQuanTri, HangSoHeThong.VaiTroQuanTriCu, HangSoHeThong.VaiTroLeTan, HangSoHeThong.VaiTroBuongPhong, HangSoHeThong.VaiTroBuongPhongCu, HangSoHeThong.VaiTroKyThuat, HangSoHeThong.VaiTroKyThuatCu))
    .AddPolicy(HangSoHeThong.PolicyBuongPhong, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroBuongPhong, HangSoHeThong.VaiTroBuongPhongCu, HangSoHeThong.VaiTroLeTan, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc))
    .AddPolicy(HangSoHeThong.PolicyKhachHang, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroKhachHang))
    .AddPolicy(HangSoHeThong.PolicyHoSoNoiBo, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroLeTan, HangSoHeThong.VaiTroSales, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc))
    .AddPolicy(HangSoHeThong.PolicyDoiTacB2B, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroSales, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc, HangSoHeThong.VaiTroKeToan))
    .AddPolicy(HangSoHeThong.PolicySales, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroSales, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc))
    .AddPolicy(HangSoHeThong.PolicyThanhToan, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroKeToan, HangSoHeThong.VaiTroLeTan, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc))
    .AddPolicy(HangSoHeThong.PolicyBaoCao, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroGiamDoc, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroKeToan, HangSoHeThong.VaiTroSales))
    .AddPolicy(HangSoHeThong.PolicyXemAnhKyc, policy =>
        policy.RequireRole(HangSoHeThong.VaiTroLeTan, HangSoHeThong.VaiTroQuanLy, HangSoHeThong.VaiTroGiamDoc, HangSoHeThong.VaiTroQuanTri, HangSoHeThong.VaiTroQuanTriCu));

builder.Services.AddRazorPages(options =>
{
    // Khóa toàn bộ các thư mục nội bộ theo nguyên tắc Default-Deny
    options.Conventions.AuthorizeFolder("/QuanTriHeThong", HangSoHeThong.PolicyQuanTri);
    options.Conventions.AuthorizeFolder("/QuanLyNhanSu", HangSoHeThong.PolicyNhanSu);
    options.Conventions.AuthorizeFolder("/QuanLyKho", HangSoHeThong.PolicyKho);
    options.Conventions.AuthorizeFolder("/QuanLyNhaHang", HangSoHeThong.PolicyNhaHang);
    options.Conventions.AuthorizePage("/QuanLyNhaHang/QuanLyOrder", HangSoHeThong.PolicyThucDon);
    options.Conventions.AuthorizePage("/QuanLyNhaHang/QuanLyThucDon", HangSoHeThong.PolicyThucDon);
    options.Conventions.AuthorizePage("/QuanLyNhaHang/ThemMon", HangSoHeThong.PolicyQuanLyCap);
    options.Conventions.AuthorizePage("/QuanLyNhaHang/SuaMon", HangSoHeThong.PolicyQuanLyCap);
    options.Conventions.AuthorizePage("/QuanLyNhaHang/QuayThuNgan", HangSoHeThong.PolicyThuNgan);
    options.Conventions.AuthorizePage("/QuanLyNhaHang/LichSuHoaDon", HangSoHeThong.PolicyThuNgan);
    options.Conventions.AuthorizePage("/QuanLyNhaHang/ThemBan", HangSoHeThong.PolicyQuanLyCap);
    options.Conventions.AuthorizePage("/QuanLyNhaHang/SuaBan", HangSoHeThong.PolicyQuanLyCap);
    // Phân quyền tách bạch từng trang Thanh toán & Hóa đơn (tránh AuthorizeFolder chặn Khách hàng vào ThanhToanKhachHang)
    options.Conventions.AuthorizePage("/QuanLyThanhToanVaHoaDon/QuanLyHoaDon", HangSoHeThong.PolicyThanhToan);
    options.Conventions.AuthorizePage("/QuanLyThanhToanVaHoaDon/QuanLyThanhToan", HangSoHeThong.PolicyThanhToan);
    options.Conventions.AuthorizePage("/QuanLyThanhToanVaHoaDon/QuanLyGiaoDich", HangSoHeThong.PolicyThanhToan);
    options.Conventions.AuthorizePage("/QuanLyThanhToanVaHoaDon/QuanLyTienCoc", HangSoHeThong.PolicyThanhToan);
    options.Conventions.AuthorizePage("/QuanLyThanhToanVaHoaDon/XuatHoaDonGTGT", HangSoHeThong.PolicyThanhToan);
    options.Conventions.AuthorizePage("/QuanLyThanhToanVaHoaDon/ThanhToanKhachHang", HangSoHeThong.PolicyKhachHang);
    options.Conventions.AuthorizeFolder("/QuanLyBaoCaoThongKe", HangSoHeThong.PolicyBaoCao);
    options.Conventions.AuthorizeFolder("/QuanLyLichCaNhan", HangSoHeThong.PolicyNoiBo);
    // Phân quyền chi tiết cho thư mục Quản lý Hồ sơ Khách hàng & Đối tác (UC_05)
    options.Conventions.AuthorizePage("/QuanLyHoSo/HoSoKhachHang", HangSoHeThong.PolicyKhachHang);
    options.Conventions.AuthorizePage("/QuanLyHoSo/DanhGiaKhieuNai", HangSoHeThong.PolicyKhachHang);
    options.Conventions.AuthorizePage("/QuanLyHoSo/QuanLyKhachHang", HangSoHeThong.PolicyHoSoNoiBo);
    options.Conventions.AuthorizePage("/QuanLyHoSo/QuanLyDanhGiaKhieuNai", HangSoHeThong.PolicyHoSoNoiBo);
    options.Conventions.AuthorizePage("/QuanLyHoSo/ChatHoTro", HangSoHeThong.PolicyHoSoNoiBo);
    options.Conventions.AuthorizePage("/QuanLyHoSo/QuanLyDoiTacB2B", HangSoHeThong.PolicyDoiTacB2B);
    options.Conventions.AuthorizeFolder("/QuanLySales", HangSoHeThong.PolicySales);
    options.Conventions.AllowAnonymousToPage("/QuanLyHoSo/ChatKhachHangApi");
    options.Conventions.AuthorizeFolder("/QuanLyTienSanh", HangSoHeThong.PolicyTienSanh);
    options.Conventions.AuthorizeFolder("/QuanLySuCo", HangSoHeThong.PolicySuCo);

    // Phân quyền chi tiết cho thư mục Quản lý Sơ đồ phòng & Đặt phòng
    options.Conventions.AuthorizePage("/QuanLySoDoPhong/QuanLyDSPhong", HangSoHeThong.PolicyQuanLyCap);
    options.Conventions.AuthorizePage("/QuanLySoDoPhong/ThemPhong", HangSoHeThong.PolicyQuanLyCap);
    options.Conventions.AuthorizePage("/QuanLySoDoPhong/SuaPhong", HangSoHeThong.PolicyQuanLyCap);
    options.Conventions.AuthorizePage("/QuanLySoDoPhong/CapNhatTrangThai", HangSoHeThong.PolicyBuongPhong);
    options.Conventions.AuthorizePage("/QuanLySoDoPhong/SoDoPhong", HangSoHeThong.PolicySoDoPhong);
    // Cho phép khách vãng lai xem chi tiết phòng; việc xác nhận đặt phòng (POST) vẫn bắt buộc đăng nhập
    options.Conventions.AllowAnonymousToPage("/QuanLySoDoPhong/DatPhong");
    options.Conventions.AuthorizePage("/QuanLySoDoPhong/LichSuDatPhong");
    options.Conventions.AuthorizePage("/QuanLySoDoPhong/XacNhanDatPhong");
    options.Conventions.AuthorizePage("/QuanLySoDoPhong/HoaDonCheckout");
    options.Conventions.AuthorizePage("/Auth/CaiDatTaiKhoan");
    options.Conventions.AuthorizePage("/Shared/ThongBaoApi");
    options.Conventions.AllowAnonymousToPage("/QuanLySoDoPhong/TimPhong");
});

var app = builder.Build();

// 5. Đồng bộ dữ liệu cũ từ các file phẳng (.txt / .json) vào SQL Server bằng LINQ (chạy 1 lần duy nhất)
DongBoDuLieuCuVaoCSDL(app);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// 6. Middleware Bảo mật: Xác thực trước khi phục vụ tệp tĩnh để bảo vệ thư mục ảnh CCCD/KYC
app.UseAuthentication();

// Chặn truy cập công khai vào ảnh CCCD/Hộ chiếu khách hàng (/uploads/kyc/*)
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/uploads/kyc", StringComparison.OrdinalIgnoreCase))
    {
        if (context.User?.Identity == null || !context.User.Identity.IsAuthenticated)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        bool duocPhepXem = context.User.IsInRole(HangSoHeThong.VaiTroLeTan)
            || context.User.IsInRole(HangSoHeThong.VaiTroQuanLy)
            || context.User.IsInRole(HangSoHeThong.VaiTroGiamDoc)
            || context.User.IsInRole(HangSoHeThong.VaiTroQuanTri);

        if (!duocPhepXem)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }
    await next();
});

app.UseStaticFiles();
app.UseAuthorization();
app.UseSession();

app.MapRazorPages();
app.Run();

// =========================================================================
// HÀM ĐỒNG BỘ DỮ LIỆU CŨ TỪ TỆP PHẲNG (.txt, .json) VÀO SQL SERVER BẰNG LINQ
// =========================================================================
static void DongBoDuLieuCuVaoCSDL(WebApplication app)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();

        if (!db.Database.CanConnect()) return;

        // A. Đồng bộ nhanvien_meta.txt -> NHAN_VIEN (CHUC_VUMaChucVu, LuongCoBan)
        string nvMetaPath = Path.Combine(env.ContentRootPath, "nhanvien_meta.txt");
        if (File.Exists(nvMetaPath))
        {
            var chucVus = db.CHUC_VU.AsNoTracking().ToList();
            var nhanViens = db.NHAN_VIEN.ToList();
            var lines = File.ReadAllLines(nvMetaPath, Encoding.UTF8);

            foreach (var rawLine in lines)
            {
                if (string.IsNullOrWhiteSpace(rawLine)) continue;
                var parts = rawLine.Split('|');
                if (parts.Length < 2) continue;

                string maNV = parts[0].Trim();
                string tenChucVu = SuaLoiMaHoaTiengViet(parts[1].Trim());
                var nv = nhanViens.FirstOrDefault(n => n.MaNV == maNV);
                if (nv == null) continue;

                if (string.IsNullOrWhiteSpace(nv.CHUC_VUMaChucVu))
                {
                    var cv = chucVus.FirstOrDefault(c =>
                        string.Equals(c.TenChucVu?.Trim(), tenChucVu, StringComparison.OrdinalIgnoreCase));
                    if (cv != null) nv.CHUC_VUMaChucVu = cv.MaChucVu;
                }

                if (!nv.LuongCoBan.HasValue && parts.Length >= 3 &&
                    decimal.TryParse(parts[2].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal luong))
                {
                    nv.LuongCoBan = luong;
                }
            }
            db.SaveChanges();
            File.Move(nvMetaPath, nvMetaPath + ".imported", overwrite: true);
        }

        // B. Đồng bộ menu_data.json -> DICH_VU (MoTa, CanhBaoDiUng, ConMon)
        string menuJsonPath = Path.Combine(env.ContentRootPath, "menu_data.json");
        if (File.Exists(menuJsonPath))
        {
            var json = File.ReadAllText(menuJsonPath, Encoding.UTF8);
            using var doc = JsonDocument.Parse(json);
            var dichVus = db.DICH_VU.ToList();

            if (doc.RootElement.TryGetProperty("DuLieu", out var duLieuProp))
            {
                foreach (var kv in duLieuProp.EnumerateObject())
                {
                    var dv = dichVus.FirstOrDefault(d => d.MaDichVu == kv.Name);
                    if (dv != null && kv.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                        dv.ConMon = kv.Value.GetBoolean();
                }
            }
            if (doc.RootElement.TryGetProperty("MoTaDict", out var moTaProp))
            {
                foreach (var kv in moTaProp.EnumerateObject())
                {
                    var dv = dichVus.FirstOrDefault(d => d.MaDichVu == kv.Name);
                    if (dv != null && string.IsNullOrWhiteSpace(dv.MoTa))
                        dv.MoTa = kv.Value.GetString();
                }
            }
            if (doc.RootElement.TryGetProperty("DiUngDict", out var diUngProp))
            {
                foreach (var kv in diUngProp.EnumerateObject())
                {
                    var dv = dichVus.FirstOrDefault(d => d.MaDichVu == kv.Name);
                    if (dv != null && string.IsNullOrWhiteSpace(dv.CanhBaoDiUng))
                        dv.CanhBaoDiUng = kv.Value.GetString();
                }
            }
            db.SaveChanges();
            File.Move(menuJsonPath, menuJsonPath + ".imported", overwrite: true);
        }

        // C. Giữ nguyên lichsu_nhapxuat_meta.txt cho phân hệ UC_09 (BaoCaoTieuHaoKho / QuanLyNhapKho / QuanLyXuatKho / KiemKeKho)
        // Không di chuyển file này sang .imported để tránh mất lịch sử hiển thị trên giao diện kho.

        // D. Đồng bộ lichsu_kiemke_meta.txt -> BIEN_BAN_KIEM_KE
        string kiemKePath = Path.Combine(env.ContentRootPath, "lichsu_kiemke_meta.txt");
        if (File.Exists(kiemKePath))
        {
            var maDaCo = db.BIEN_BAN_KIEM_KE.AsNoTracking().Select(b => b.MaBienBan).ToHashSet();
            var lines = File.ReadAllLines(kiemKePath, Encoding.UTF8);
            foreach (var rawLine in lines)
            {
                var p = rawLine.Split('|');
                if (p.Length < 9) continue;
                string maBB = p[0].Trim();
                if (maDaCo.Contains(maBB)) continue;

                int.TryParse(p[4], out int tongMH);
                int.TryParse(p[5], out int soLech);
                decimal.TryParse(p[6], NumberStyles.Any, CultureInfo.InvariantCulture, out decimal giaTri);
                DateTime.TryParse(p[8], out DateTime tg);

                db.BIEN_BAN_KIEM_KE.Add(new BIEN_BAN_KIEM_KE
                {
                    MaBienBan = maBB,
                    KyKiemKe = SuaLoiMaHoaTiengViet(p[1].Trim()),
                    PhamViKho = SuaLoiMaHoaTiengViet(p[2].Trim()),
                    NguoiKiemKe = SuaLoiMaHoaTiengViet(p[3].Trim()),
                    TongMatHang = tongMH,
                    SoMatHangLech = soLech,
                    GiaTriChenhLech = giaTri,
                    GhiChu = SuaLoiMaHoaTiengViet(p[7].Trim()),
                    ThoiGian = tg == default ? DateTime.Now : tg
                });
                maDaCo.Add(maBB);
            }
            db.SaveChanges();
            File.Move(kiemKePath, kiemKePath + ".imported", overwrite: true);
        }

        // E. Trích xuất bổ sung NHAN_VIENMaNV cho các bản ghi LICH_LAM_VIEC cũ chưa có cột MaNV
        var lichChuaCoMaNV = db.LICH_LAM_VIEC
            .Where(l => string.IsNullOrEmpty(l.NHAN_VIENMaNV) && !string.IsNullOrEmpty(l.GhiChu))
            .ToList();
        if (lichChuaCoMaNV.Any())
        {
            foreach (var lich in lichChuaCoMaNV)
            {
                string gc = lich.GhiChu ?? string.Empty;
                int openParen = gc.IndexOf('(');
                int closeParen = openParen >= 0 ? gc.IndexOf(')', openParen) : -1;
                if (openParen >= 0 && closeParen > openParen + 1)
                {
                    string candidate = gc.Substring(openParen + 1, closeParen - openParen - 1).Trim();
                    if (candidate.StartsWith("NV", StringComparison.OrdinalIgnoreCase) && candidate.Length <= 20)
                    {
                        lich.NHAN_VIENMaNV = candidate;
                    }
                }
            }
            db.SaveChanges();
        }

        // F. Chuẩn hóa TrangThaiThanhToan cho các HOA_DON_NHA_HANG cũ
        var hdNhaHangCu = db.HOA_DON_NHA_HANG
            .Where(h => string.IsNullOrEmpty(h.TrangThaiThanhToan))
            .ToList();
        if (hdNhaHangCu.Any())
        {
            foreach (var hd in hdNhaHangCu)
            {
                string httt = (hd.HinhThucThanhToan ?? string.Empty).Trim();
                if (httt.Equals("Đã Thanh Toán", StringComparison.OrdinalIgnoreCase))
                    hd.TrangThaiThanhToan = HangSoHeThong.HoaDonNHDaThanhToan;
                else if (httt.Equals("Chờ Thanh Toán", StringComparison.OrdinalIgnoreCase))
                    hd.TrangThaiThanhToan = HangSoHeThong.HoaDonNHChoThanhToan;
                else
                    hd.TrangThaiThanhToan = HangSoHeThong.HoaDonNHDangPhucVu;
            }
            db.SaveChanges();
        }

        // G. Tự động khởi tạo Thực đơn Nhà hàng mẫu (đầy đủ 4 nhóm Khai vị / Món chính / Tráng miệng / Đồ uống)
        // nếu bảng DICH_VU chưa có món ăn nhà hàng nào (chỉ có Minibar/Phụ thu)
        bool daCoMonNhaHang = db.DICH_VU.AsNoTracking()
            .Any(d => d.LoaiDichVu == null || !HangSoHeThong.LoaiDichVuKhongPhaiNhaHang.Contains(d.LoaiDichVu));
        if (!daCoMonNhaHang)
        {
            var thucDonMau = new[]
            {
                new DICH_VU { MaDichVu = "MN_KV01", TenDichVu = "Salad Cá Hồi Sốt Chanh Dây", LoaiDichVu = "Khai vị", DonGia = 145000m, DonViTinh = "Phần", MoTa = "Cá hồi Na Uy áp chảo, rau mầm hữu cơ, sốt chanh dây tươi.", CanhBaoDiUng = "Hải sản (Cá hồi)", ConMon = true, HinhAnh = "https://images.unsplash.com/photo-1546069901-ba9599a7e63c?w=400&q=80" },
                new DICH_VU { MaDichVu = "MN_KV02", TenDichVu = "Súp Bí Đỏ Kem Tươi & Bánh Mì Bơ Tỏi", LoaiDichVu = "Khai vị", DonGia = 95000m, DonViTinh = "Phần", MoTa = "Bí đỏ nghiền mịn nấu cùng kem tươi béo nhẹ, kèm bánh mì nướng.", CanhBaoDiUng = "Sữa, Gluten", ConMon = true, HinhAnh = "https://images.unsplash.com/photo-1547592166-23ac45744acd?w=400&q=80" },
                new DICH_VU { MaDichVu = "MN_MC01", TenDichVu = "Bò Bít Tết Úc Sốt Tiêu Đen", LoaiDichVu = "Món chính", DonGia = 380000m, DonViTinh = "Phần", MoTa = "Thăn nội bò Úc 250g nướng vừa chín tới, khoai tây nghiền & măng tây.", CanhBaoDiUng = "Sữa (Bơ)", ConMon = true, HinhAnh = "https://images.unsplash.com/photo-1558030006-450675393462?w=400&q=80" },
                new DICH_VU { MaDichVu = "MN_MC02", TenDichVu = "Cơm Chiên Hải Sản Hoàng Gia", LoaiDichVu = "Món chính", DonGia = 185000m, DonViTinh = "Phần", MoTa = "Tôm sú, mực ống, trứng gà ta chiên giòn thơm lừng kiểu Á.", CanhBaoDiUng = "Hải sản có vỏ, Trứng", ConMon = true, HinhAnh = "https://images.unsplash.com/photo-1603133872878-684f208fb84b?w=400&q=80" },
                new DICH_VU { MaDichVu = "MN_MC03", TenDichVu = "Mì Ý Hải Sản Sốt Kem Nấm Truffle", LoaiDichVu = "Món chính", DonGia = 240000m, DonViTinh = "Phần", MoTa = "Mì Spaghetti al dente hòa quyện sốt kem nấm Truffle & tôm mực tươi.", CanhBaoDiUng = "Hải sản, Sữa, Gluten", ConMon = true, HinhAnh = "https://images.unsplash.com/photo-1563379926898-05f4575a45d8?w=400&q=80" },
                new DICH_VU { MaDichVu = "MN_MC04", TenDichVu = "Phở Bò Wagyu Đặc Biệt Grand Horizon", LoaiDichVu = "Món chính", DonGia = 165000m, DonViTinh = "Tô", MoTa = "Nước dùng ninh xương 24 giờ, thịt bò Wagyu mềm tan & rau thơm.", CanhBaoDiUng = "", ConMon = true, HinhAnh = "https://images.unsplash.com/photo-1582878826629-29b7ad1cdc43?w=400&q=80" },
                new DICH_VU { MaDichVu = "MN_TM01", TenDichVu = "Bánh Tiramisu Ý Cổ Điển", LoaiDichVu = "Tráng miệng", DonGia = 110000m, DonViTinh = "Phần", MoTa = "Phô mai Mascarpone, cà phê Espresso nguyên chất và bột cacao đắng.", CanhBaoDiUng = "Sữa, Trứng, Gluten", ConMon = true, HinhAnh = "https://images.unsplash.com/photo-1571877227200-a0d98ea607e9?w=400&q=80" },
                new DICH_VU { MaDichVu = "MN_TM02", TenDichVu = "Panna Cotta Dâu Tây Tươi", LoaiDichVu = "Tráng miệng", DonGia = 85000m, DonViTinh = "Phần", MoTa = "Kem sữa tươi thanh mát phủ mứt dâu tây Đà Lạt.", CanhBaoDiUng = "Sữa", ConMon = true, HinhAnh = "https://images.unsplash.com/photo-1488477181946-6428a0291777?w=400&q=80" },
                new DICH_VU { MaDichVu = "MN_DU01", TenDichVu = "Nước Ép Cam Tươi Nguyên Chất", LoaiDichVu = "Đồ uống", DonGia = 65000m, DonViTinh = "Ly", MoTa = "Cam tươi ép nguyên chất 100%, không đường hóa học.", CanhBaoDiUng = "", ConMon = true, HinhAnh = "https://images.unsplash.com/photo-1600271886742-f049cd451bba?w=400&q=80" },
                new DICH_VU { MaDichVu = "MN_DU02", TenDichVu = "Cà Phê Cappuccino Ý", LoaiDichVu = "Đồ uống", DonGia = 75000m, DonViTinh = "Tách", MoTa = "Hạt Arabica rang mộc kết hợp bọt sữa tươi đánh mịn.", CanhBaoDiUng = "Sữa", ConMon = true, HinhAnh = "https://images.unsplash.com/photo-1572442388796-11668a67e53d?w=400&q=80" }
            };

            foreach (var mon in thucDonMau)
            {
                if (!db.DICH_VU.Any(d => d.MaDichVu == mon.MaDichVu))
                {
                    db.DICH_VU.Add(mon);
                }
            }
            db.SaveChanges();
        }

        // H. Tự động khởi tạo 5 mã Khuyến mãi / Voucher nền tảng nếu bảng KHUYEN_MAI còn trống
        if (!db.KHUYEN_MAI.AsNoTracking().Any())
        {
            var today = DateTime.Today;
            var khuyenMaiMau = new[]
            {
                new KHUYEN_MAI
                {
                    MaKhuyenMai = "KM_HOLIDAY10",
                    MaCode = "HOLIDAY2024",
                    TenChuongTrinh = "Ưu đãi Lễ Hội Grand Horizon (-10%)",
                    PhamViApDung = "Tất cả",
                    LoaiGiam = "Phần trăm",
                    GiaTriGiam = 10m,
                    GiamToiDa = 500000m,
                    DonToiThieu = 0m,
                    NgayBatDau = today.AddDays(-7),
                    NgayKetThuc = today.AddYears(1),
                    SoLuongToiDa = 500,
                    DaSuDung = 0,
                    TrangThai = "Hoạt động",
                    MoTa = "Áp dụng cho cả Đặt phòng và Nhà hàng, giảm tối đa 500.000 VNĐ.",
                    NguoiTao = "Hệ thống",
                    ThoiGianTao = DateTime.Now
                },
                new KHUYEN_MAI
                {
                    MaKhuyenMai = "KM_VIP10",
                    MaCode = "VIP10",
                    TenChuongTrinh = "Voucher Khách Hàng Thân Thiết (-10%)",
                    PhamViApDung = "Tất cả",
                    LoaiGiam = "Phần trăm",
                    GiaTriGiam = 10m,
                    GiamToiDa = 1000000m,
                    DonToiThieu = 0m,
                    NgayBatDau = today.AddDays(-7),
                    NgayKetThuc = today.AddYears(1),
                    SoLuongToiDa = 300,
                    DaSuDung = 0,
                    TrangThai = "Hoạt động",
                    MoTa = "Dành cho khách VIP đặt phòng trực tiếp hoặc dùng bữa tại nhà hàng.",
                    NguoiTao = "Hệ thống",
                    ThoiGianTao = DateTime.Now
                },
                new KHUYEN_MAI
                {
                    MaKhuyenMai = "KM_VIP20",
                    MaCode = "VIP20",
                    TenChuongTrinh = "Tri ân Hội Viên Kim Cương (-20%)",
                    PhamViApDung = "Nhà hàng",
                    LoaiGiam = "Phần trăm",
                    GiaTriGiam = 20m,
                    GiamToiDa = 800000m,
                    DonToiThieu = 300000m,
                    NgayBatDau = today.AddDays(-7),
                    NgayKetThuc = today.AddYears(1),
                    SoLuongToiDa = 100,
                    DaSuDung = 0,
                    TrangThai = "Hoạt động",
                    MoTa = "Giảm 20% hóa đơn nhà hàng từ 300.000 VNĐ.",
                    NguoiTao = "Hệ thống",
                    ThoiGianTao = DateTime.Now
                },
                new KHUYEN_MAI
                {
                    MaKhuyenMai = "KM_GIAM50K",
                    MaCode = "GIAM50K",
                    TenChuongTrinh = "Voucher Tiền Mặt Nhà Hàng (-50.000đ)",
                    PhamViApDung = "Nhà hàng",
                    LoaiGiam = "Số tiền",
                    GiaTriGiam = 50000m,
                    GiamToiDa = null,
                    DonToiThieu = 150000m,
                    NgayBatDau = today.AddDays(-7),
                    NgayKetThuc = today.AddYears(1),
                    SoLuongToiDa = 200,
                    DaSuDung = 0,
                    TrangThai = "Hoạt động",
                    MoTa = "Giảm trực tiếp 50.000 VNĐ cho hóa đơn ẩm thực từ 150.000 VNĐ.",
                    NguoiTao = "Hệ thống",
                    ThoiGianTao = DateTime.Now
                },
                new KHUYEN_MAI
                {
                    MaKhuyenMai = "KM_DOAN15",
                    MaCode = "DOANB2B15",
                    TenChuongTrinh = "Ưu đãi Khách Đoàn & Hội Nghị (-15%)",
                    PhamViApDung = "Phòng",
                    LoaiGiam = "Phần trăm",
                    GiaTriGiam = 15m,
                    GiamToiDa = 5000000m,
                    DonToiThieu = 2000000m,
                    NgayBatDau = today.AddDays(-7),
                    NgayKetThuc = today.AddYears(1),
                    SoLuongToiDa = 100,
                    DaSuDung = 0,
                    TrangThai = "Hoạt động",
                    MoTa = "Dành riêng cho booking phòng Khách đoàn / Đối tác B2B từ 2.000.000 VNĐ.",
                    NguoiTao = "Hệ thống",
                    ThoiGianTao = DateTime.Now
                }
            };
            db.KHUYEN_MAI.AddRange(khuyenMaiMau);
            db.SaveChanges();
        }
    }
    catch
    {
        // Bỏ qua lỗi nếu DB chưa chạy Migration trong lần đầu khởi động
    }
}

static string SuaLoiMaHoaTiengViet(string text)
{
    if (string.IsNullOrEmpty(text)) return text;
    if (text.Contains("Ã") || text.Contains("á»") || text.Contains("Ä"))
    {
        try
        {
            byte[] latinBytes = Encoding.GetEncoding("ISO-8859-1").GetBytes(text);
            string fixedText = Encoding.UTF8.GetString(latinBytes);
            if (!fixedText.Contains('\uFFFD')) return fixedText;
        }
        catch { }
    }
    return text;
}
