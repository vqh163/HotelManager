using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManager.Models
{
    /// <summary>
    /// Bảng quản lý lượt sử dụng suất ăn sáng miễn phí hằng ngày của khách đang lưu trú (UC_08 Nhà hàng).
    /// </summary>
    [Table("SUAT_AN_SANG")]
    public class SUAT_AN_SANG
    {
        [Key]
        [Column(TypeName = "varchar(25)")]
        public string MaCheckInAnSang { get; set; } = default!;

        [Required]
        [Column(TypeName = "varchar(20)")]
        public string DAT_PHONGMaDatPhong { get; set; } = default!;

        [Required]
        [Column(TypeName = "varchar(20)")]
        public string PHONGMaPhong { get; set; } = default!;

        [Column(TypeName = "nvarchar(20)")]
        public string SoPhong { get; set; } = string.Empty;

        [Column(TypeName = "varchar(20)")]
        public string? KHACH_HANGMaKH { get; set; }

        [Column(TypeName = "nvarchar(100)")]
        public string TenKhachDaiDien { get; set; } = string.Empty;

        [Column(TypeName = "datetime")]
        public DateTime NgayAn { get; set; } = DateTime.Today;

        public int SoSuatSuDung { get; set; }

        public int SoSuatToiDa { get; set; }

        public int SoSuatTinhPhiThem { get; set; }

        [Column(TypeName = "decimal(18, 0)")]
        public decimal TongPhuThuThem { get; set; }

        [Column(TypeName = "nvarchar(100)")]
        public string NhanVienXacNhan { get; set; } = string.Empty;

        [Column(TypeName = "datetime")]
        public DateTime ThoiGianCheckIn { get; set; } = DateTime.Now;

        [Column(TypeName = "nvarchar(255)")]
        public string? GhiChu { get; set; }
    }
}
