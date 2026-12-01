using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using HotelManager.Data;
using HotelManager.Helpers;
using HotelManager.Models;

namespace HotelManager.Pages.Shared
{
    /// <summary>
    /// API tập trung tổng hợp toàn bộ thông báo nghiệp vụ thời gian thực theo từng vai trò
    /// phục vụ Chuông thông báo toàn hệ thống trên Topbar của mọi tài khoản.
    /// </summary>
    [Authorize]
    public class ThongBaoApiModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public ThongBaoApiModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public class ThongBaoItemDto
        {
            public string Id { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string Title { get; set; } = string.Empty;
            public string Detail { get; set; } = string.Empty;
            public string TimeText { get; set; } = string.Empty;
            public DateTime SortTime { get; set; } = DateTime.Now;
            public string Icon { get; set; } = "bi-bell-fill";
            public string Color { get; set; } = "primary";
            public string Url { get; set; } = "#";
            public string ActionType { get; set; } = string.Empty; // "", "duyet_don", "mark_don_read", "open_chat"
            public int? DonId { get; set; }
            public bool IsUrgent { get; set; } = false;
        }

        private bool IsManager => User.IsInRole(HangSoHeThong.VaiTroQuanLy) || User.IsInRole(HangSoHeThong.VaiTroGiamDoc);
        private bool IsFrontDesk => User.IsInRole(HangSoHeThong.VaiTroLeTan) || IsManager;
        private bool IsHousekeeping => User.IsInRole(HangSoHeThong.VaiTroBuongPhong) || User.IsInRole(HangSoHeThong.VaiTroBuongPhongCu);
        private bool IsTechnical => User.IsInRole(HangSoHeThong.VaiTroKyThuat) || User.IsInRole(HangSoHeThong.VaiTroKyThuatCu);
        private bool IsSales => User.IsInRole(HangSoHeThong.VaiTroSales);
        private bool IsAccounting => User.IsInRole(HangSoHeThong.VaiTroKeToan);
        private bool IsWarehouse => User.IsInRole(HangSoHeThong.VaiTroThuKho);
        private bool IsChef => User.IsInRole(HangSoHeThong.VaiTroDauBep);
        private bool IsWaiter => User.IsInRole(HangSoHeThong.VaiTroPhucVu);
        private bool IsCashier => User.IsInRole(HangSoHeThong.VaiTroThuNgan);
        private bool IsAdmin => User.IsInRole(HangSoHeThong.VaiTroQuanTri) || User.IsInRole(HangSoHeThong.VaiTroQuanTriCu);
        private bool IsCustomer => User.IsInRole(HangSoHeThong.VaiTroKhachHang);

        public async Task<IActionResult> OnGetDanhSachAsync()
        {
            var items = new List<ThongBaoItemDto>();
            DateTime now = DateTime.Now;
            DateTime today = now.Date;

            try
            {
                string? maNV = User.FindFirst("MaNV")?.Value;
                string? maKH = User.FindFirst("MaKH")?.Value;
                string tenDN = User.Identity?.Name ?? string.Empty;

                // Bổ sung truy vấn TAI_KHOAN nếu Claim chưa có MaNV/MaKH
                if (string.IsNullOrWhiteSpace(maNV) && string.IsNullOrWhiteSpace(maKH) && !string.IsNullOrWhiteSpace(tenDN))
                {
                    var tk = await _context.TAI_KHOAN.AsNoTracking()
                        .FirstOrDefaultAsync(t => t.TenDangNhap == tenDN);
                    if (tk != null)
                    {
                        maNV = tk.NHAN_VIENMaNV;
                        maKH = tk.KHACH_HANGMaKH;
                    }
                }

                // =====================================================================
                // 1. LUỒNG THÔNG BÁO DÀNH RIÊNG CHO KHÁCH HÀNG
                // =====================================================================
                if (IsCustomer)
                {
                    if (!string.IsNullOrWhiteSpace(maKH))
                    {
                        // 1a. Tin nhắn Lễ tân trả lời chưa đọc
                        var tinChuaDoc = await _context.TIN_NHAN_HO_TRO.AsNoTracking()
                            .Where(t => t.KHACH_HANGMaKH == maKH && !t.LaTuKhachHang && !t.DaDoc)
                            .OrderByDescending(t => t.ThoiGianGui)
                            .Take(5)
                            .ToListAsync();

                        foreach (var m in tinChuaDoc)
                        {
                            items.Add(new ThongBaoItemDto
                            {
                                Id = $"kh_chat_{m.MaTinNhan}",
                                Category = "Hỗ trợ trực tuyến",
                                Title = $"{m.NguoiGuiTen} đã trả lời tin nhắn",
                                Detail = m.NoiDung.Length > 90 ? m.NoiDung.Substring(0, 90) + "..." : m.NoiDung,
                                TimeText = FormatThoiGian(m.ThoiGianGui),
                                SortTime = m.ThoiGianGui,
                                Icon = "bi-chat-dots-fill",
                                Color = "primary",
                                Url = "#",
                                ActionType = "open_chat",
                                IsUrgent = true
                            });
                        }

                        // 1b. Phản hồi Đánh giá & Khiếu nại gần đây (14 ngày)
                        var phanHoiGanDay = await _context.DANH_GIA_KHIEU_NAI.AsNoTracking()
                            .Where(d => d.KHACH_HANGMaKH == maKH
                                     && !string.IsNullOrEmpty(d.NoiDungPhanHoi)
                                     && d.ThoiGianPhanHoi >= today.AddDays(-14))
                            .OrderByDescending(d => d.ThoiGianPhanHoi)
                            .Take(5)
                            .ToListAsync();

                        foreach (var ph in phanHoiGanDay)
                        {
                            items.Add(new ThongBaoItemDto
                            {
                                Id = $"kh_dg_{ph.MaPhanHoi}",
                                Category = ph.LoaiPhanHoi ?? "Đánh giá & Khiếu nại",
                                Title = $"Khách sạn đã phản hồi: {ph.TieuDe}",
                                Detail = $"Trạng thái: {ph.TrangThai} — {(ph.NoiDungPhanHoi!.Length > 75 ? ph.NoiDungPhanHoi.Substring(0, 75) + "..." : ph.NoiDungPhanHoi)}",
                                TimeText = FormatThoiGian(ph.ThoiGianPhanHoi ?? ph.ThoiGianTao),
                                SortTime = ph.ThoiGianPhanHoi ?? ph.ThoiGianTao,
                                Icon = "bi-star-half",
                                Color = "success",
                                Url = "/QuanLyHoSo/DanhGiaKhieuNai",
                                IsUrgent = false
                            });
                        }

                        // 1c. Đơn đặt phòng sắp tới / đang chờ xác nhận
                        var donSapToi = await _context.DAT_PHONG.AsNoTracking()
                            .Where(d => d.KHACH_HANGMaKH == maKH
                                     && (d.TrangThaiDatPhong == HangSoHeThong.DatPhongChoXacNhan
                                         || d.TrangThaiDatPhong == HangSoHeThong.DatPhongDaXacNhan
                                         || d.TrangThaiDatPhong == HangSoHeThong.DatPhongDangO)
                                     && d.NgayTra >= today)
                            .OrderBy(d => d.NgayNhan)
                            .Take(3)
                            .ToListAsync();

                        foreach (var dp in donSapToi)
                        {
                            items.Add(new ThongBaoItemDto
                            {
                                Id = $"kh_dp_{dp.MaDatPhong}_{dp.TrangThaiDatPhong}",
                                Category = "Đặt phòng của bạn",
                                Title = $"Đơn #{dp.MaDatPhong} — {dp.TrangThaiDatPhong}",
                                Detail = $"Nhận: {dp.NgayNhan:dd/MM/yyyy} | Trả: {dp.NgayTra:dd/MM/yyyy}",
                                TimeText = FormatThoiGian(dp.NgayDat ?? now),
                                SortTime = dp.NgayDat ?? now,
                                Icon = "bi-calendar-check-fill",
                                Color = "info",
                                Url = "/QuanLySoDoPhong/LichSuDatPhong",
                                IsUrgent = false
                            });
                        }
                    }

                    return TraKetQuaJson(items);
                }

                // =====================================================================
                // 2. THÔNG BÁO ĐƠN XIN NGHỈ PHÉP & CA LÀM VIỆC (TẤT CẢ NHÂN SỰ NỘI BỘ)
                // =====================================================================
                if (IsManager)
                {
                    var donChoDuyet = await _context.DON_XIN_NGHI.AsNoTracking()
                        .Where(d => d.TrangThai == "Chờ duyệt")
                        .OrderByDescending(d => d.NgayTao)
                        .Take(10)
                        .ToListAsync();

                    foreach (var don in donChoDuyet)
                    {
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"don_pending_{don.Id}",
                            Category = "Đơn xin nghỉ phép",
                            Title = $"{don.TenNhanVien} ({don.ChucVu}) xin nghỉ {don.SoNgay} ngày",
                            Detail = $"{don.TuNgay:dd/MM} – {don.DenNgay:dd/MM/yyyy} • Lý do: {don.LyDo}",
                            TimeText = FormatThoiGian(don.NgayTao),
                            SortTime = don.NgayTao,
                            Icon = "bi-envelope-paper-fill",
                            Color = "warning",
                            Url = "/QuanLyLichCaNhan/QuanLyLichCaNhan",
                            ActionType = "duyet_don",
                            DonId = don.Id,
                            IsUrgent = true
                        });
                    }
                }
                else
                {
                    // Kết quả đơn xin nghỉ phép chưa đọc của nhân viên
                    string? hoTenNV = null;
                    if (!string.IsNullOrWhiteSpace(maNV))
                    {
                        hoTenNV = await _context.NHAN_VIEN.AsNoTracking()
                            .Where(n => n.MaNV == maNV)
                            .Select(n => n.HoTen)
                            .FirstOrDefaultAsync();
                    }

                    var donKetQua = await _context.DON_XIN_NGHI.AsNoTracking()
                        .Where(d => d.TrangThai != "Chờ duyệt"
                                 && !d.IsReadByEmployee
                                 && ((!string.IsNullOrEmpty(maNV) && d.NHAN_VIENMaNV == maNV)
                                     || (!string.IsNullOrEmpty(hoTenNV) && d.TenNhanVien == hoTenNV)))
                        .OrderByDescending(d => d.NgayTao)
                        .Take(8)
                        .ToListAsync();

                    foreach (var don in donKetQua)
                    {
                        bool duyet = don.TrangThai == "Đã duyệt";
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"don_res_{don.Id}",
                            Category = "Kết quả nghỉ phép",
                            Title = $"Đơn nghỉ {don.SoNgay} ngày ({don.TuNgay:dd/MM}): {don.TrangThai}",
                            Detail = $"Nhấn để xác nhận đã đọc • Lý do: {don.LyDo}",
                            TimeText = FormatThoiGian(don.NgayTao),
                            SortTime = don.NgayTao,
                            Icon = duyet ? "bi-check-circle-fill" : "bi-x-circle-fill",
                            Color = duyet ? "success" : "danger",
                            Url = "/QuanLyLichCaNhan/QuanLyLichCaNhan",
                            ActionType = "mark_don_read",
                            DonId = don.Id,
                            IsUrgent = true
                        });
                    }

                    // Nhắc nhở ca làm việc hôm nay của nhân viên
                    if (!string.IsNullOrWhiteSpace(maNV))
                    {
                        var caHomNay = await _context.LICH_LAM_VIEC.AsNoTracking()
                            .Where(l => l.NHAN_VIENMaNV == maNV
                                     && l.NgayLamViec.HasValue
                                     && l.NgayLamViec.Value.Date == today)
                            .OrderBy(l => l.NgayLamViec)
                            .Take(2)
                            .ToListAsync();

                        foreach (var ca in caHomNay)
                        {
                            string tenCa = ca.CaLamViec switch
                            {
                                "CaSang" => "Ca Sáng (06:00 - 14:00)",
                                "CaChieu" => "Ca Chiều (14:00 - 22:00)",
                                "CaDem" => "Ca Đêm (22:00 - 06:00)",
                                "CaHanhChinh" => "Ca Hành chính (08:00 - 17:00)",
                                _ => string.IsNullOrWhiteSpace(ca.CaLamViec) ? "Ca làm việc" : ca.CaLamViec
                            };
                            items.Add(new ThongBaoItemDto
                            {
                                Id = $"ca_{ca.MaLich}",
                                Category = "Lịch trực hôm nay",
                                Title = $"{tenCa}: {ca.TieuDe ?? "Trực theo phân công"}",
                                Detail = $"Ngày {today:dd/MM/yyyy} • Có mặt trước 10 phút để nhận bàn giao.",
                                TimeText = "Hôm nay",
                                SortTime = today.AddHours(6),
                                Icon = "bi-calendar-event-fill",
                                Color = "info",
                                Url = "/QuanLyLichCaNhan/QuanLyLichCaNhan",
                                IsUrgent = false
                            });
                        }
                    }
                }

                // =====================================================================
                // 2b. YÊU CẦU HỖ TRỢ LIÊN BỘ PHẬN & NHẬT KÝ BÀN GIAO CA CHỜ NHẬN (UC_10/UC_11)
                // =====================================================================
                string vaiTroHienTai = User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
                string boPhanCuaToi = HotelManager.Pages.QuanLyLichCaNhan.NhatKyCaVaHoTroModel.QuyDoiVaiTroSangBoPhan(vaiTroHienTai);

                var yeuCauDen = await _context.YEU_CAU_HO_TRO_NOI_BO.AsNoTracking()
                    .Where(y => (y.TrangThai == "Mới gửi" || y.TrangThai == "Đang xử lý")
                             && (IsManager || y.BoPhanNhan == boPhanCuaToi))
                    .OrderByDescending(y => y.ThoiGianTao)
                    .Take(6)
                    .ToListAsync();

                foreach (var yc in yeuCauDen)
                {
                    items.Add(new ThongBaoItemDto
                    {
                        Id = $"htnb_{yc.MaYeuCau}_{yc.TrangThai}",
                        Category = $"Hỗ trợ nội bộ ({yc.BoPhanGui} → {yc.BoPhanNhan})",
                        Title = $"[{yc.MucDoUuTien}] {yc.TieuDe}",
                        Detail = (!string.IsNullOrEmpty(yc.ViTriPhongBan) ? $"Vị trí: {yc.ViTriPhongBan} • " : "") +
                                 (yc.NoiDung.Length > 75 ? yc.NoiDung.Substring(0, 75) + "..." : yc.NoiDung),
                        TimeText = FormatThoiGian(yc.ThoiGianTao),
                        SortTime = yc.ThoiGianTao,
                        Icon = "bi-megaphone-fill",
                        Color = (yc.MucDoUuTien == "Khẩn cấp" || yc.MucDoUuTien == "Cao") ? "danger" : "warning",
                        Url = "/QuanLyLichCaNhan/NhatKyCaVaHoTro?Tab=hotro",
                        IsUrgent = true
                    });
                }

                var nhatKyChoNhan = await _context.NHAT_KY_CA_TRUC.AsNoTracking()
                    .Where(n => n.TrangThaiXacNhan == "Chờ ca sau nhận"
                             && (IsManager || n.BoPhan == boPhanCuaToi))
                    .OrderByDescending(n => n.ThoiGianTao)
                    .Take(3)
                    .ToListAsync();

                foreach (var nk in nhatKyChoNhan)
                {
                    items.Add(new ThongBaoItemDto
                    {
                        Id = $"nkc_{nk.MaNhatKyCa}",
                        Category = "Nhật ký giao ca",
                        Title = $"{nk.BoPhan} ({nk.CaLamViec}): Bàn giao chờ xác nhận",
                        Detail = $"Người ghi: {nk.NguoiGhiTen} • {(nk.NoiDungBanGiao.Length > 70 ? nk.NoiDungBanGiao.Substring(0, 70) + "..." : nk.NoiDungBanGiao)}",
                        TimeText = FormatThoiGian(nk.ThoiGianTao),
                        SortTime = nk.ThoiGianTao,
                        Icon = "bi-journal-bookmark-fill",
                        Color = nk.MucDoQuanTrong == "Khẩn cấp" ? "danger" : "info",
                        Url = "/QuanLyLichCaNhan/NhatKyCaVaHoTro?Tab=nhatky",
                        IsUrgent = nk.MucDoQuanTrong != "Bình thường"
                    });
                }

                // =====================================================================
                // 3. TIỀN SẢNH & ĐỒ THẤT LẠC & CHECKOUT (LỄ TÂN / QUẢN LÝ / GIÁM ĐỐC)
                // =====================================================================
                if (IsFrontDesk)
                {
                    // 3a. Đồ thất lạc chờ Lễ tân tiếp nhận
                    var doThatLacMoi = await _context.DO_THAT_LAC.AsNoTracking()
                        .Where(d => d.TrangThai == "Chờ Lễ tân tiếp nhận")
                        .OrderByDescending(d => d.ThoiGianPhatHien)
                        .Take(6)
                        .ToListAsync();

                    foreach (var tl in doThatLacMoi)
                    {
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"tl_{tl.MaDoThatLac}",
                            Category = "Đồ thất lạc (Lost & Found)",
                            Title = $"Phòng {tl.SoPhong}: {tl.TenDoVat}",
                            Detail = $"Buồng phòng ({tl.NguoiBaoCaoTen}) vừa báo cáo đồ thất lạc chờ tiếp nhận.",
                            TimeText = FormatThoiGian(tl.ThoiGianPhatHien),
                            SortTime = tl.ThoiGianPhatHien,
                            Icon = "bi-bag-heart-fill",
                            Color = "warning",
                            Url = "/QuanLyTienSanh/QuanLyDoThatLac?TrangThaiLoc=Ch%E1%BB%9D%20L%E1%BB%85%20t%C3%A2n%20ti%E1%BA%BFp%20nh%E1%BA%ADn",
                            IsUrgent = true
                        });
                    }

                    // 3b. Phòng đang ở: Quá giờ trả phòng HOẶC Buồng phòng đã gửi Bản tiêu thụ Minibar
                    var activeRooms = await (from ct in _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                                             join dp in _context.DAT_PHONG.AsNoTracking() on ct.DAT_PHONGMaDatPhong equals dp.MaDatPhong
                                             join p in _context.PHONG.AsNoTracking() on ct.PHONGMaPhong equals p.MaPhong
                                             where dp.TrangThaiDatPhong == HangSoHeThong.DatPhongDangO
                                             select new { p.MaPhong, p.SoPhong, dp.MaDatPhong, dp.NgayTra, dp.GhiChu })
                                            .ToListAsync();

                    foreach (var r in activeRooms.GroupBy(x => x.MaPhong).Select(g => g.First()))
                    {
                        if (!string.IsNullOrEmpty(r.GhiChu) && r.GhiChu.Contains("[BP_DA_BAO_CAO:"))
                        {
                            items.Add(new ThongBaoItemDto
                            {
                                Id = $"bp_rep_{r.MaDatPhong}",
                                Category = "Minibar Checkout",
                                Title = $"Phòng {r.SoPhong} đã có Bản tiêu thụ từ Buồng phòng",
                                Detail = "Sẵn sàng xác nhận Minibar và chốt hóa đơn Check-out cho khách.",
                                TimeText = "Cần xử lý",
                                SortTime = now,
                                Icon = "bi-cup-straw",
                                Color = "danger",
                                Url = $"/QuanLySoDoPhong/SoDoPhong?openRoom={Uri.EscapeDataString(r.MaPhong)}",
                                IsUrgent = true
                            });
                        }

                        if (r.NgayTra.HasValue && now > r.NgayTra.Value.AddMinutes(15))
                        {
                            items.Add(new ThongBaoItemDto
                            {
                                Id = $"overdue_{r.MaDatPhong}",
                                Category = "Quá giờ Check-out",
                                Title = $"Phòng {r.SoPhong} quá giờ trả dự kiến ({r.NgayTra:HH:mm dd/MM})",
                                Detail = "Liên hệ khách để Gia hạn lưu trú hoặc áp dụng Phụ thu Check-out trễ.",
                                TimeText = FormatThoiGian(r.NgayTra.Value),
                                SortTime = r.NgayTra.Value,
                                Icon = "bi-alarm-fill",
                                Color = "danger",
                                Url = $"/QuanLySoDoPhong/SoDoPhong?openRoom={Uri.EscapeDataString(r.MaPhong)}&openPanel=extend",
                                IsUrgent = true
                            });
                        }
                    }
                }

                // 3c. Đơn đặt phòng online chờ xác nhận (Lễ tân / Sales / Quản lý / Giám đốc)
                if (IsFrontDesk || IsSales)
                {
                    var donChoXN = await (from dp in _context.DAT_PHONG.AsNoTracking()
                                          join kh in _context.KHACH_HANG.AsNoTracking() on dp.KHACH_HANGMaKH equals kh.MaKH
                                          where dp.TrangThaiDatPhong == HangSoHeThong.DatPhongChoXacNhan
                                             && dp.NgayTra >= today
                                          orderby dp.NgayDat descending
                                          select new { dp.MaDatPhong, dp.NgayDat, dp.NgayNhan, kh.HoTen })
                                         .Take(5)
                                         .ToListAsync();

                    foreach (var dp in donChoXN)
                    {
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"dp_new_{dp.MaDatPhong}",
                            Category = "Đặt phòng mới",
                            Title = $"Đơn #{dp.MaDatPhong} — {dp.HoTen}",
                            Detail = $"Nhận phòng dự kiến: {dp.NgayNhan:dd/MM/yyyy} • Chờ xác nhận",
                            TimeText = FormatThoiGian(dp.NgayDat ?? now),
                            SortTime = dp.NgayDat ?? now,
                            Icon = "bi-calendar-plus-fill",
                            Color = "primary",
                            Url = "/QuanLySoDoPhong/SoDoPhong",
                            IsUrgent = true
                        });
                    }
                }

                // =====================================================================
                // 4. BUỒNG PHÒNG: YÊU CẦU KIỂM TRA CHECKOUT KHẨN TỪ LỄ TÂN
                // =====================================================================
                if (IsHousekeeping || IsManager)
                {
                    var yeuCauKiemTra = await (from ct in _context.CHI_TIET_DAT_PHONG.AsNoTracking()
                                               join dp in _context.DAT_PHONG.AsNoTracking() on ct.DAT_PHONGMaDatPhong equals dp.MaDatPhong
                                               join p in _context.PHONG.AsNoTracking() on ct.PHONGMaPhong equals p.MaPhong
                                               where dp.TrangThaiDatPhong == HangSoHeThong.DatPhongDangO
                                                  && dp.GhiChu != null
                                                  && dp.GhiChu.Contains("[CHO_BP_KIEM_TRA]")
                                               select new { p.MaPhong, p.SoPhong, dp.MaDatPhong })
                                              .ToListAsync();

                    foreach (var r in yeuCauKiemTra.GroupBy(x => x.MaPhong).Select(g => g.First()))
                    {
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"hk_chk_{r.MaDatPhong}",
                            Category = "Kiểm tra Checkout khẩn",
                            Title = $"Lễ tân yêu cầu kiểm tra Minibar Phòng {r.SoPhong}",
                            Detail = "Khách đang làm thủ tục trả phòng, vui lòng kiểm tra & gửi Bản tiêu thụ.",
                            TimeText = "Khẩn cấp",
                            SortTime = now,
                            Icon = "bi-stars",
                            Color = "danger",
                            Url = $"/QuanLySoDoPhong/SoDoPhong?openRoom={Uri.EscapeDataString(r.MaPhong)}",
                            IsUrgent = true
                        });
                    }
                }

                // =====================================================================
                // 5. KỸ THUẬT: PHIẾU SỰ CỐ CHỜ TIẾP NHẬN
                // =====================================================================
                if (IsTechnical || IsManager)
                {
                    var suCoMoi = await _context.PHIEU_BAO_CAO_SU_CO.AsNoTracking()
                        .Where(s => s.TrangThai == "Chờ tiếp nhận")
                        .OrderByDescending(s => s.ThoiGianTao)
                        .Take(6)
                        .ToListAsync();

                    foreach (var sc in suCoMoi)
                    {
                        DateTime scTime = sc.ThoiGianTao ?? now;
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"sc_{sc.MaPhieuBaoCao}",
                            Category = "Sự cố & Kỹ thuật",
                            Title = $"[{sc.MucDoUuTien}] {sc.ViTriSuCo}",
                            Detail = sc.MoTaSuCo != null && sc.MoTaSuCo.Length > 85 ? sc.MoTaSuCo.Substring(0, 85) + "..." : (sc.MoTaSuCo ?? "Yêu cầu xử lý kỹ thuật"),
                            TimeText = FormatThoiGian(scTime),
                            SortTime = scTime,
                            Icon = "bi-wrench-adjustable",
                            Color = (sc.MucDoUuTien == "Khẩn cấp" || sc.MucDoUuTien == "Cao") ? "danger" : "warning",
                            Url = "/QuanLySuCo/Index",
                            IsUrgent = true
                        });
                    }
                }

                // =====================================================================
                // 6. HỒ SƠ KHÁCH HÀNG: CHAT TRỰC TUYẾN & ĐÁNH GIÁ/KHIẾU NẠI (UC_05)
                // =====================================================================
                if (IsFrontDesk || IsSales)
                {
                    var chatChuaDoc = await _context.TIN_NHAN_HO_TRO.AsNoTracking()
                        .Where(t => t.LaTuKhachHang && !t.DaDoc)
                        .OrderByDescending(t => t.ThoiGianGui)
                        .ToListAsync();

                    foreach (var grp in chatChuaDoc.GroupBy(t => t.MaPhienChat).Take(5))
                    {
                        var latest = grp.First();
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"chat_{grp.Key}_{grp.Count()}",
                            Category = "Chat Hỗ trợ",
                            Title = $"{latest.NguoiGuiTen} ({grp.Count()} tin chưa đọc)",
                            Detail = latest.NoiDung.Length > 80 ? latest.NoiDung.Substring(0, 80) + "..." : latest.NoiDung,
                            TimeText = FormatThoiGian(latest.ThoiGianGui),
                            SortTime = latest.ThoiGianGui,
                            Icon = "bi-chat-dots-fill",
                            Color = "primary",
                            Url = $"/QuanLyHoSo/ChatHoTro?PhienChon={Uri.EscapeDataString(grp.Key)}",
                            IsUrgent = true
                        });
                    }

                    var khieuNaiMoi = await _context.DANH_GIA_KHIEU_NAI.AsNoTracking()
                        .Where(d => d.TrangThai == "Chờ xử lý" || d.TrangThai == "Mới tiếp nhận" || d.TrangThai == "Đang xử lý")
                        .OrderByDescending(d => d.ThoiGianTao)
                        .Take(5)
                        .ToListAsync();

                    foreach (var kn in khieuNaiMoi)
                    {
                        bool laKhieuNai = kn.LoaiPhanHoi == "Khiếu nại";
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"kn_{kn.MaPhanHoi}",
                            Category = kn.LoaiPhanHoi ?? "Phản hồi khách",
                            Title = $"{kn.TieuDe}",
                            Detail = $"Trạng thái: {kn.TrangThai}" + (kn.SoSao.HasValue ? $" • {kn.SoSao}/5 sao" : ""),
                            TimeText = FormatThoiGian(kn.ThoiGianTao),
                            SortTime = kn.ThoiGianTao,
                            Icon = laKhieuNai ? "bi-exclamation-octagon-fill" : "bi-star-half",
                            Color = laKhieuNai ? "danger" : "warning",
                            Url = "/QuanLyHoSo/QuanLyDanhGiaKhieuNai",
                            IsUrgent = true
                        });
                    }
                }

                // =====================================================================
                // 7. NHÀ HÀNG & BẾP (ĐẦU BẾP / PHỤC VỤ / THU NGÂN / QUẢN LÝ)
                // =====================================================================
                if (IsChef || IsWaiter || IsCashier || IsManager)
                {
                    if (IsChef || IsWaiter || IsManager)
                    {
                        var donBep = await _context.HOA_DON_NHA_HANG.AsNoTracking()
                            .Where(h => h.TrangThaiThanhToan == HangSoHeThong.HoaDonNHDangPhucVu
                                     && h.ThoiGianTao >= today)
                            .OrderByDescending(h => h.ThoiGianTao)
                            .Take(4)
                            .ToListAsync();

                        foreach (var hd in donBep)
                        {
                            items.Add(new ThongBaoItemDto
                            {
                                Id = $"kds_{hd.MaHoaDonNhaHang}",
                                Category = "Nhà hàng & Bếp",
                                Title = $"Order #{hd.MaHoaDonNhaHang} — Bàn {hd.BAN_NHA_HANGMaBan}",
                                Detail = $"Đang phục vụ • Tổng tạm tính: {(hd.ThanhTien ?? 0m):N0}đ",
                                TimeText = FormatThoiGian(hd.ThoiGianTao ?? now),
                                SortTime = hd.ThoiGianTao ?? now,
                                Icon = "bi-fire",
                                Color = "warning",
                                Url = (IsChef || IsManager) ? "/QuanLyNhaHang/QuanLyOrder" : "/QuanLyNhaHang/SoDoBan",
                                IsUrgent = IsChef
                            });
                        }
                    }

                    if (IsCashier || IsManager)
                    {
                        var choThu = await _context.HOA_DON_NHA_HANG.AsNoTracking()
                            .Where(h => h.TrangThaiThanhToan == HangSoHeThong.HoaDonNHChoThanhToan)
                            .OrderByDescending(h => h.ThoiGianTao)
                            .Take(4)
                            .ToListAsync();

                        foreach (var hd in choThu)
                        {
                            items.Add(new ThongBaoItemDto
                            {
                                Id = $"pos_{hd.MaHoaDonNhaHang}",
                                Category = "Thu ngân Nhà hàng",
                                Title = $"Bàn {hd.BAN_NHA_HANGMaBan} yêu cầu thanh toán",
                                Detail = $"HĐ #{hd.MaHoaDonNhaHang} • Số tiền: {(hd.ThanhTien ?? 0m):N0}đ",
                                TimeText = FormatThoiGian(hd.ThoiGianTao ?? now),
                                SortTime = hd.ThoiGianTao ?? now,
                                Icon = "bi-cash-stack",
                                Color = "success",
                                Url = "/QuanLyNhaHang/QuayThuNgan",
                                IsUrgent = true
                            });
                        }
                    }
                }

                // =====================================================================
                // 8. KHO VẬT TƯ: CẢNH BÁO TỒN KHO THẤP (THỦ KHO / QUẢN LÝ / GIÁM ĐỐC)
                // =====================================================================
                if (IsWarehouse || IsManager)
                {
                    var vatTuThap = await _context.KHO_VAT_TU.AsNoTracking()
                        .Where(v => (v.SoLuongTon ?? 0) <= (v.SoLuongTonToiThieu ?? 5))
                        .OrderBy(v => v.SoLuongTon)
                        .Take(5)
                        .ToListAsync();

                    foreach (var vt in vatTuThap)
                    {
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"kho_{vt.MaVatTu}_{vt.SoLuongTon}",
                            Category = "Cảnh báo Tồn kho",
                            Title = $"{vt.TenVatTu} sắp hết hàng",
                            Detail = $"Tồn hiện tại: {vt.SoLuongTon ?? 0} {vt.DonViTinh} (Mức tối thiểu: {vt.SoLuongTonToiThieu ?? 5})",
                            TimeText = "Cần nhập",
                            SortTime = today.AddHours(7),
                            Icon = "bi-box-seam-fill",
                            Color = (vt.SoLuongTon ?? 0) <= 0 ? "danger" : "warning",
                            Url = "/QuanLyKho/QuanLyKho",
                            IsUrgent = true
                        });
                    }
                }

                // =====================================================================
                // 9. KẾ TOÁN / SALES / QUẢN LÝ: ĐỐI TÁC B2B VƯỢT HẠN MỨC CÔNG NỢ
                // =====================================================================
                if (IsAccounting || IsSales || IsManager)
                {
                    var doiTacVuotNo = await _context.DOI_TAC.AsNoTracking()
                        .Where(dt => (dt.HanMucCongNo ?? 0m) > 0m && (dt.SoDuCongNo ?? 0m) > (dt.HanMucCongNo ?? 0m))
                        .OrderByDescending(dt => dt.SoDuCongNo)
                        .Take(4)
                        .ToListAsync();

                    foreach (var dt in doiTacVuotNo)
                    {
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"b2b_{dt.MaDoiTac}",
                            Category = "Công nợ B2B",
                            Title = $"{dt.TenDoiTac} vượt hạn mức công nợ",
                            Detail = $"Nợ hiện tại: {(dt.SoDuCongNo ?? 0m):N0}đ / Hạn mức: {(dt.HanMucCongNo ?? 0m):N0}đ",
                            TimeText = "Cảnh báo",
                            SortTime = today.AddHours(8),
                            Icon = "bi-buildings-fill",
                            Color = "danger",
                            Url = "/QuanLyHoSo/QuanLyDoiTacB2B",
                            IsUrgent = true
                        });
                    }
                }

                // =====================================================================
                // 10. QUẢN TRỊ VIÊN: TÀI KHOẢN CHỜ XÁC THỰC & NHẬT KÝ HỆ THỐNG GẦN ĐÂY
                // =====================================================================
                if (IsAdmin)
                {
                    var tkChoXT = await _context.TAI_KHOAN.AsNoTracking()
                        .Where(t => t.TrangThai == "Chờ xác thực")
                        .Take(5)
                        .ToListAsync();

                    foreach (var tk in tkChoXT)
                    {
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"tk_wait_{tk.MaTaiKhoan}",
                            Category = "Quản trị Tài khoản",
                            Title = $"Tài khoản '{tk.TenDangNhap}' chờ xác thực",
                            Detail = $"Vai trò: {tk.VaiTro}",
                            TimeText = "Chờ kích hoạt",
                            SortTime = now,
                            Icon = "bi-person-exclamation",
                            Color = "warning",
                            Url = "/QuanTriHeThong/QuanLyTaiKhoan",
                            IsUrgent = true
                        });
                    }

                    var logsGanDay = await _context.NHAT_KY_HE_THONG.AsNoTracking()
                        .OrderByDescending(l => l.ThoiGian)
                        .Take(5)
                        .ToListAsync();

                    foreach (var log in logsGanDay)
                    {
                        items.Add(new ThongBaoItemDto
                        {
                            Id = $"log_{log.MaNhatKy}",
                            Category = "Nhật ký Hệ thống",
                            Title = $"{log.HanhDong} ({log.TenDangNhap})",
                            Detail = log.ChiTiet != null && log.ChiTiet.Length > 85 ? log.ChiTiet.Substring(0, 85) + "..." : (log.ChiTiet ?? ""),
                            TimeText = FormatThoiGian(log.ThoiGian),
                            SortTime = log.ThoiGian,
                            Icon = "bi-journal-code",
                            Color = "info",
                            Url = "/QuanTriHeThong/NhatKyHeThong",
                            IsUrgent = false
                        });
                    }
                }
            }
            catch
            {
                // Trả về danh sách an toàn không làm gián đoạn thanh Topbar
            }

            return TraKetQuaJson(items);
        }

        // Quản lý / Giám đốc phê duyệt hoặc từ chối đơn xin nghỉ phép ngay từ Chuông thông báo toàn cục
        public async Task<IActionResult> OnPostDuyetDonNghiAsync(int donId, string actionType)
        {
            if (!IsManager) return new JsonResult(new { success = false, message = "Bạn không có quyền duyệt đơn." });

            try
            {
                var don = await _context.DON_XIN_NGHI.FirstOrDefaultAsync(d => d.Id == donId);
                if (don == null) return new JsonResult(new { success = false, message = "Không tìm thấy đơn xin nghỉ." });

                bool approve = string.Equals(actionType, "Approve", StringComparison.OrdinalIgnoreCase);
                don.TrangThai = approve ? "Đã duyệt" : "Từ chối";
                don.NguoiDuyet = User.Identity?.Name ?? "Quản lý";
                don.IsReadByEmployee = false;
                _context.DON_XIN_NGHI.Update(don);

                _context.NHAT_KY_HE_THONG.Add(new NHAT_KY_HE_THONG
                {
                    MaNhatKy = BaoMatHelper.SinhMaNgauNhien("LG"),
                    TenDangNhap = User.Identity?.Name ?? "Quản lý",
                    HanhDong = approve ? "Phê duyệt đơn nghỉ phép" : "Từ chối đơn nghỉ phép",
                    ChiTiet = $"Đã {don.TrangThai.ToLower()} đơn nghỉ {don.SoNgay} ngày của {don.TenNhanVien} ({don.TuNgay:dd/MM} - {don.DenNgay:dd/MM/yyyy}).",
                    ThoiGian = DateTime.Now
                });

                await _context.SaveChangesAsync();
                return new JsonResult(new { success = true, message = $"Đã {don.TrangThai.ToLower()} đơn nghỉ phép của {don.TenNhanVien}!" });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = ex.Message });
            }
        }

        // Nhân viên đánh dấu đã đọc kết quả đơn xin nghỉ ngay từ Chuông thông báo toàn cục
        public async Task<IActionResult> OnPostDanhDauDaDocDonNghiAsync(int donId)
        {
            try
            {
                var don = await _context.DON_XIN_NGHI.FirstOrDefaultAsync(d => d.Id == donId);
                if (don != null)
                {
                    don.IsReadByEmployee = true;
                    _context.DON_XIN_NGHI.Update(don);
                    await _context.SaveChangesAsync();
                }
                return new JsonResult(new { success = true });
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = ex.Message });
            }
        }

        private JsonResult TraKetQuaJson(List<ThongBaoItemDto> items)
        {
            var sorted = items
                .OrderByDescending(i => i.IsUrgent)
                .ThenByDescending(i => i.SortTime)
                .Take(25)
                .ToList();

            int urgentCount = sorted.Count(i => i.IsUrgent);

            return new JsonResult(new
            {
                success = true,
                unreadCount = urgentCount,
                totalCount = sorted.Count,
                items = sorted.Select(i => new
                {
                    id = i.Id,
                    category = i.Category,
                    title = i.Title,
                    detail = i.Detail,
                    timeText = i.TimeText,
                    icon = i.Icon,
                    color = i.Color,
                    url = i.Url,
                    actionType = i.ActionType,
                    donId = i.DonId,
                    isUrgent = i.IsUrgent
                })
            });
        }

        private static string FormatThoiGian(DateTime dt)
        {
            var diff = DateTime.Now - dt;
            if (diff.TotalMinutes < 1) return "Vừa xong";
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} phút trước";
            if (diff.TotalHours < 24 && dt.Date == DateTime.Today) return dt.ToString("HH:mm 'hôm nay'");
            return dt.ToString("HH:mm dd/MM");
        }
    }
}
