using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManager.Models
{
    /// <summary>
    /// Bảng quản lý Chiến dịch Khuyến mãi & Mã Voucher do bộ phận Sales / Quản lý tạo.
    /// Kết nối trực tiếp vào luồng Đặt phòng (Đoàn B2B & Đặt lẻ) và Quầy Thu ngân Nhà hàng.
    /// </summary>
    [Table("KHUYEN_MAI")]
    public class KHUYEN_MAI
    {
        [Key]
        [Column(TypeName = "varchar(20)")]
        [StringLength(20)]
        public string MaKhuyenMai { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mã Voucher.")]
        [Column(TypeName = "varchar(30)")]
        [StringLength(30)]
        public string MaCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập tên chương trình khuyến mãi.")]
        [StringLength(150)]
        public string TenChuongTrinh { get; set; } = string.Empty;

        /// <summary>
        /// Phạm vi áp dụng: "Tất cả", "Phòng", "Nhà hàng"
        /// </summary>
        [StringLength(30)]
        public string PhamViApDung { get; set; } = "Tất cả";

        /// <summary>
        /// Loại giảm: "Phần trăm" hoặc "Số tiền"
        /// </summary>
        [StringLength(20)]
        public string LoaiGiam { get; set; } = "Phần trăm";

        [Column(TypeName = "decimal(18, 2)")]
        public decimal GiaTriGiam { get; set; }

        /// <summary>
        /// Mức giảm tối đa (VNĐ) khi áp dụng theo Phần trăm (null hoặc 0 = không giới hạn)
        /// </summary>
        [Column(TypeName = "decimal(18, 2)")]
        public decimal? GiamToiDa { get; set; }

        /// <summary>
        /// Giá trị đơn tối thiểu (VNĐ) để áp dụng mã (null hoặc 0 = không yêu cầu)
        /// </summary>
        [Column(TypeName = "decimal(18, 2)")]
        public decimal? DonToiThieu { get; set; }

        [DataType(DataType.Date)]
        public DateTime NgayBatDau { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        public DateTime NgayKetThuc { get; set; } = DateTime.Today.AddMonths(3);

        /// <summary>
        /// Tổng số lượt sử dụng tối đa (null hoặc 0 = không giới hạn)
        /// </summary>
        public int? SoLuongToiDa { get; set; }

        public int DaSuDung { get; set; } = 0;

        /// <summary>
        /// Trạng thái quản trị: "Hoạt động" hoặc "Tạm dừng"
        /// </summary>
        [StringLength(30)]
        public string TrangThai { get; set; } = "Hoạt động";

        [StringLength(255)]
        public string? MoTa { get; set; }

        [StringLength(50)]
        public string? NguoiTao { get; set; }

        public DateTime ThoiGianTao { get; set; } = DateTime.Now;

        // =========================================================================
        // HÀM NGHIỆP VỤ DÙNG CHUNG (KIỂM TRA HỢP LỆ & TÍNH TIỀN GIẢM)
        // =========================================================================

        /// <summary>
        /// Trả về (HopLe, ThongBaoLoi) khi áp dụng mã vào một đơn cụ thể.
        /// </summary>
        public (bool HopLe, string Loi) KiemTraHopLe(string phamViCanApDung, decimal tongTienDon, DateTime thoiDiem)
        {
            if (!string.Equals(TrangThai?.Trim(), "Hoạt động", StringComparison.OrdinalIgnoreCase))
                return (false, $"Mã '{MaCode}' hiện đang tạm dừng.");

            DateTime ngay = thoiDiem.Date;
            if (ngay < NgayBatDau.Date)
                return (false, $"Mã '{MaCode}' chỉ bắt đầu áp dụng từ ngày {NgayBatDau:dd/MM/yyyy}.");

            if (ngay > NgayKetThuc.Date)
                return (false, $"Mã '{MaCode}' đã hết hạn sử dụng từ ngày {NgayKetThuc:dd/MM/yyyy}.");

            if (SoLuongToiDa.HasValue && SoLuongToiDa.Value > 0 && DaSuDung >= SoLuongToiDa.Value)
                return (false, $"Mã '{MaCode}' đã hết lượt sử dụng ({DaSuDung}/{SoLuongToiDa.Value}).");

            bool dungPhamVi = string.Equals(PhamViApDung?.Trim(), "Tất cả", StringComparison.OrdinalIgnoreCase)
                || string.Equals(PhamViApDung?.Trim(), phamViCanApDung?.Trim(), StringComparison.OrdinalIgnoreCase);

            if (!dungPhamVi)
                return (false, $"Mã '{MaCode}' chỉ áp dụng cho dịch vụ '{PhamViApDung}', không dùng cho '{phamViCanApDung}'.");

            if (DonToiThieu.HasValue && DonToiThieu.Value > 0 && tongTienDon < DonToiThieu.Value)
                return (false, $"Mã '{MaCode}' yêu cầu đơn tối thiểu {DonToiThieu.Value:N0} VNĐ (hiện tại {tongTienDon:N0} VNĐ).");

            return (true, string.Empty);
        }

        /// <summary>
        /// Tính số tiền được giảm (VNĐ), đảm bảo không vượt quá GiamToiDa và không vượt quá tổng đơn.
        /// </summary>
        public decimal TinhSoTienGiam(decimal tongTienDon)
        {
            if (tongTienDon <= 0 || GiaTriGiam <= 0) return 0m;

            decimal giam;
            if (string.Equals(LoaiGiam?.Trim(), "Phần trăm", StringComparison.OrdinalIgnoreCase))
            {
                giam = Math.Round(tongTienDon * (GiaTriGiam / 100m), 0);
                if (GiamToiDa.HasValue && GiamToiDa.Value > 0 && giam > GiamToiDa.Value)
                {
                    giam = GiamToiDa.Value;
                }
            }
            else
            {
                giam = GiaTriGiam;
            }

            return Math.Min(giam, tongTienDon);
        }

        /// <summary>
        /// Nhãn trạng thái thực tế hiển thị trên giao diện quản lý.
        /// </summary>
        [NotMapped]
        public string TrangThaiThucTe
        {
            get
            {
                if (!string.Equals(TrangThai?.Trim(), "Hoạt động", StringComparison.OrdinalIgnoreCase))
                    return "Tạm dừng";
                if (SoLuongToiDa.HasValue && SoLuongToiDa.Value > 0 && DaSuDung >= SoLuongToiDa.Value)
                    return "Hết lượt";
                var today = DateTime.Today;
                if (today < NgayBatDau.Date) return "Sắp diễn ra";
                if (today > NgayKetThuc.Date) return "Hết hạn";
                return "Đang chạy";
            }
        }
    }
}
