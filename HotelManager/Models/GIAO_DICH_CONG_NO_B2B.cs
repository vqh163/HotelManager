using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManager.Models
{
    /// <summary>
    /// Bảng lưu lịch sử phát sinh Ghi nợ và Thu hồi công nợ doanh nghiệp (B2B) cho bảng DOI_TAC (UC_05).
    /// </summary>
    [Table("GIAO_DICH_CONG_NO_B2B")]
    public class GIAO_DICH_CONG_NO_B2B
    {
        [Key]
        [Column(TypeName = "varchar(20)")]
        public string MaGiaoDich { get; set; } = default!;

        [Required]
        [Column(TypeName = "varchar(20)")]
        public string DOI_TACMaDoiTac { get; set; } = default!;

        [Column(TypeName = "varchar(20)")]
        public string? DAT_PHONGMaDatPhong { get; set; }

        // "Ghi nợ" (tăng công nợ) hoặc "Thu hồi công nợ" (giảm công nợ)
        [Required]
        [Column(TypeName = "nvarchar(30)")]
        public string LoaiGiaoDich { get; set; } = "Ghi nợ";

        [Column(TypeName = "decimal(18,2)")]
        public decimal SoTien { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal SoDuSauGiaoDich { get; set; }

        [Column(TypeName = "nvarchar(50)")]
        public string? PhuongThuc { get; set; }

        [Column(TypeName = "nvarchar(50)")]
        public string? MaChungTu { get; set; }

        [Column(TypeName = "nvarchar(500)")]
        public string? GhiChu { get; set; }

        [Column(TypeName = "nvarchar(100)")]
        public string? NguoiThucHien { get; set; }

        public DateTime ThoiGianGiaoDich { get; set; } = DateTime.Now;
    }
}
