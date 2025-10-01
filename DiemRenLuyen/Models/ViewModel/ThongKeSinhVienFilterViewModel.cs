using System.Collections.Generic;

namespace DiemRenLuyen.Models.ViewModel
{
    public class ThongKeSinhVienFilterViewModel
    {
        public string? Keyword { get; set; }
        public string? MaKhoa { get; set; }
        public string? MaLop { get; set; }
        public string? MaDot { get; set; }
        public string? XepLoai { get; set; }

        public List<ThongKeSinhVienViewModel> KetQua { get; set; } = new();
    }
}
