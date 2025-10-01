using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using DiemRenLuyen.Models.SinhVienModels;

namespace DiemRenLuyen.Models.CTSVModels
{
    [Table("XacNhanKhoa")]
    public class XacNhanKhoa
    {
        [StringLength(15)]
        [ForeignKey("DotDanhGia")]
        public string MaDot { get; set; } = null!;

        [StringLength(15)]
        [ForeignKey("Khoa")]
        public string MaKhoa { get; set; } = null!;

        [StringLength(15)]
        [ForeignKey("Lop")]
        public string MaLop { get; set; } = null!;

        [Display(Name = "Ngày xác nhận")]
        public DateTime NgayXacNhan { get; set; }

        public string? GhiChu { get; set; }

        public bool TrangThai { get; set; } = false;

        // Navigation properties
        public Lop Lop { get; set; } = null!;
        public Khoa Khoa { get; set; } = null!;
        public DotDanhGia DotDanhGia { get; set; } = null!;
    }

}
