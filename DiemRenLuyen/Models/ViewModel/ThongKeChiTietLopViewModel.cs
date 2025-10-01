namespace DiemRenLuyen.Models.ViewModel
{
    public class ThongKeChiTietLopViewModel
    {
        public string MaSV { get; set; }
        public string HoTen { get; set; }
        public string TenLop { get; set; }
        public string TenKhoa { get; set; }
        public double Diem { get; set; }
        public string TrangThai { get; set; }
        public string DotDanhGia { get; set; }
        public string XepLoai =>
            Diem >= 90 ? "Xuất sắc" :
            Diem >= 80 ? "Tốt" :
            Diem >= 65 ? "Khá" :
            Diem >= 50 ? "Trung bình" : "Yếu";
    }
}
