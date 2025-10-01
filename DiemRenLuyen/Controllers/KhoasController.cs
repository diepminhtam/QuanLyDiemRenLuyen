//using DiemRenLuyen.Data;
//using DiemRenLuyen.Models.CTSVModels;
//using DiemRenLuyen.Models.GiangVienViewModels;
//using DiemRenLuyen.Models.KhoaViewModels;
//using DiemRenLuyen.Models.SinhVienModels;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;

//namespace DiemRenLuyen.Controllers
//{
//    public class KhoasController : Controller
//    {
//        public IActionResult Index()
//        {
//            var maKhoa = HttpContext.Session.GetString("Ma");
//            if (string.IsNullOrEmpty(maKhoa))
//                return RedirectToAction("Index", "TaiKhoans"); // Chưa đăng nhập

//            var khoa = _context.Khoa.FirstOrDefault(k => k.MaKhoa == maKhoa);
//            ViewBag.TenKhoa = khoa?.TenKhoa ?? "";
//            return View();
//        }

//        private readonly DiemRenLuyenContext _context;

//        public KhoasController(DiemRenLuyenContext context)
//        {
//            _context = context;
//        }

//        public IActionResult PhieuChoDuyet(string lop = "")
//        {       
//            // 1. Lấy MaKhoa từ session
//            var maKhoa = HttpContext.Session.GetString("Ma");
//            var tenKhoa = _context.Khoa.FirstOrDefault(k => k.MaKhoa == maKhoa)?.TenKhoa;
//            ViewBag.TenKhoa = tenKhoa;
//            if (string.IsNullOrEmpty(maKhoa))
//                return RedirectToAction("Index", "TaiKhoans"); // chưa đăng nhập

//            // 2. Lấy danh sách lớp thuộc khoa đó
//            var dsLop = _context.Lop
//                .Where(l => l.MaKhoa == maKhoa)
//                .Select(l => l.TenLop)
//                .Distinct()
//                .ToList();
//            ViewBag.DanhSachLop = dsLop;
//            ViewBag.LopDangChon = lop;
//            bool coTheDuyet = false;
//            int soPhieuDaDuyet = 0;
//            int sySo = 0;

//            if (!string.IsNullOrEmpty(lop))
//            {
//                var lopObj = _context.Lop
//                    .Include(l => l.SinhViens)
//                    .FirstOrDefault(l => l.TenLop == lop && l.MaKhoa == maKhoa);

//                if (lopObj != null)
//                {
//                    sySo = lopObj.SinhViens.Count;

//                    var maSVs = lopObj.SinhViens.Select(s => s.MaSV).ToList();

//                    soPhieuDaDuyet = _context.PhieuDanhGia
//                        .Include(p => p.DuyetPhieu)
//                        .Count(p =>
//                            maSVs.Contains(p.MaSV) &&
//                            p.DuyetPhieu != null &&
//                            p.DuyetPhieu.TrangThai == true);

//                    coTheDuyet = (soPhieuDaDuyet == sySo && sySo > 0);
//                }
//            }

//            ViewBag.CoTheDuyet = coTheDuyet;
//            ViewBag.SoPhieuDaDuyet = soPhieuDaDuyet;
//            ViewBag.SySo = sySo;
//            // 3. Lọc danh sách phiếu đã duyệt, chỉ lấy sinh viên thuộc lớp của khoa đó
//            var query = _context.PhieuDanhGia
//                .Include(p => p.SinhVien)
//                    .ThenInclude(sv => sv.Lop)
//                .Include(p => p.DuyetPhieu)
//                .Include(p => p.DotDanhGia)
//                .Where(p =>
//                    p.DuyetPhieu != null &&
//                    p.DuyetPhieu.TrangThai == true &&
//                    p.SinhVien.Lop.MaKhoa == maKhoa
//                );

//            if (!string.IsNullOrEmpty(lop))
//            {
//                query = query.Where(p => p.SinhVien.Lop.TenLop == lop);
//            }

//            var dsPhieu = query.Select(p => new PhieuChoDuyetViewModel
//            {
//                MaPhieu = p.MaPhieu,
//                MaSV = p.SinhVien.MaSV,
//                HoTen = p.SinhVien.HoTen,
//                Lop = p.SinhVien.Lop.TenLop,
//                DotDanhGia = $"{p.DotDanhGia.HocKy} - {p.DotDanhGia.NamHoc}",
//                DiemTongCong = p.DuyetPhieu.DiemDeXuat,
//                XepLoai = p.XepLoai
//            }).ToList();

//            return View(dsPhieu);
//        }

//        public IActionResult ChiTietPhieu(string maPhieu)
//        {
//            var ma = HttpContext.Session.GetString("Ma");
//            var tenKhoa = _context.Khoa.FirstOrDefault(k => k.MaKhoa == ma)?.TenKhoa;
//            ViewBag.TenKhoa = tenKhoa;
//            if (string.IsNullOrEmpty(maPhieu)) return NotFound();

//            var phieu = _context.PhieuDanhGia
//                .Include(p => p.SinhVien)
//                .FirstOrDefault(p => p.MaPhieu == maPhieu);
//            if (phieu == null) return NotFound();

//            var chiTiet = _context.ChiTietPhieu
//                .Include(ct => ct.TieuChi)
//                .Where(ct => ct.MaPhieu == maPhieu)
//                .ToList();

//            var minhChung = _context.MinhChung
//                .Where(mc => mc.MaPhieu == maPhieu)
//                .ToList();

//            var vm = new DuyetPhieuViewModel
//            {
//                MaPhieu = phieu.MaPhieu,
//                MaSV = phieu.MaSV,
//                HoTenSV = phieu.SinhVien.HoTen,
//                NgayNop = phieu.NgayNop,
//                DanhSachChiTiet = chiTiet.Select(ct => new ChiTietPhieuViewModel
//                {
//                    MaTC = ct.MaTC,
//                    TenTieuChi = ct.TieuChi.TenTieuChi,
//                    DiemSV = (float)ct.DiemSV,
//                    MucDiemToiDa = ct.TieuChi.MucDiemToiDa,
//                    TepMinhChung = minhChung.FirstOrDefault(m => m.MaTC == ct.MaTC)?.TepDinhKem
//                }).ToList()
//            };

//            return View(vm);
//        }

//        [HttpPost]
//        public IActionResult XepLoaiVaDuyet(string lop)
//        {
//            if (string.IsNullOrEmpty(lop))
//            {
//                TempData["Error"] = "Vui lòng chọn lớp trước khi thực hiện.";
//                return RedirectToAction("PhieuChoDuyet");
//            }

//            var danhSachPhieu = _context.PhieuDanhGia
//                .Include(p => p.SinhVien)
//                    .ThenInclude(sv => sv.Lop)
//                        .ThenInclude(l => l.Khoa)
//                .Include(p => p.DuyetPhieu)
//                .Include(p => p.DotDanhGia)
//                .Where(p =>
//                    p.SinhVien != null &&
//                    p.SinhVien.Lop != null &&
//                    p.SinhVien.Lop.TenLop == lop &&
//                    p.DuyetPhieu != null &&
//                    p.DuyetPhieu.TrangThai == true)
//                .ToList();

//            if (!danhSachPhieu.Any())
//            {
//                TempData["Error"] = "Không có phiếu nào cần duyệt.";
//                return RedirectToAction("PhieuChoDuyet", new { lop });
//            }

//            var firstPhieu = danhSachPhieu.FirstOrDefault();
//            if (firstPhieu?.SinhVien?.Lop == null || firstPhieu.DotDanhGia == null)
//            {
//                TempData["Error"] = "Dữ liệu phiếu không đầy đủ (thiếu lớp, khoa hoặc đợt đánh giá).";
//                return RedirectToAction("PhieuChoDuyet", new { lop });
//            }

//            var maDot = firstPhieu.DotDanhGia.MaDot;
//            var maKhoa = firstPhieu.SinhVien.Lop.MaKhoa;
//            var maLop = firstPhieu.SinhVien.Lop.MaLop;

//            var daTonTai = _context.XacNhanKhoas
//                .Any(x => x.MaDot == maDot && x.MaKhoa == maKhoa && x.MaLop == maLop);

//            if (!daTonTai)
//            {
//                var xacNhan = new XacNhanKhoa
//                {
//                    MaDot = maDot,
//                    MaKhoa = maKhoa,
//                    MaLop = maLop,
//                    NgayXacNhan = DateTime.Now,
//                    TrangThai = true
//                };
//                _context.XacNhanKhoas.Add(xacNhan);
//            }

//            foreach (var phieu in danhSachPhieu)
//            {
//                var diem = phieu.DuyetPhieu?.DiemDeXuat ?? 0;
//                phieu.XepLoai = diem switch
//                {
//                    >= 90 => "Xuất sắc",
//                    >= 80 => "Giỏi",
//                    >= 65 => "Khá",
//                    >= 50 => "Trung bình",
//                    >= 35 => "Yếu",
//                    _ => "Kém"
//                };
//            }

//            _context.SaveChanges();
//            TempData["Success"] = "Đã xếp loại và xác nhận thành công.";
//            return RedirectToAction("PhieuChoDuyet", new { lop });
//        }


//    }
//}
using DiemRenLuyen.Data;
using DiemRenLuyen.Models.CTSVModels;
using DiemRenLuyen.Models.GiangVienViewModels;
using DiemRenLuyen.Models.KhoaViewModels;
using DiemRenLuyen.Models.SinhVienModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ClosedXML.Excel; // Thêm thư viện này để xuất Excel
using System.IO;

namespace DiemRenLuyen.Controllers
{
    public class KhoasController : Controller
    {
        public IActionResult Index()
        {
            var maKhoa = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans"); // Chưa đăng nhập

            var khoa = _context.Khoa.FirstOrDefault(k => k.MaKhoa == maKhoa);
            ViewBag.TenKhoa = khoa?.TenKhoa ?? "";
            return View();
        }

        private readonly DiemRenLuyenContext _context;

        public KhoasController(DiemRenLuyenContext context)
        {
            _context = context;
        }

        public IActionResult PhieuChoDuyet(string lop = "")
        {
            var maKhoa = HttpContext.Session.GetString("Ma");
            var tenKhoa = _context.Khoa.FirstOrDefault(k => k.MaKhoa == maKhoa)?.TenKhoa;
            ViewBag.TenKhoa = tenKhoa;
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans");

            // Debug: Kiểm tra MaKhoa từ session
            Console.WriteLine($"PhieuChoDuyet - MaKhoa từ session: {maKhoa}");

            var dsLop = _context.Lop
                .Where(l => l.MaKhoa == maKhoa)
                .Select(l => l.TenLop)
                .Distinct()
                .ToList();
            ViewBag.DanhSachLop = dsLop;
            ViewBag.LopDangChon = lop;
            bool coTheDuyet = false;
            int soPhieuDaDuyet = 0;
            int sySo = 0;

            var dsPhieu = new List<PhieuChoDuyetViewModel>();

            if (!string.IsNullOrEmpty(lop))
            {
                var lopObj = _context.Lop
                    .Include(l => l.SinhViens)
                    .FirstOrDefault(l => l.TenLop == lop && l.MaKhoa == maKhoa);

                if (lopObj != null)
                {
                    sySo = lopObj.SinhViens.Count;
                    var maSVs = lopObj.SinhViens.Select(s => s.MaSV).ToList();

                    soPhieuDaDuyet = _context.PhieuDanhGia
                        .Include(p => p.DuyetPhieu)
                        .Count(p =>
                            maSVs.Contains(p.MaSV) &&
                            p.DuyetPhieu != null &&
                            p.DuyetPhieu.TrangThai == true);

                    var daXacNhan = _context.XacNhanKhoas
                        .Any(x => x.MaLop == lopObj.MaLop && x.TrangThai == true);

                    // Debug: Kiểm tra trạng thái xác nhận và số phiếu
                    Console.WriteLine($"PhieuChoDuyet - Lop: {lop}, MaLop: {lopObj.MaLop}, Sĩ số: {sySo}, Số phiếu đã duyệt: {soPhieuDaDuyet}, Đã xác nhận: {daXacNhan}");

                    coTheDuyet = (soPhieuDaDuyet == sySo && sySo > 0 && !daXacNhan);

                    if (!daXacNhan)
                    {
                        var query = _context.PhieuDanhGia
                            .Include(p => p.SinhVien)
                                .ThenInclude(sv => sv.Lop)
                            .Include(p => p.DuyetPhieu)
                            .Include(p => p.DotDanhGia)
                            .Where(p =>
                                p.DuyetPhieu != null &&
                                p.DuyetPhieu.TrangThai == true &&
                                p.SinhVien.Lop.MaKhoa == maKhoa &&
                                p.SinhVien.Lop.TenLop == lop &&
                                !_context.XacNhanKhoas.Any(x => x.MaLop == p.SinhVien.Lop.MaLop && x.MaDot == p.MaDot && x.TrangThai == true)
                            );

                        // Debug: Kiểm tra số lượng và chi tiết phiếu
                        Console.WriteLine($"PhieuChoDuyet (lớp {lop}) - Số lượng phiếu: {query.Count()}");
                        foreach (var p in query)
                        {
                            Console.WriteLine($"→ MaPhieu: {p.MaPhieu}, MaSV: {p.MaSV}, MaLop: {p.SinhVien.Lop.TenLop}, MaDot: {p.MaDot}, DiemDeXuat: {p.DuyetPhieu.DiemDeXuat}");
                        }

                        dsPhieu = query.Select(p => new PhieuChoDuyetViewModel
                        {
                            MaPhieu = p.MaPhieu,
                            MaSV = p.SinhVien.MaSV,
                            HoTen = p.SinhVien.HoTen,
                            Lop = p.SinhVien.Lop.TenLop,
                            DotDanhGia = $"{p.DotDanhGia.HocKy} - {p.DotDanhGia.NamHoc}",
                            DiemTongCong = p.DuyetPhieu.DiemDeXuat,
                            XepLoai = p.XepLoai
                        }).ToList();
                    }
                }
            }
            else
            {
                var query = _context.PhieuDanhGia
                    .Include(p => p.SinhVien)
                        .ThenInclude(sv => sv.Lop)
                    .Include(p => p.DuyetPhieu)
                    .Include(p => p.DotDanhGia)
                    .Where(p =>
                        p.DuyetPhieu != null &&
                        p.DuyetPhieu.TrangThai == true &&
                        p.SinhVien.Lop.MaKhoa == maKhoa &&
                        !_context.XacNhanKhoas.Any(x => x.MaLop == p.SinhVien.Lop.MaLop && x.MaDot == p.MaDot && x.TrangThai == true)
                    );

                // Debug: Kiểm tra số lượng và chi tiết phiếu
                Console.WriteLine($"PhieuChoDuyet (không chọn lớp) - Số lượng phiếu: {query.Count()}");
                foreach (var p in query)
                {
                    Console.WriteLine($"→ MaPhieu: {p.MaPhieu}, MaSV: {p.MaSV}, MaLop: {p.SinhVien.Lop.TenLop}, MaDot: {p.MaDot}, DiemDeXuat: {p.DuyetPhieu.DiemDeXuat}");
                }

                dsPhieu = query.Select(p => new PhieuChoDuyetViewModel
                {
                    MaPhieu = p.MaPhieu,
                    MaSV = p.SinhVien.MaSV,
                    HoTen = p.SinhVien.HoTen,
                    Lop = p.SinhVien.Lop.TenLop,
                    DotDanhGia = $"{p.DotDanhGia.HocKy} - {p.DotDanhGia.NamHoc}",
                    DiemTongCong = p.DuyetPhieu.DiemDeXuat,
                    XepLoai = p.XepLoai
                }).ToList();
            }

            ViewBag.CoTheDuyet = coTheDuyet;
            ViewBag.SoPhieuDaDuyet = soPhieuDaDuyet;
            ViewBag.SySo = sySo;

            return View(dsPhieu);
        }

        public IActionResult ChiTietPhieu(string maPhieu)
        {
            var ma = HttpContext.Session.GetString("Ma");
            var tenKhoa = _context.Khoa.FirstOrDefault(k => k.MaKhoa == ma)?.TenKhoa;
            ViewBag.TenKhoa = tenKhoa;
            if (string.IsNullOrEmpty(maPhieu)) return NotFound();

            var phieu = _context.PhieuDanhGia
                .Include(p => p.SinhVien)
                .FirstOrDefault(p => p.MaPhieu == maPhieu);
            if (phieu == null) return NotFound();

            var chiTiet = _context.ChiTietPhieu
                .Include(ct => ct.TieuChi)
                .Where(ct => ct.MaPhieu == maPhieu)
                .ToList();

            var minhChung = _context.MinhChung
                .Where(mc => mc.MaPhieu == maPhieu)
                .ToList();

            var vm = new DuyetPhieuViewModel
            {
                MaPhieu = phieu.MaPhieu,
                MaSV = phieu.MaSV,
                HoTenSV = phieu.SinhVien.HoTen,
                NgayNop = phieu.NgayNop,
                DanhSachChiTiet = chiTiet.Select(ct => new ChiTietPhieuViewModel
                {
                    MaTC = ct.MaTC,
                    TenTieuChi = ct.TieuChi.TenTieuChi,
                    DiemSV = (float)ct.DiemSV,
                    MucDiemToiDa = ct.TieuChi.MucDiemToiDa,
                    TepMinhChung = minhChung.FirstOrDefault(m => m.MaTC == ct.MaTC)?.TepDinhKem
                }).ToList()
            };

            return View(vm);
        }

        [HttpPost]
        public IActionResult XepLoaiVaDuyet(string lop)
        {
            if (string.IsNullOrEmpty(lop))
            {
                TempData["Error"] = "Vui lòng chọn lớp trước khi thực hiện.";
                return RedirectToAction("PhieuChoDuyet");
            }

            var danhSachPhieu = _context.PhieuDanhGia
                .Include(p => p.SinhVien)
                    .ThenInclude(sv => sv.Lop)
                        .ThenInclude(l => l.Khoa)
                .Include(p => p.DuyetPhieu)
                .Include(p => p.DotDanhGia)
                .Where(p =>
                    p.SinhVien != null &&
                    p.SinhVien.Lop != null &&
                    p.SinhVien.Lop.TenLop == lop &&
                    p.DuyetPhieu != null &&
                    p.DuyetPhieu.TrangThai == true)
                .ToList();

            if (!danhSachPhieu.Any())
            {
                TempData["Error"] = "Không có phiếu nào cần duyệt.";
                return RedirectToAction("PhieuChoDuyet", new { lop });
            }

            var firstPhieu = danhSachPhieu.FirstOrDefault();
            if (firstPhieu?.SinhVien?.Lop == null || firstPhieu.DotDanhGia == null)
            {
                TempData["Error"] = "Dữ liệu phiếu không đầy đủ (thiếu lớp, khoa hoặc đợt đánh giá).";
                return RedirectToAction("PhieuChoDuyet", new { lop });
            }

            var maDot = firstPhieu.DotDanhGia.MaDot;
            var maKhoa = firstPhieu.SinhVien.Lop.MaKhoa;
            var maLop = firstPhieu.SinhVien.Lop.MaLop;

            var daTonTai = _context.XacNhanKhoas
                .Any(x => x.MaDot == maDot && x.MaKhoa == maKhoa && x.MaLop == maLop);

            if (!daTonTai)
            {
                var xacNhan = new XacNhanKhoa
                {
                    MaDot = maDot,
                    MaKhoa = maKhoa,
                    MaLop = maLop,
                    NgayXacNhan = DateTime.Now,
                    TrangThai = true
                };
                _context.XacNhanKhoas.Add(xacNhan);
            }

            foreach (var phieu in danhSachPhieu)
            {
                var diem = phieu.DuyetPhieu?.DiemDeXuat ?? 0;
                phieu.XepLoai = diem switch
                {
                    >= 90 => "Xuất sắc",
                    >= 80 => "Giỏi",
                    >= 65 => "Khá",
                    >= 50 => "Trung bình",
                    >= 35 => "Yếu",
                    _ => "Kém"
                };
            }

            _context.SaveChanges();
            TempData["Success"] = "Đã xếp loại và xác nhận thành công.";
            return RedirectToAction("PhieuChoDuyet", new { lop });
        }

        // Action Thống kê
        public IActionResult ThongKe(string lop = "")
        {
            var maKhoa = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans");

            var tenKhoa = _context.Khoa.FirstOrDefault(k => k.MaKhoa == maKhoa)?.TenKhoa;
            ViewBag.TenKhoa = tenKhoa;

            // Lấy danh sách lớp
            var dsLop = _context.Lop
                .Where(l => l.MaKhoa == maKhoa)
                .Select(l => l.TenLop)
                .Distinct()
                .ToList();
            ViewBag.DanhSachLop = dsLop;
            ViewBag.LopDangChon = lop;

            // Lấy danh sách phiếu đã duyệt
            var query = _context.PhieuDanhGia
                .Include(p => p.SinhVien)
                    .ThenInclude(sv => sv.Lop)
                .Include(p => p.DuyetPhieu)
                .Include(p => p.DotDanhGia)
                .Where(p =>
                    p.DuyetPhieu != null &&
                    p.DuyetPhieu.TrangThai == true &&
                    p.SinhVien.Lop.MaKhoa == maKhoa);

            if (!string.IsNullOrEmpty(lop))
                query = query.Where(p => p.SinhVien.Lop.TenLop == lop);

            var dsPhieu = query.Select(p => new ThongKePhieuViewModel
            {
                MaPhieu = p.MaPhieu,
                MaSV = p.SinhVien.MaSV,
                HoTen = p.SinhVien.HoTen,
                Lop = p.SinhVien.Lop.TenLop,
                DotDanhGia = $"{p.DotDanhGia.HocKy} - {p.DotDanhGia.NamHoc}",
                DiemTongCong = (float)p.DuyetPhieu.DiemDeXuat,
                XepLoai = p.XepLoai ?? ""
            }).ToList();

            return View(dsPhieu);
        }

        // Action xuất Excel
        public IActionResult ExportThongKe(string lop = "")
        {
            var maKhoa = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans");

            var query = _context.PhieuDanhGia
                .Include(p => p.SinhVien)
                    .ThenInclude(sv => sv.Lop)
                .Include(p => p.DuyetPhieu)
                .Include(p => p.DotDanhGia)
                .Where(p =>
                    p.DuyetPhieu != null &&
                    p.DuyetPhieu.TrangThai == true &&
                    p.SinhVien.Lop.MaKhoa == maKhoa);

            if (!string.IsNullOrEmpty(lop))
                query = query.Where(p => p.SinhVien.Lop.TenLop == lop);

            var dsPhieu = query.Select(p => new ThongKePhieuViewModel
            {
                MaPhieu = p.MaPhieu,
                MaSV = p.SinhVien.MaSV,
                HoTen = p.SinhVien.HoTen,
                Lop = p.SinhVien.Lop.TenLop,
                DotDanhGia = $"{p.DotDanhGia.HocKy} - {p.DotDanhGia.NamHoc}",
                DiemTongCong = (float)p.DuyetPhieu.DiemDeXuat,
                XepLoai = p.XepLoai ?? ""
            }).ToList();

            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("ThongKePhieu");

                // Định nghĩa style cho tiêu đề
                var headerRange = worksheet.Range(1, 1, 1, 8);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
                headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                // Tiêu đề cột
                worksheet.Cell(1, 1).Value = "STT";
                worksheet.Cell(1, 2).Value = "Mã phiếu";
                worksheet.Cell(1, 3).Value = "Mã SV";
                worksheet.Cell(1, 4).Value = "Họ tên";
                worksheet.Cell(1, 5).Value = "Lớp";
                worksheet.Cell(1, 6).Value = "Đợt đánh giá";
                worksheet.Cell(1, 7).Value = "Điểm";
                worksheet.Cell(1, 8).Value = "Xếp loại";

                // Ghi dữ liệu
                for (int i = 0; i < dsPhieu.Count; i++)
                {
                    var item = dsPhieu[i];
                    int row = i + 2;

                    worksheet.Cell(row, 1).Value = i + 1;
                    worksheet.Cell(row, 2).Value = item.MaPhieu;
                    worksheet.Cell(row, 3).Value = item.MaSV;
                    worksheet.Cell(row, 4).Value = item.HoTen;
                    worksheet.Cell(row, 5).Value = item.Lop;
                    worksheet.Cell(row, 6).Value = item.DotDanhGia;
                    worksheet.Cell(row, 7).Value = item.DiemTongCong;
                    worksheet.Cell(row, 8).Value = item.XepLoai;

                    // Căn lề cho dữ liệu
                    worksheet.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    worksheet.Cell(row, 7).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    // Viền cho từng ô
                    for (int col = 1; col <= 8; col++)
                    {
                        worksheet.Cell(row, col).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        worksheet.Cell(row, col).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                        worksheet.Cell(row, col).Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                    }
                }

                // Tự động điều chỉnh độ rộng các cột
                worksheet.Columns(1, 8).AdjustToContents();

                // Đặt độ cao cho hàng tiêu đề
                worksheet.Row(1).Height = 25;

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();
                    return File(content,
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        $"ThongKePhieu_{DateTime.Now:yyyyMMddHHmmss}.xlsx");
                }
            }
        }

        // Danh sách lớp của khoa đang đăng nhập
        public IActionResult QuanLyLop()
        {
            var maKhoa = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans");

            var dsLop = _context.Lop
                .Include(l => l.GiangVien)
                .Where(l => l.MaKhoa == maKhoa)
                .ToList();

            return View(dsLop);
        }

        // Danh sách sinh viên của lớp
        public IActionResult DanhSachSinhVien(string maLop)
        {
            if (string.IsNullOrEmpty(maLop))
                return NotFound();

            var maKhoa = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans");

            var lop = _context.Lop
                .FirstOrDefault(l => l.MaLop == maLop && l.MaKhoa == maKhoa);

            if (lop == null)
                return NotFound();

            var dsSinhVien = _context.SinhVien
                .Where(sv => sv.MaLop == maLop)
                .ToList();

            ViewBag.TenLop = lop.TenLop;
            ViewBag.MaLop = maLop;

            return View(dsSinhVien);
        }

        // Tạo lớp mới (GET)
        public IActionResult TaoLop()
        {
            var maKhoa = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans");

            ViewBag.MaKhoa = maKhoa;
            var dsGiangVien = _context.GiangVien.Where(gv => gv.MaKhoa == maKhoa).ToList();
            ViewBag.DanhSachGiangVien = dsGiangVien;

            return View();
        }

        // Tạo lớp mới (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult TaoLop(Lop lop)
        {
            var maKhoa = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans");

            lop.MaKhoa = maKhoa;

            if (ModelState.IsValid)
            {
                _context.Lop.Add(lop);
                _context.SaveChanges();
                return RedirectToAction(nameof(QuanLyLop));
            }

            var dsGiangVien = _context.GiangVien.Where(gv => gv.MaKhoa == maKhoa).ToList();
            ViewBag.DanhSachGiangVien = dsGiangVien;
            ViewBag.MaKhoa = maKhoa;

            return View(lop);
        }

        // Sửa lớp (GET)
        public IActionResult ChinhSuaLop(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var maKhoa = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans");

            var lop = _context.Lop.Find(id);
            if (lop == null || lop.MaKhoa != maKhoa)
                return NotFound();

            var dsGiangVien = _context.GiangVien.Where(gv => gv.MaKhoa == maKhoa).ToList();
            ViewBag.DanhSachGiangVien = dsGiangVien;
            ViewBag.MaKhoa = maKhoa;

            return View(lop);
        }

        // Sửa lớp (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChinhSuaLop(string id, Lop lop)
        {
            var maKhoa = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans");

            if (id != lop.MaLop)
                return NotFound();

            lop.MaKhoa = maKhoa;

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(lop);
                    _context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Lop.Any(e => e.MaLop == id && e.MaKhoa == maKhoa))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction(nameof(QuanLyLop));
            }

            var dsGiangVien = _context.GiangVien.Where(gv => gv.MaKhoa == maKhoa).ToList();
            ViewBag.DanhSachGiangVien = dsGiangVien;
            ViewBag.MaKhoa = maKhoa;

            return View(lop);
        }

        // Xóa lớp (GET)
        public IActionResult XoaLop(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var maKhoa = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans");

            var lop = _context.Lop
                .Include(l => l.GiangVien)
                .FirstOrDefault(l => l.MaLop == id && l.MaKhoa == maKhoa);

            if (lop == null)
                return NotFound();

            return View(lop);
        }

        // Xóa lớp (POST)
        [HttpPost, ActionName("XoaLop")]
        [ValidateAntiForgeryToken]
        public IActionResult XoaLopConfirmed(string id)
        {
            var maKhoa = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maKhoa))
                return RedirectToAction("Index", "TaiKhoans");

            var lop = _context.Lop.Find(id);
            if (lop != null && lop.MaKhoa == maKhoa)
            {
                _context.Lop.Remove(lop);
                _context.SaveChanges();
            }

            return RedirectToAction(nameof(QuanLyLop));
        }
    }
}
