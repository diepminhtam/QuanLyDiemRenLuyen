namespace DiemRenLuyen.Models.ViewModel
{
    public class ThongKeToanTruongViewModel
    {
        public string DotDanhGia { get; set; }      // HK1 - NH2024
        public int TongSoSinhVien { get; set; }
        public double DiemTrungBinh { get; set; }

        // Phân bố xếp loại
        public int XuatSac { get; set; }
        public int Tot { get; set; }
        public int Kha { get; set; }
        public int TrungBinh { get; set; }
        public int Yeu { get; set; }
    }
}
