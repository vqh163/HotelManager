using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelManager.Models
{
    /// <summary>
    /// Bảng lưu trữ tin nhắn Chat hỗ trợ trực tuyến giữa Khách hàng và Lễ tân / Sales / Quản lý (UC_05).
    /// </summary>
    [Table("TIN_NHAN_HO_TRO")]
    public class TIN_NHAN_HO_TRO
    {
        [Key]
        [Column(TypeName = "varchar(20)")]
        public string MaTinNhan { get; set; } = default!;

        // Mã phiên hội thoại (VD: "KH_KH001" với khách đã đăng nhập hoặc "GUEST_xxxx" với khách vãng lai)
        [Required]
        [Column(TypeName = "varchar(50)")]
        public string MaPhienChat { get; set; } = string.Empty;

        [Column(TypeName = "varchar(20)")]
        public string? KHACH_HANGMaKH { get; set; }

        [Column(TypeName = "nvarchar(100)")]
        public string TenKhachHang { get; set; } = string.Empty;

        [Column(TypeName = "varchar(20)")]
        public string? SDTKhachHang { get; set; }

        // true = Tin nhắn do Khách hàng gửi; false = Tin nhắn do Nhân viên hỗ trợ trả lời
        public bool LaTuKhachHang { get; set; } = true;

        [Column(TypeName = "nvarchar(100)")]
        public string NguoiGuiTen { get; set; } = string.Empty;

        [Column(TypeName = "nvarchar(50)")]
        public string? VaiTroNguoiGui { get; set; }

        [Required]
        [Column(TypeName = "nvarchar(1000)")]
        public string NoiDung { get; set; } = string.Empty;

        public DateTime ThoiGianGui { get; set; } = DateTime.Now;

        // Trạng thái đã đọc để đếm badge tin nhắn mới
        public bool DaDoc { get; set; } = false;
    }
}
