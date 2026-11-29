using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManager.Models
{
    /// <summary>
    /// Bảng lưu trữ thông tin Đồ thất lạc (Lost & Found) do Buồng phòng phát hiện và gửi về Quầy Lễ tân quản lý, tra cứu & bàn giao trả khách.
    /// </summary>
    [Table("DO_THAT_LAC")]
    public class DO_THAT_LAC
    {
        [Key]
        [Column(TypeName = "varchar(20)")]
        public string MaDoThatLac { get; set; } = default!;

        [Column(TypeName = "varchar(20)")]
        public string? PHONGMaPhong { get; set; }

        [Column(TypeName = "nvarchar(50)")]
        public string? SoPhong { get; set; }

        [Required]
        [Column(TypeName = "nvarchar(150)")]
        public string TenDoVat { get; set; } = string.Empty;

        [Column(TypeName = "nvarchar(50)")]
        public string? LoaiDoVat { get; set; }

        [Column(TypeName = "nvarchar(500)")]
        public string? MoTaChiTiet { get; set; }

        [Column(TypeName = "nvarchar(150)")]
        public string? ViTriTimThay { get; set; }

        [Column(TypeName = "nvarchar(500)")]
        public string? HinhAnh { get; set; }

        [Column(TypeName = "varchar(20)")]
        public string? NHAN_VIENMaNV { get; set; }

        [Column(TypeName = "nvarchar(100)")]
        public string? NguoiBaoCaoTen { get; set; }

        public DateTime ThoiGianPhatHien { get; set; } = DateTime.Now;

        // Trạng thái: "Chờ Lễ tân tiếp nhận", "Đang lưu kho Lễ tân", "Đã trả khách", "Đã thanh lý"
        [Column(TypeName = "nvarchar(50)")]
        public string TrangThai { get; set; } = "Chờ Lễ tân tiếp nhận";

        [Column(TypeName = "nvarchar(150)")]
        public string? ViTriLuuGiu { get; set; }

        // Thông tin khách hàng gần nhất/đang lưu trú tại phòng (tự động tra cứu gợi ý cho Lễ tân liên hệ)
        [Column(TypeName = "nvarchar(100)")]
        public string? TenKhachLienQuan { get; set; }

        [Column(TypeName = "varchar(20)")]
        public string? SDTKhachLienQuan { get; set; }

        // Thông tin bàn giao trả lại khách
        public DateTime? ThoiGianTraKhach { get; set; }

        [Column(TypeName = "nvarchar(100)")]
        public string? NguoiNhanLaiTen { get; set; }

        [Column(TypeName = "varchar(30)")]
        public string? NguoiNhanLaiCCCD { get; set; }

        [Column(TypeName = "nvarchar(100)")]
        public string? NguoiBanGiaoTen { get; set; }

        [Column(TypeName = "nvarchar(500)")]
        public string? GhiChuBanGiao { get; set; }
    }
}
