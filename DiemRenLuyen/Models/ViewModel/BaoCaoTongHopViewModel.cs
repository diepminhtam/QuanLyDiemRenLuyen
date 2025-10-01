using System.Collections.Generic;

namespace DiemRenLuyen.Models.ViewModel
{
    public class BaoCaoTongHopViewModel
    {
        public string DotDanhGia { get; set; }          // VD: "HK1 - NH2024"
        public double DiemTrungBinhToanTruong { get; set; }
        public int SoLuongChuaNop { get; set; }

        public List<TyLeHoanThanhTheoKhoaVM> TyLeHoanThanhTheoKhoa { get; set; }
    }

    public class TyLeHoanThanhTheoKhoaVM
    {
        public string TenKhoa { get; set; }
        public int TongSV { get; set; }
        public int SoSVDaNop { get; set; }
        public double TyLeHoanThanh { get; set; } // Tính theo %
    }
}
