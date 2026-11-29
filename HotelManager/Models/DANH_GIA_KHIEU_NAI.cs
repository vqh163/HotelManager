using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManager.Models
{
    /// <summary>
    /// Bảng lưu trữ Đánh giá chất lượng dịch vụ (1-5 sao) và Phiếu Khiếu nại của khách hàng (UC_05).
    /// </summary>
    [Table("DANH_GIA_KHIEU_NAI")]
    public class DANH_GIA_KHIEU_NAI
    {
        [Key]
        [Column(TypeName = "varchar(20)")]
        public string MaPhanHoi { get; set; } = default!;

        // Phân loại: "Đánh giá" hoặc "Khiếu nại"
        [Required]
        [Column(TypeName = "nvarchar(30)")]
        public string LoaiPhanHoi { get; set; } = "Đánh giá";

        [Column(TypeName = "varchar(20)")]
        public string? KHACH_HANGMaKH { get; set; }

        [Column(TypeName = "nvarchar(100)")]
        public string TenKhachHang { get; set; } = string.Empty;

        [Column(TypeName = "varchar(20)")]
        public string? SDTKhachHang { get; set; }

        [Column(TypeName = "varchar(20)")]
        public string? DAT_PHONGMaDatPhong { get; set; }

        [Column(TypeName = "nvarchar(30)")]
        public string? SoPhong { get; set; }

        // Điểm đánh giá 1-5 sao (áp dụng cho Đánh giá)
        public int? SoSao { get; set; }

        // Mức độ nghiêm trọng: "Thấp", "Trung bình", "Cao", "Khẩn cấp" (áp dụng cho Khiếu nại)
        [Column(TypeName = "nvarchar(30)")]
        public string? MucDoNghiemTrong { get; set; }

        [Required]
        [Column(TypeName = "nvarchar(150)")]
        public string TieuDe { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "nvarchar(1000)")]
        public string NoiDung { get; set; } = string.Empty;

        // Đường dẫn ảnh minh chứng đính kèm (lưu trong wwwroot/uploads/khieunai)
        [Column(TypeName = "nvarchar(500)")]
        public string? HinhAnhMinhChung { get; set; }

        // Trạng thái xử lý: "Chờ xử lý", "Đang xử lý", "Đã giải quyết", "Đã phản hồi"
        [Column(TypeName = "nvarchar(50)")]
        public string TrangThai { get; set; } = "Chờ xử lý";

        // Nội dung phản hồi chính thức từ Lễ tân / Quản lý
        [Column(TypeName = "nvarchar(1000)")]
        public string? NoiDungPhanHoi { get; set; }

        [Column(TypeName = "nvarchar(100)")]
        public string? NguoiXuLyTen { get; set; }

        public DateTime ThoiGianTao { get; set; } = DateTime.Now;

        public DateTime? ThoiGianPhanHoi { get; set; }

        public bool HienThiCongKhai { get; set; } = true;
    }
}
