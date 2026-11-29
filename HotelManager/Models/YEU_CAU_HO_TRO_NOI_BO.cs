using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManager.Models
{
    /// <summary>
    /// Bảng Yêu cầu hỗ trợ liên bộ phận (Cross-Department Internal Support — UC_11).
    /// </summary>
    [Table("YEU_CAU_HO_TRO_NOI_BO")]
    public class YEU_CAU_HO_TRO_NOI_BO
    {
        [Key]
        [Column(TypeName = "varchar(25)")]
        public string MaYeuCau { get; set; } = default!;

        [Required]
        [Column(TypeName = "nvarchar(60)")]
        public string BoPhanGui { get; set; } = string.Empty;

        [Column(TypeName = "varchar(20)")]
        public string? NguoiGuiMaNV { get; set; }

        [Required]
        [Column(TypeName = "nvarchar(100)")]
        public string NguoiGuiTen { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "nvarchar(60)")]
        public string BoPhanNhan { get; set; } = string.Empty;

        [Column(TypeName = "nvarchar(80)")]
        public string? ViTriPhongBan { get; set; }

        [Column(TypeName = "nvarchar(20)")]
        public string MucDoUuTien { get; set; } = "Bình thường";

        [Required]
        [Column(TypeName = "nvarchar(150)")]
        public string TieuDe { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "nvarchar(1000)")]
        public string NoiDung { get; set; } = string.Empty;

        [Column(TypeName = "nvarchar(30)")]
        public string TrangThai { get; set; } = "Mới gửi";

        [Column(TypeName = "nvarchar(100)")]
        public string? NguoiXuLyTen { get; set; }

        [Column(TypeName = "nvarchar(500)")]
        public string? PhanHoiXuLy { get; set; }

        [Column(TypeName = "datetime")]
        public DateTime ThoiGianTao { get; set; } = DateTime.Now;

        [Column(TypeName = "datetime")]
        public DateTime? ThoiGianHoanThanh { get; set; }
    }
}
