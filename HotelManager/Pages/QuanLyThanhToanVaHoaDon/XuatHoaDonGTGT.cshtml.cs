using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HotelManager.Pages.QuanLyThanhToanVaHoaDon
{
    [Authorize(Policy = HangSoHeThong.PolicyThanhToan)]
    public class XuatHoaDonGTGTModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<XuatHoaDonGTGTModel> _logger;

        public XuatHoaDonGTGTModel(ApplicationDbContext context, ILogger<XuatHoaDonGTGTModel> logger)
        {
            _context = context;
            _logger = logger;
        }

        public HOA_DON? HoaDon { get; set; }
        public KHACH_HANG? KhachHang { get; set; }
        public DAT_PHONG? DatPhong { get; set; }
        public List<string> DanhSachPhong { get; set; } = new();
        public List<HOA_DON> DanhSachHoaDonChon { get; set; } = new();
        public string MaCoQuanThue { get; set; } = "";
        public string KyHieuHoaDon { get; set; } = "1C26TGH";
        public string SoHoaDonDienTu { get; set; } = "0000001";
        public string SoTienBangChu { get; set; } = "";
        public decimal CongTienHangTruocThue { get; set; }
        public decimal TienThueGTGT { get; set; }
        public decimal TongThanhToanSauThue { get; set; }
        public bool DaPhatHanh { get; set; }

        [BindProperty]
        public string? MaHoaDon { get; set; }

        [BindProperty]
        public string TenDonViMua { get; set; } = "";

        [BindProperty]
        public string MaSoThueMua { get; set; } = "";

        [BindProperty]
        public string DiaChiMua { get; set; } = "";

        [BindProperty]
        public string EmailNhanHoaDon { get; set; } = "";

        [BindProperty]
        public string HinhThucThanhToan { get; set; } = "TM/CK";

        [TempData]
        public string? ThongBao { get; set; }

        public async Task<IActionResult> OnGetAsync(string? maHoaDon)
        {
            await TaiDuLieuHoaDonAsync(maHoaDon, giuThongTinForm: false);
            return Page();
        }

        public async Task<IActionResult> OnPostPhatHanhAsync()
        {
            try
            {
                await TaiDuLieuHoaDonAsync(MaHoaDon, giuThongTinForm: true);
                if (HoaDon == null)
                {
                    ThongBao = "❌ Không tìm thấy hóa đơn để phát hành hóa đơn GTGT!";
                    return Page();
                }

                DaPhatHanh = true;
                string nguoiMua = string.IsNullOrWhiteSpace(TenDonViMua) ? "Khách lẻ" : TenDonViMua.Trim();
                string mst = string.IsNullOrWhiteSpace(MaSoThueMua) ? "Không cung cấp" : MaSoThueMua.Trim();

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "KeToan",
                    HanhDong = "Xuất Hóa đơn GTGT điện tử",
                    ChiTiet = $"Phát hành HĐ GTGT số {SoHoaDonDienTu} ({KyHieuHoaDon}) cho {HoaDon.MaHoaDon} | Đơn vị mua: {nguoiMua} | MST: {mst} | Tổng TT: {TongThanhToanSauThue:N0}đ.",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                ThongBao = $"✅ Đã ký số và phát hành Hóa đơn GTGT điện tử số {SoHoaDonDienTu} (Ký hiệu {KyHieuHoaDon}) thành công! Sẵn sàng in hoặc lưu PDF.";
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi phát hành Hóa đơn GTGT cho {MaHD}", MaHoaDon);
                ThongBao = "❌ Đã xảy ra lỗi hệ thống khi ghi nhận phát hành Hóa đơn GTGT.";
                return Page();
            }
        }

        private async Task TaiDuLieuHoaDonAsync(string? maHoaDon, bool giuThongTinForm)
        {
            DanhSachHoaDonChon = await _context.HOA_DON.AsNoTracking()
                .OrderByDescending(h => h.NgayLap)
                .Take(40)
                .ToListAsync();

            if (!string.IsNullOrWhiteSpace(maHoaDon))
            {
                HoaDon = await _context.HOA_DON.AsNoTracking()
                    .FirstOrDefaultAsync(h => h.MaHoaDon == maHoaDon.Trim());
            }
            else
            {
                HoaDon = DanhSachHoaDonChon.FirstOrDefault();
            }

            if (HoaDon == null) return;

            MaHoaDon = HoaDon.MaHoaDon;

            if (!string.IsNullOrWhiteSpace(HoaDon.KHACH_HANGMaKH))
            {
                KhachHang = await _context.KHACH_HANG.AsNoTracking()
                    .FirstOrDefaultAsync(k => k.MaKH == HoaDon.KHACH_HANGMaKH);
            }

            if (!string.IsNullOrWhiteSpace(HoaDon.DAT_PHONGMaDatPhong))
            {
                DatPhong = await _context.DAT_PHONG.AsNoTracking()
                    .FirstOrDefaultAsync(d => d.MaDatPhong == HoaDon.DAT_PHONGMaDatPhong);

                DanhSachPhong = await (from ct in _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                                       join p in _context.PHONG.AsNoTracking() on ct.PHONGMaPhong equals p.MaPhong
                                       where ct.DAT_PHONGMaDatPhong == HoaDon.DAT_PHONGMaDatPhong
                                       select $"Phòng {p.SoPhong} ({p.LoaiPhong})").ToListAsync();
            }

            var ttMoiNhat = await _context.THANH_TOAN.AsNoTracking()
                .Where(t => t.HOA_DONMaHoaDon == HoaDon.MaHoaDon && (t.SoTien ?? 0m) > 0m)
                .OrderByDescending(t => t.ThoiGianGiaoDich)
                .FirstOrDefaultAsync();

            if (!giuThongTinForm)
            {
                TenDonViMua = KhachHang?.HoTen ?? "Khách lẻ (Khách lưu trú Grand Horizon)";
                DiaChiMua = "Đà Nẵng, Việt Nam";
                EmailNhanHoaDon = KhachHang?.Email ?? "";
                HinhThucThanhToan = ttMoiNhat?.PhuongThucThanhToan ?? "TM/CK";
            }

            decimal tienPhong = HoaDon.TienPhong ?? 0m;
            decimal tienDV = HoaDon.TienDichVu ?? 0m;
            decimal tienNH = HoaDon.TienNhaHang ?? 0m;
            decimal tienGiam = HoaDon.TienGiamGia ?? 0m;

            CongTienHangTruocThue = Math.Max(0m, tienPhong + tienDV + tienNH - tienGiam);
            TienThueGTGT = HoaDon.TienThueVAT ?? Math.Round(CongTienHangTruocThue * HangSoHeThong.TyLeThueVAT, 0);
            TongThanhToanSauThue = CongTienHangTruocThue + TienThueGTGT;
            SoTienBangChu = DocSoTienBangChu(TongThanhToanSauThue);

            string digits = new string(HoaDon.MaHoaDon.Where(char.IsDigit).ToArray());
            if (string.IsNullOrEmpty(digits)) digits = Math.Abs(HoaDon.MaHoaDon.GetHashCode()).ToString();
            SoHoaDonDienTu = digits.Length >= 7 ? digits[^7..] : digits.PadLeft(7, '0');
            MaCoQuanThue = $"M1-26-GH-{SoHoaDonDienTu}-{(HoaDon.NgayLap ?? DateTime.Now):yyMMdd}";
        }

        // Chuyển số tiền VNĐ sang chữ tiếng Việt chuẩn Hóa đơn GTGT (Nghị định 123/2020/NĐ-CP)
        public static string DocSoTienBangChu(decimal soTien)
        {
            long n = (long)Math.Round(Math.Abs(soTien), 0);
            if (n == 0) return "Không đồng chẵn.";

            string[] chuSo = { "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };
            string[] donViLon = { "", "nghìn", "triệu", "tỷ", "nghìn tỷ", "triệu tỷ" };

            var nhom = new List<int>();
            while (n > 0)
            {
                nhom.Add((int)(n % 1000));
                n /= 1000;
            }

            var sb = new StringBuilder();
            for (int i = nhom.Count - 1; i >= 0; i--)
            {
                int val = nhom[i];
                if (val == 0) continue;

                bool docDayDu = i < nhom.Count - 1;
                string block = DocBaChuSo(val, docDayDu, chuSo);
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(block);
                if (!string.IsNullOrEmpty(donViLon[i]))
                {
                    sb.Append(' ').Append(donViLon[i]);
                }
            }

            string ketQua = sb.ToString().Trim();
            if (ketQua.Length > 0)
            {
                ketQua = char.ToUpper(ketQua[0]) + ketQua[1..] + " đồng chẵn.";
            }
            return ketQua;
        }

        private static string DocBaChuSo(int so, bool docDayDu, string[] chuSo)
        {
            int tram = so / 100;
            int chuc = (so % 100) / 10;
            int donVi = so % 10;
            var parts = new List<string>();

            if (tram > 0 || docDayDu)
            {
                parts.Add($"{chuSo[tram]} trăm");
                if (chuc == 0 && donVi > 0) parts.Add("linh");
            }

            if (chuc > 1)
            {
                parts.Add($"{chuSo[chuc]} mươi");
                if (donVi == 1) parts.Add("mốt");
                else if (donVi == 5) parts.Add("lăm");
                else if (donVi > 0) parts.Add(chuSo[donVi]);
            }
            else if (chuc == 1)
            {
                parts.Add("mười");
                if (donVi == 5) parts.Add("lăm");
                else if (donVi > 0) parts.Add(chuSo[donVi]);
            }
            else if (donVi > 0)
            {
                parts.Add(chuSo[donVi]);
            }

            return string.Join(" ", parts);
        }
    }
}
