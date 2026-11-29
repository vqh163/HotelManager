using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManager.Models
{
    /// <summary>
    /// Bảng Nhật ký ca trực & Bàn giao ca (Shift Handover Logbook — UC_10 Nhân sự & Lịch trực).
    /// </summary>
    [Table("NHAT_KY_CA_TRUC")]
    public class NHAT_KY_CA_TRUC
    {
        [Key]
        [Column(TypeName = "varchar(25)")]
        public string MaNhatKyCa { get; set; } = default!;

        [Column(TypeName = "datetime")]
        public DateTime NgayTruc { get; set; } = DateTime.Today;

        [Required]
        [Column(TypeName = "nvarchar(40)")]
        public string CaLamViec { get; set; } = "Ca Sáng";

        [Required]
        [Column(TypeName = "nvarchar(60)")]
        public string BoPhan { get; set; } = "Lễ tân";

        [Column(TypeName = "varchar(20)")]
        public string? NHAN_VIENMaNV { get; set; }

        [Required]
        [Column(TypeName = "nvarchar(100)")]
        public string NguoiGhiTen { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "nvarchar(1000)")]
        public string NoiDungBanGiao { get; set; } = string.Empty;

        [Column(TypeName = "nvarchar(500)")]
        public string? LuuYCaSau { get; set; }

        [Column(TypeName = "nvarchar(20)")]
        public string MucDoQuanTrong { get; set; } = "Bình thường";

        [Column(TypeName = "nvarchar(30)")]
        public string TrangThaiXacNhan { get; set; } = "Chờ ca sau nhận";

        [Column(TypeName = "nvarchar(100)")]
        public string? NguoiNhanCaTen { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime ThoiGianTao { get; set; } = DateTime.Now;

        [Column(TypeName = "datetime")]
        public DateTime? ThoiGianNhanCa { get; set; }
    }
}
