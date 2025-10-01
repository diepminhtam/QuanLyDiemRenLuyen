namespace DiemRenLuyen.Models.ViewModel
{
    public class ThongKeSinhVienViewModel
    {
        public string MaSV { get; set; }

        public string MaDot { get; set; }  // ✅ để hỗ trợ lọc đúng theo maDot

        public string HoTen { get; set; }
        public string TenLop { get; set; }
        public string TenKhoa { get; set; }

        public double Diem { get; set; }  // ✅ Sửa từ float → double

        public string TrangThai { get; set; }
        public string DotDanhGia { get; set; }

        public int HocKy { get; set; }
        public string NamHoc { get; set; }

    }
}
