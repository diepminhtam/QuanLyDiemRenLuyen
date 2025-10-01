using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DiemRenLuyen.Data;
using DiemRenLuyen.Models.SinhVienModels;
using DiemRenLuyen.Models.ViewModel;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.IO;
using System.Threading.Tasks;
using DiemRenLuyen.Services;
using QuestPDF.Helpers;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;



namespace sieunhanPCTSV.Controllers
{
    public class ThongKeController : Controller
    {
        private readonly DiemRenLuyenContext _context;

        public ThongKeController(DiemRenLuyenContext context)
        {
            _context = context;
        }
        public async Task<IActionResult> LopList()
        {
            var lops = await _context.Lop.ToListAsync();
            return View(lops);
        }
        public async Task<IActionResult> Index(string? maDot)
        {
            // Lấy danh sách các đợt đánh giá để chọn
            ViewBag.DanhSachDot = await _context.DotDanhGias.ToListAsync();

            var query = from pdg in _context.PhieuDanhGia
                        join sv in _context.SinhVien on pdg.MaSV equals sv.MaSV
                        join lop in _context.Lop on sv.MaLop equals lop.MaLop
                        join khoa in _context.Khoa on lop.MaKhoa equals khoa.MaKhoa
                        where pdg.TrangThai == true

                        select new
                        {
                            Khoa = khoa.TenKhoa,
                            Lop = lop.TenLop,
                            Diem = pdg.TongDiem,
                            Dot = pdg.MaDot
                        };

            if (!string.IsNullOrEmpty(maDot))
            {
                query = query.Where(x => x.Dot == maDot);
            }

            var ketQua = query
                .GroupBy(x => new { x.Khoa, x.Lop })
                .Select(g => new ThongKeViewModel
                {
                    TenKhoa = g.Key.Khoa,
                    TenLop = g.Key.Lop,
                    SoLuong = g.Count(),
                    DiemTB = g.Average(x => x.Diem)
                });

            var list = await ketQua.ToListAsync();

            ViewBag.ChartLabels = list
                .Select(x => x.TenKhoa)
                .Distinct()
                .ToList();

            ViewBag.ChartValues = list
                .GroupBy(x => x.TenKhoa)
                .Select(g => Math.Round(g.Average(x => x.DiemTB), 2)) // Làm tròn điểm
                .ToList();

            return View(list);
        }

        // GET: ThongKe/SinhVien
        public async Task<IActionResult> SinhVien(string? maDot, int? hocKy, string? namHoc, string? trangThai, string? xepLoai)
        {
            ViewBag.DanhSachDot = await _context.DotDanhGias.ToListAsync();

            var query = from pdg in _context.PhieuDanhGia
                        join sv in _context.SinhVien on pdg.MaSV equals sv.MaSV
                        join lop in _context.Lop on sv.MaLop equals lop.MaLop
                        join khoa in _context.Khoa on lop.MaKhoa equals khoa.MaKhoa
                        join dot in _context.DotDanhGias on pdg.MaDot equals dot.MaDot
                        select new ThongKeSinhVienViewModel
                        {
                            MaSV = sv.MaSV,
                            HoTen = sv.HoTen,
                            TenLop = lop.TenLop,
                            TenKhoa = khoa.TenKhoa,
                            Diem = pdg.TongDiem,
                            TrangThai = pdg.TrangThai ? "Đã duyệt" : "Chưa duyệt",
                            DotDanhGia = $"HK{dot.HocKy} - NH{dot.NamHoc}",
                            MaDot = pdg.MaDot,
                            HocKy = dot.HocKy,
                            NamHoc = dot.NamHoc
                        };

            // ✅ Lọc nâng cao
            if (!string.IsNullOrEmpty(maDot))
                query = query.Where(x => x.MaDot == maDot);

            if (hocKy.HasValue)
                query = query.Where(x => x.HocKy == hocKy.Value);

            if (!String.IsNullOrEmpty(namHoc))
                query = query.Where(x => x.NamHoc == namHoc);

            if (!string.IsNullOrEmpty(trangThai))
                query = query.Where(x => x.TrangThai == trangThai);

            if (!string.IsNullOrEmpty(xepLoai))
            {
                query = query.Where(x =>
                    (xepLoai == "XuatSac" && x.Diem >= 90) ||
                    (xepLoai == "Tot" && x.Diem >= 80 && x.Diem < 90) ||
                    (xepLoai == "Kha" && x.Diem >= 65 && x.Diem < 80) ||
                    (xepLoai == "TrungBinh" && x.Diem >= 50 && x.Diem < 65) ||
                    (xepLoai == "Yeu" && x.Diem < 50)
                );
            }

            return View(await query.ToListAsync());
        }


        // GET: ThongKe/ExportExcel
        [HttpGet]
        public async Task<IActionResult> XuatExcel(string? maDot)
        {
            ExcelPackage.License.SetNonCommercialPersonal("Your Full Name or Team Name");

            var danhSach = await _context.PhieuDanhGia
                .Include(p => p.SinhVien)
                    .ThenInclude(sv => sv.Lop)
                        .ThenInclude(l => l.Khoa)
                .Include(p => p.DotDanhGia)
                .Where(p => string.IsNullOrEmpty(maDot) || p.MaDot == maDot) // ✅ Lọc theo đợt nếu có
                .Select(p => new
                {
                    p.SinhVien.MaSV,
                    p.SinhVien.HoTen,
                    Lop = p.SinhVien.Lop.TenLop,
                    Khoa = p.SinhVien.Lop.Khoa.TenKhoa,
                    Diem = p.TongDiem,
                    TrangThai = p.TrangThai ? "Đã duyệt" : "Chưa duyệt",
                    Dot = $"HK{p.DotDanhGia.HocKy} - NH{p.DotDanhGia.NamHoc}"
                })
                .ToListAsync();

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("ThongKe");

            ws.Cells["A1:G1"].Merge = true;
            ws.Cells["A1"].Value = "BÁO CÁO ĐIỂM RÈN LUYỆN";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Font.Size = 14;
            ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            string[] headers = { "Mã SV", "Họ tên", "Lớp", "Khoa", "Điểm", "Trạng thái", "Đợt đánh giá" };
            for (int i = 0; i < headers.Length; i++)
            {
                ws.Cells[3, i + 1].Value = headers[i];
                ws.Cells[3, i + 1].Style.Font.Bold = true;
                ws.Cells[3, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[3, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
            }

            int row = 4;
            foreach (var item in danhSach)
            {
                ws.Cells[row, 1].Value = item.MaSV;
                ws.Cells[row, 2].Value = item.HoTen;
                ws.Cells[row, 3].Value = item.Lop;
                ws.Cells[row, 4].Value = item.Khoa;
                ws.Cells[row, 5].Value = item.Diem;
                ws.Cells[row, 6].Value = item.TrangThai;
                ws.Cells[row, 7].Value = item.Dot;
                row++;
            }

            ws.Cells[ws.Dimension.Address].AutoFitColumns();

            var stream = new MemoryStream(package.GetAsByteArray());
            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "ThongKeRenLuyen.xlsx");
        }


        // GET: ThongKe/ExportPdf
        public async Task<IActionResult> XuatPDF(string maDot)
        {
            var danhSach = await _context.PhieuDanhGia
                .Where(p => p.MaDot == maDot)
                .Include(p => p.SinhVien)
                    .ThenInclude(sv => sv.Lop)
                        .ThenInclude(l => l.Khoa)
                .Include(p => p.DotDanhGia)
                .Select(p => new ThongKeSinhVienViewModel
                {
                    MaSV = p.SinhVien.MaSV,
                    HoTen = p.SinhVien.HoTen,
                    TenLop = p.SinhVien.Lop.TenLop,
                    TenKhoa = p.SinhVien.Lop.Khoa.TenKhoa,
                    Diem = p.TongDiem,
                    TrangThai = p.TrangThai ? "Đã duyệt" : "Chưa duyệt",
                    DotDanhGia = "HK" + p.DotDanhGia.HocKy.ToString() + " - NH" + p.DotDanhGia.NamHoc.ToString()
                })
                .ToListAsync();

            var pdfBytes = PdfExportService.ExportThongKeToPdf(danhSach);
            return File(pdfBytes, "application/pdf", "ThongKeRenLuyen.pdf");
        }
        // GET: ThongKe/BieuDo
        public IActionResult BieuDoXepLoai()
        {
            var xepLoaiData = _context.PhieuDanhGia
                .Where(p => p.TrangThai == true)
                .Select(p => new
                {
                    Diem = p.TongDiem
                })
                .ToList()
                .GroupBy(p =>
                {
                    if (p.Diem >= 90) return "Xuất sắc";
                    else if (p.Diem >= 80) return "Tốt";
                    else if (p.Diem >= 65) return "Khá";
                    else if (p.Diem >= 50) return "Trung bình";
                    else return "Yếu";
                })
                .Select(g => new
                {
                    XepLoai = g.Key,
                    SoLuong = g.Count()
                }).ToList();

            ViewBag.XepLoaiLabels = xepLoaiData.Select(x => x.XepLoai).ToArray();
            ViewBag.XepLoaiCounts = xepLoaiData.Select(x => x.SoLuong).ToArray();

            return View();
        }

        // GET: ThongKe/Exceltong
        [HttpGet]
        public async Task<IActionResult> XuatExcelThongKe(string? maDot)
        {
            ExcelPackage.License.SetNonCommercialPersonal("Your Name");

            var query = from pdg in _context.PhieuDanhGia
                        join sv in _context.SinhVien on pdg.MaSV equals sv.MaSV
                        join lop in _context.Lop on sv.MaLop equals lop.MaLop
                        join khoa in _context.Khoa on lop.MaKhoa equals khoa.MaKhoa
                        where pdg.TrangThai == true
                        select new
                        {
                            Khoa = khoa.TenKhoa,
                            Lop = lop.TenLop,
                            Diem = pdg.TongDiem,
                            Dot = pdg.MaDot
                        };

            if (!string.IsNullOrEmpty(maDot))
            {
                query = query.Where(x => x.Dot == maDot);
            }

            var ketQua = await query
                .GroupBy(x => new { x.Khoa, x.Lop })
                .Select(g => new
                {
                    TenKhoa = g.Key.Khoa,
                    TenLop = g.Key.Lop,
                    SoLuong = g.Count(),
                    DiemTB = Math.Round(g.Average(x => x.Diem), 2)
                })
                .ToListAsync();

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("ThongKeLop");

            // Tiêu đề
            ws.Cells["A1:D1"].Merge = true;
            ws.Cells["A1"].Value = "THỐNG KÊ ĐIỂM RÈN LUYỆN THEO LỚP";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Font.Size = 14;
            ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            // Header
            string[] headers = { "Tên khoa", "Tên lớp", "Số sinh viên", "Điểm TB" };
            for (int i = 0; i < headers.Length; i++)
            {
                ws.Cells[3, i + 1].Value = headers[i];
                ws.Cells[3, i + 1].Style.Font.Bold = true;
                ws.Cells[3, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[3, i + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
            }

            // Dữ liệu
            int row = 4;
            foreach (var item in ketQua)
            {
                ws.Cells[row, 1].Value = item.TenKhoa;
                ws.Cells[row, 2].Value = item.TenLop;
                ws.Cells[row, 3].Value = item.SoLuong;
                ws.Cells[row, 4].Value = item.DiemTB;
                row++;
            }

            ws.Cells[ws.Dimension.Address].AutoFitColumns();

            var stream = new MemoryStream(package.GetAsByteArray());
            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "ThongKeLop.xlsx");
        }

        public async Task<IActionResult> XuatPDFThongKe(string? maDot)
        {
            var query = from pdg in _context.PhieuDanhGia
                        join sv in _context.SinhVien on pdg.MaSV equals sv.MaSV
                        join lop in _context.Lop on sv.MaLop equals lop.MaLop
                        join khoa in _context.Khoa on lop.MaKhoa equals khoa.MaKhoa
                        where pdg.TrangThai == true
                        select new
                        {
                            Khoa = khoa.TenKhoa,
                            Lop = lop.TenLop,
                            Diem = pdg.TongDiem,
                            Dot = pdg.MaDot
                        };

            if (!string.IsNullOrEmpty(maDot))
            {
                query = query.Where(x => x.Dot == maDot);
            }

            var ketQua = await query
                .GroupBy(x => new { x.Khoa, x.Lop })
                .Select(g => new ThongKeLopViewModel
                {
                    TenKhoa = g.Key.Khoa,
                    TenLop = g.Key.Lop,
                    SoLuong = g.Count(),
                    DiemTB = Math.Round(g.Average(x => x.Diem), 2)
                })
                .ToListAsync();

            var pdfBytes = PdfExportService.ExportThongKeLopToPdf(ketQua);
            return File(pdfBytes, "application/pdf", "ThongKeLop.pdf");
        }

        // GET: ThongKe/ThongKeToanTruong
        public async Task<IActionResult> TongHopToanTruong(string? maDot, int? hocKy, string? namHoc, bool? trangThai, string? xepLoai)
        {
            ViewBag.DanhSachDot = await _context.DotDanhGias.ToListAsync();

            if (string.IsNullOrEmpty(maDot) && !hocKy.HasValue && String.IsNullOrEmpty(namHoc))
                return View();

            var dot = await _context.DotDanhGias
                .FirstOrDefaultAsync(d => d.MaDot == maDot);

            if (dot == null && (hocKy.HasValue && !String.IsNullOrEmpty(namHoc)))
            {
                dot = await _context.DotDanhGias
                    .FirstOrDefaultAsync(d => d.HocKy == hocKy && d.NamHoc == namHoc);
                maDot = dot?.MaDot;
            }

            if (dot == null)
                return NotFound();

            var query = _context.PhieuDanhGia
                .Where(p => p.MaDot == maDot);

            if (trangThai.HasValue)
                query = query.Where(p => p.TrangThai == trangThai.Value);
            else
                query = query.Where(p => p.TrangThai == true); // mặc định

            if (!string.IsNullOrEmpty(xepLoai))
            {
                query = xepLoai switch
                {
                    "XuatSac" => query.Where(p => p.TongDiem >= 90),
                    "Tot" => query.Where(p => p.TongDiem >= 80 && p.TongDiem < 90),
                    "Kha" => query.Where(p => p.TongDiem >= 65 && p.TongDiem < 80),
                    "TrungBinh" => query.Where(p => p.TongDiem >= 50 && p.TongDiem < 65),
                    "Yeu" => query.Where(p => p.TongDiem < 50),
                    _ => query
                };
            }

            var danhSach = await query.ToListAsync();

            var thongKe = new ThongKeToanTruongViewModel
            {
                DotDanhGia = $"HK{dot.HocKy} - NH{dot.NamHoc}",
                TongSoSinhVien = danhSach.Count,
                DiemTrungBinh = danhSach.Any() ? Math.Round(danhSach.Average(p => p.TongDiem), 2) : 0,
                XuatSac = danhSach.Count(p => p.TongDiem >= 90),
                Tot = danhSach.Count(p => p.TongDiem >= 80 && p.TongDiem < 90),
                Kha = danhSach.Count(p => p.TongDiem >= 65 && p.TongDiem < 80),
                TrungBinh = danhSach.Count(p => p.TongDiem >= 50 && p.TongDiem < 65),
                Yeu = danhSach.Count(p => p.TongDiem < 50)
            };

            return View(thongKe);
        }

        // GET: ThongKe/ExportExcelToanTruong
        [HttpGet]
        public async Task<IActionResult> XuatExcelTongHopToanTruong(string? maDot)
        {
            ExcelPackage.License.SetNonCommercialPersonal("Your Full Name or Team Name");

            var dot = await _context.DotDanhGias.FirstOrDefaultAsync(d => d.MaDot == maDot);
            if (dot == null)
                return NotFound();

            var danhSach = await _context.PhieuDanhGia
                .Where(p => p.MaDot == maDot && p.TrangThai == true)
                .ToListAsync();

            var thongKe = new
            {
                Dot = $"HK{dot.HocKy} - NH{dot.NamHoc}",
                TongSV = danhSach.Count,
                DiemTB = danhSach.Any() ? Math.Round(danhSach.Average(p => p.TongDiem), 2) : 0,
                XuatSac = danhSach.Count(p => p.TongDiem >= 90),
                Tot = danhSach.Count(p => p.TongDiem >= 80 && p.TongDiem < 90),
                Kha = danhSach.Count(p => p.TongDiem >= 65 && p.TongDiem < 80),
                TrungBinh = danhSach.Count(p => p.TongDiem >= 50 && p.TongDiem < 65),
                Yeu = danhSach.Count(p => p.TongDiem < 50)
            };

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("ThongKeToanTruong");

            ws.Cells["A1:B1"].Merge = true;
            ws.Cells["A1"].Value = "THỐNG KÊ TỔNG HỢP TOÀN TRƯỜNG";
            ws.Cells["A1"].Style.Font.Bold = true;
            ws.Cells["A1"].Style.Font.Size = 14;
            ws.Cells["A1"].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

            ws.Cells["A3"].Value = "Đợt đánh giá:";
            ws.Cells["B3"].Value = thongKe.Dot;

            ws.Cells["A4"].Value = "Tổng số sinh viên:";
            ws.Cells["B4"].Value = thongKe.TongSV;

            ws.Cells["A5"].Value = "Điểm trung bình:";
            ws.Cells["B5"].Value = thongKe.DiemTB;

            ws.Cells["A7"].Value = "Xếp loại";
            ws.Cells["B7"].Value = "Số lượng";
            ws.Cells["A7:B7"].Style.Font.Bold = true;

            ws.Cells["A8"].Value = "Xuất sắc";
            ws.Cells["B8"].Value = thongKe.XuatSac;

            ws.Cells["A9"].Value = "Tốt";
            ws.Cells["B9"].Value = thongKe.Tot;

            ws.Cells["A10"].Value = "Khá";
            ws.Cells["B10"].Value = thongKe.Kha;

            ws.Cells["A11"].Value = "Trung bình";
            ws.Cells["B11"].Value = thongKe.TrungBinh;

            ws.Cells["A12"].Value = "Yếu";
            ws.Cells["B12"].Value = thongKe.Yeu;

            ws.Cells[ws.Dimension.Address].AutoFitColumns();

            var stream = new MemoryStream(package.GetAsByteArray());
            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "ThongKeToanTruong.xlsx");
        }
        // GET: ThongKe/ExportPDFToanTruong
        [HttpGet]
        public async Task<IActionResult> XuatPDFTongHopToanTruong(string? maDot)
        {
            var dot = await _context.DotDanhGias.FirstOrDefaultAsync(d => d.MaDot == maDot);
            if (dot == null)
                return NotFound();

            var danhSach = await _context.PhieuDanhGia
                .Where(p => p.MaDot == maDot && p.TrangThai == true)
                .ToListAsync();

            var thongKe = new DiemRenLuyen.Models.ViewModel.ThongKeToanTruongViewModel
            {
                DotDanhGia = $"HK{dot.HocKy} - NH{dot.NamHoc}",
                TongSoSinhVien = danhSach.Count,
                DiemTrungBinh = danhSach.Any() ? Math.Round(danhSach.Average(p => p.TongDiem), 2) : 0,
                XuatSac = danhSach.Count(p => p.TongDiem >= 90),
                Tot = danhSach.Count(p => p.TongDiem >= 80 && p.TongDiem < 90),
                Kha = danhSach.Count(p => p.TongDiem >= 65 && p.TongDiem < 80),
                TrungBinh = danhSach.Count(p => p.TongDiem >= 50 && p.TongDiem < 65),
                Yeu = danhSach.Count(p => p.TongDiem < 50)
            };

            // 🧩 Gọi service tạo PDF
            var pdfBytes = PdfExportService.ExportThongKeToanTruongToPdf(thongKe);

            return File(pdfBytes, "application/pdf", "ThongKeToanTruong.pdf");
        }


        // GET: ThongKe/Tìm kiếm sinh viên
        public async Task<IActionResult> TimKiemSinhVien(string? keyword, string? maKhoa, string? maLop, string? maDot, string? xepLoai)
        {
            ViewBag.DanhSachDot = await _context.DotDanhGias.ToListAsync();
            ViewBag.DanhSachKhoa = await _context.Khoa.ToListAsync();
            ViewBag.DanhSachLop = await _context.Lop.ToListAsync();

            var query = from pdg in _context.PhieuDanhGia
                        join sv in _context.SinhVien on pdg.MaSV equals sv.MaSV
                        join lop in _context.Lop on sv.MaLop equals lop.MaLop
                        join khoa in _context.Khoa on lop.MaKhoa equals khoa.MaKhoa
                        join dot in _context.DotDanhGias on pdg.MaDot equals dot.MaDot
                        select new ThongKeSinhVienViewModel
                        {
                            MaSV = sv.MaSV,
                            HoTen = sv.HoTen,
                            TenLop = lop.TenLop,
                            TenKhoa = khoa.TenKhoa,
                            Diem = pdg.TongDiem,
                            TrangThai = pdg.TrangThai ? "Đã duyệt" : "Chưa duyệt",
                            DotDanhGia = $"HK{dot.HocKy} - NH{dot.NamHoc}",
                            MaDot = pdg.MaDot
                        };

            if (!string.IsNullOrEmpty(keyword))
                query = query.Where(x => x.MaSV.Contains(keyword) || x.HoTen.Contains(keyword));
            if (!string.IsNullOrEmpty(maKhoa))
                query = query.Where(x => x.TenKhoa == maKhoa);
            if (!string.IsNullOrEmpty(maLop))
                query = query.Where(x => x.TenLop == maLop);
            if (!string.IsNullOrEmpty(maDot))
                query = query.Where(x => x.MaDot == maDot);
            if (!string.IsNullOrEmpty(xepLoai))
            {
                query = query.Where(x =>
                    (xepLoai == "XuatSac" && x.Diem >= 90) ||
                    (xepLoai == "Tot" && x.Diem >= 80 && x.Diem < 90) ||
                    (xepLoai == "Kha" && x.Diem >= 65 && x.Diem < 80) ||
                    (xepLoai == "TrungBinh" && x.Diem >= 50 && x.Diem < 65) ||
                    (xepLoai == "Yeu" && x.Diem < 50)
                );
            }

            var result = new ThongKeSinhVienFilterViewModel
            {
                Keyword = keyword,
                MaKhoa = maKhoa,
                MaLop = maLop,
                MaDot = maDot,
                XepLoai = xepLoai,
                KetQua = await query.ToListAsync()
            };

            return View(result);
        }

        // GET: ThongKe/BaoCao
        public async Task<IActionResult> BaoCaoTongHop(string maDot)
        {
            // Gửi danh sách các đợt đánh giá xuống View để chọn
            ViewBag.DanhSachDot = await _context.DotDanhGias
                .OrderByDescending(d => d.NamHoc)
                .ThenByDescending(d => d.HocKy)
                .ToListAsync();

            if (string.IsNullOrEmpty(maDot))
                return View(null);

            var dot = await _context.DotDanhGias.FirstOrDefaultAsync(d => d.MaDot == maDot);
            if (dot == null)
                return NotFound();

            var sinhVienTheoKhoa = await _context.SinhVien
                .Include(s => s.Lop).ThenInclude(l => l.Khoa)
                .GroupBy(s => s.Lop.Khoa.TenKhoa)
                .Select(g => new
                {
                    TenKhoa = g.Key,
                    TongSV = g.Count()
                }).ToListAsync();

            var sinhVienDaNopTheoKhoa = await _context.PhieuDanhGia
                .Where(p => p.MaDot == maDot)
                .Include(p => p.SinhVien).ThenInclude(sv => sv.Lop).ThenInclude(l => l.Khoa)
                .GroupBy(p => p.SinhVien.Lop.Khoa.TenKhoa)
                .Select(g => new
                {
                    TenKhoa = g.Key,
                    SoSVDaNop = g.Count()
                }).ToListAsync();

            var tyLeHoanThanh = sinhVienTheoKhoa
                .Select(k => new TyLeHoanThanhTheoKhoaVM
                {
                    TenKhoa = k.TenKhoa,
                    TongSV = k.TongSV,
                    SoSVDaNop = sinhVienDaNopTheoKhoa.FirstOrDefault(d => d.TenKhoa == k.TenKhoa)?.SoSVDaNop ?? 0,
                    TyLeHoanThanh = Math.Round(100.0 * (sinhVienDaNopTheoKhoa.FirstOrDefault(d => d.TenKhoa == k.TenKhoa)?.SoSVDaNop ?? 0) / k.TongSV, 2)
                }).ToList();

            var tongSoSV = sinhVienTheoKhoa.Sum(k => k.TongSV);
            var tongDaNop = sinhVienDaNopTheoKhoa.Sum(d => d.SoSVDaNop);

            var diemTB = await _context.PhieuDanhGia
                .Where(p => p.MaDot == maDot && p.TrangThai == true)
                .AverageAsync(p => (double?)p.TongDiem) ?? 0;

            var viewModel = new BaoCaoTongHopViewModel
            {
                DotDanhGia = $"HK{dot.HocKy} - NH{dot.NamHoc}",
                TyLeHoanThanhTheoKhoa = tyLeHoanThanh,
                SoLuongChuaNop = tongSoSV - tongDaNop,
                DiemTrungBinhToanTruong = Math.Round(diemTB, 2)
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> XuatExcelBaoCaoTongHop(string maDot)
        {
            if (string.IsNullOrEmpty(maDot))
                return BadRequest("Thiếu mã đợt");

            var dot = await _context.DotDanhGias.FindAsync(maDot);
            if (dot == null)
                return NotFound("Không tìm thấy đợt đánh giá");

            // 🟢 Lấy danh sách phiếu đã nộp cho đợt
            var danhSachPhieu = await _context.PhieuDanhGia
                .Where(p => p.MaDot == maDot)
                .Include(p => p.SinhVien)
                    .ThenInclude(sv => sv.Lop)
                        .ThenInclude(l => l.Khoa)
                .Select(p => new PhieuDanhGiaVM
                {
                    MaSV = p.MaSV,
                    TongDiem = p.TongDiem,
                    TrangThai = p.TrangThai,
                    MaDot = p.MaDot,
                    TenKhoa = p.SinhVien.Lop.Khoa.TenKhoa
                })
                .ToListAsync();

            var tongSinhVien = await _context.SinhVien.CountAsync();
            var diemTB = danhSachPhieu.Count > 0 ? Math.Round(danhSachPhieu.Average(p => p.TongDiem), 2) : 0;

            // 🟢 Lấy danh sách khoa duy nhất từ phiếu đã nộp
            var dsKhoa = danhSachPhieu.Select(p => p.TenKhoa).Distinct().ToList();
            var danhSachTyLe = new List<TyLeHoanThanhTheoKhoaVM>();

            foreach (var tenKhoa in dsKhoa)
            {
                int tong = await _context.SinhVien
                    .Include(sv => sv.Lop)
                        .ThenInclude(l => l.Khoa)
                    .Where(sv => sv.Lop.Khoa.TenKhoa == tenKhoa)
                    .CountAsync();

                int daNop = danhSachPhieu.Count(p => p.TenKhoa == tenKhoa);

                danhSachTyLe.Add(new TyLeHoanThanhTheoKhoaVM
                {
                    TenKhoa = tenKhoa,
                    TongSV = tong,
                    SoSVDaNop = daNop,
                    TyLeHoanThanh = tong == 0 ? 0 : Math.Round((double)daNop / tong * 100, 2)
                });
            }

            // 🟢 ViewModel tổng hợp
            var vm = new BaoCaoTongHopViewModel
            {
                DotDanhGia = $"HK{dot.HocKy} - NH{dot.NamHoc}",
                DiemTrungBinhToanTruong = diemTB,
                SoLuongChuaNop = tongSinhVien - danhSachPhieu.Count,
                TyLeHoanThanhTheoKhoa = danhSachTyLe
            };

            // ✅ Xuất Excel bằng EPPlus
            ExcelPackage.License.SetNonCommercialPersonal("Your Full Name or Team Name");
            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("BaoCaoTongHop");

            ws.Cells["A1"].Value = "BÁO CÁO TỔNG HỢP";
            ws.Cells["A2"].Value = $"Đợt đánh giá: {vm.DotDanhGia}";
            ws.Cells["A3"].Value = $"Điểm trung bình toàn trường: {vm.DiemTrungBinhToanTruong}";
            ws.Cells["A4"].Value = $"Số lượng sinh viên chưa nộp: {vm.SoLuongChuaNop}";

            ws.Cells["A6"].Value = "Tên khoa";
            ws.Cells["B6"].Value = "Tổng SV";
            ws.Cells["C6"].Value = "Số SV đã nộp";
            ws.Cells["D6"].Value = "Tỷ lệ hoàn thành (%)";

            int row = 7;
            foreach (var item in vm.TyLeHoanThanhTheoKhoa)
            {
                ws.Cells[row, 1].Value = item.TenKhoa;
                ws.Cells[row, 2].Value = item.TongSV;
                ws.Cells[row, 3].Value = item.SoSVDaNop;
                ws.Cells[row, 4].Value = item.TyLeHoanThanh;
                row++;
            }

            ws.Cells[ws.Dimension.Address].AutoFitColumns();

            var stream = new MemoryStream();
            package.SaveAs(stream);
            stream.Position = 0;

            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BaoCaoTongHop_{vm.DotDanhGia}.xlsx");
        }

        [HttpGet]
        public async Task<IActionResult> XuatPdfBaoCaoTongHop(string maDot)
        {
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
            if (string.IsNullOrEmpty(maDot))
                return BadRequest("Thiếu mã đợt");

            var dot = await _context.DotDanhGias.FindAsync(maDot);
            if (dot == null)
                return NotFound("Không tìm thấy đợt đánh giá");

            // 🟢 Lấy danh sách phiếu đã nộp cho đợt
            var danhSachPhieu = await _context.PhieuDanhGia
                .Where(p => p.MaDot == maDot)
                .Include(p => p.SinhVien)
                    .ThenInclude(sv => sv.Lop)
                        .ThenInclude(l => l.Khoa)
                .Select(p => new PhieuDanhGiaVM
                {
                    MaSV = p.MaSV,
                    TongDiem = p.TongDiem,
                    TrangThai = p.TrangThai,
                    MaDot = p.MaDot,
                    TenKhoa = p.SinhVien.Lop.Khoa.TenKhoa
                })
                .ToListAsync();

            var tongSinhVien = await _context.SinhVien.CountAsync();
            var diemTB = danhSachPhieu.Count > 0 ? Math.Round(danhSachPhieu.Average(p => p.TongDiem), 2) : 0;

            // 🟢 Lấy danh sách khoa duy nhất từ phiếu đã nộp
            var dsKhoa = danhSachPhieu.Select(p => p.TenKhoa).Distinct().ToList();
            var danhSachTyLe = new List<TyLeHoanThanhTheoKhoaVM>();

            foreach (var tenKhoa in dsKhoa)
            {
                int tong = await _context.SinhVien
                    .Include(sv => sv.Lop)
                        .ThenInclude(l => l.Khoa)
                    .Where(sv => sv.Lop.Khoa.TenKhoa == tenKhoa)
                    .CountAsync();

                int daNop = danhSachPhieu.Count(p => p.TenKhoa == tenKhoa);

                danhSachTyLe.Add(new TyLeHoanThanhTheoKhoaVM
                {
                    TenKhoa = tenKhoa,
                    TongSV = tong,
                    SoSVDaNop = daNop,
                    TyLeHoanThanh = tong == 0 ? 0 : Math.Round((double)daNop / tong * 100, 2)
                });
            }

            var vm = new BaoCaoTongHopViewModel
            {
                DotDanhGia = $"HK{dot.HocKy} - NH{dot.NamHoc}",
                DiemTrungBinhToanTruong = diemTB,
                SoLuongChuaNop = tongSinhVien - danhSachPhieu.Count,
                TyLeHoanThanhTheoKhoa = danhSachTyLe
            };

            // 🟢 Tạo PDF bằng QuestPDF
            var stream = new MemoryStream();

            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(12));

                    page.Header().Text("BÁO CÁO TỔNG HỢP ĐIỂM RÈN LUYỆN").SemiBold().FontSize(16).AlignCenter();

                    page.Content().PaddingVertical(10).Column(col =>
                    {
                        col.Item().Text($"📘 Đợt đánh giá: {vm.DotDanhGia}");
                        col.Item().Text($"📊 Điểm trung bình toàn trường: {vm.DiemTrungBinhToanTruong}");
                        col.Item().Text($"📋 Số lượng sinh viên chưa nộp: {vm.SoLuongChuaNop}");
                        col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);

                        col.Item().PaddingTop(10).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(4);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(CellStyle).Text("Khoa");
                                header.Cell().Element(CellStyle).Text("Tổng SV");
                                header.Cell().Element(CellStyle).Text("Đã nộp");
                                header.Cell().Element(CellStyle).Text("Tỷ lệ hoàn thành (%)");

                                static IContainer CellStyle(IContainer container)
                                {
                                    return container.DefaultTextStyle(x => x.SemiBold()).Padding(5).Background(Colors.Grey.Lighten3).Border(1).BorderColor(Colors.Grey.Lighten1);
                                }
                            });

                            foreach (var item in vm.TyLeHoanThanhTheoKhoa)
                            {
                                table.Cell().Element(CellData).Text(item.TenKhoa);
                                table.Cell().Element(CellData).Text(item.TongSV.ToString());
                                table.Cell().Element(CellData).Text(item.SoSVDaNop.ToString());
                                table.Cell().Element(CellData).Text($"{item.TyLeHoanThanh} %");

                                static IContainer CellData(IContainer container)
                                {
                                    return container.Padding(5).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
                                }
                            }
                        });
                    });

                    page.Footer().AlignCenter().Text(txt =>
                    {
                        txt.Span("Trang ");
                        txt.CurrentPageNumber();
                        txt.Span(" / ");
                        txt.TotalPages();
                    });
                });
            });

            doc.GeneratePdf(stream);
            stream.Position = 0;

            return File(stream, "application/pdf", $"BaoCaoTongHop_{vm.DotDanhGia}.pdf");
        }
        // GET: ThongKe/ChiTietTheoLop
        public async Task<IActionResult> ChiTietTheoLop(string? maLop, string? maDot, string? trangThai, string? xepLoai)
        {
            ViewBag.DanhSachLop = await _context.Lop.ToListAsync();
            ViewBag.DanhSachDot = await _context.DotDanhGias.ToListAsync();

            var query = from pdg in _context.PhieuDanhGia
                        join sv in _context.SinhVien on pdg.MaSV equals sv.MaSV
                        join lop in _context.Lop on sv.MaLop equals lop.MaLop
                        join khoa in _context.Khoa on lop.MaKhoa equals khoa.MaKhoa
                        join dot in _context.DotDanhGias on pdg.MaDot equals dot.MaDot
                        select new ThongKeChiTietLopViewModel
                        {
                            MaSV = sv.MaSV,
                            HoTen = sv.HoTen,
                            TenLop = lop.TenLop,
                            TenKhoa = khoa.TenKhoa,
                            Diem = pdg.TongDiem,
                            TrangThai = pdg.TrangThai ? "Đã duyệt" : "Chưa duyệt",
                            DotDanhGia = $"HK{dot.HocKy} - NH{dot.NamHoc}"
                        };

            if (!string.IsNullOrEmpty(maLop))
                query = query.Where(x => x.TenLop == maLop);
            if (!string.IsNullOrEmpty(maDot))
                query = query.Where(x => x.DotDanhGia.Contains(maDot));
            if (!string.IsNullOrEmpty(trangThai))
                query = query.Where(x => x.TrangThai == trangThai);
            if (!string.IsNullOrEmpty(xepLoai))
            {
                query = query.Where(x =>
                    (xepLoai == "XuatSac" && x.Diem >= 90) ||
                    (xepLoai == "Tot" && x.Diem >= 80 && x.Diem < 90) ||
                    (xepLoai == "Kha" && x.Diem >= 65 && x.Diem < 80) ||
                    (xepLoai == "TrungBinh" && x.Diem >= 50 && x.Diem < 65) ||
                    (xepLoai == "Yeu" && x.Diem < 50)
                );
            }

            return View(await query.ToListAsync());
        }

        public async Task<IActionResult> XuatExcelChiTietTheoLop(string? maLop)
        {
            ExcelPackage.License.SetNonCommercialPersonal("Your Full Name or Team Name");

            var query = from pdg in _context.PhieuDanhGia
                        join sv in _context.SinhVien on pdg.MaSV equals sv.MaSV
                        join lop in _context.Lop on sv.MaLop equals lop.MaLop
                        join khoa in _context.Khoa on lop.MaKhoa equals khoa.MaKhoa
                        join dot in _context.DotDanhGias on pdg.MaDot equals dot.MaDot
                        select new ThongKeChiTietLopViewModel
                        {
                            MaSV = sv.MaSV,
                            HoTen = sv.HoTen,
                            TenLop = lop.TenLop,
                            TenKhoa = khoa.TenKhoa,
                            Diem = pdg.TongDiem,
                            TrangThai = pdg.TrangThai ? "Đã duyệt" : "Chưa duyệt",
                            DotDanhGia = $"HK{dot.HocKy} - NH{dot.NamHoc}"
                        };

            // Nếu chọn lớp, lọc theo lớp
            if (!string.IsNullOrEmpty(maLop))
            {
                query = query.Where(x => x.TenLop == maLop);
            }

            var data = await query.ToListAsync();

            using var package = new ExcelPackage();
            var ws = package.Workbook.Worksheets.Add("ChiTietLop");

            // Header
            ws.Cells["A1"].Value = "Mã SV";
            ws.Cells["B1"].Value = "Họ tên";
            ws.Cells["C1"].Value = "Lớp";
            ws.Cells["D1"].Value = "Khoa";
            ws.Cells["E1"].Value = "Điểm";
            ws.Cells["F1"].Value = "Xếp loại";
            ws.Cells["G1"].Value = "Trạng thái";

            int row = 2;
            foreach (var sv in data)
            {
                ws.Cells[row, 1].Value = sv.MaSV;
                ws.Cells[row, 2].Value = sv.HoTen;
                ws.Cells[row, 3].Value = sv.TenLop;
                ws.Cells[row, 4].Value = sv.TenKhoa;
                ws.Cells[row, 5].Value = sv.Diem;
                ws.Cells[row, 6].Value = sv.XepLoai;
                ws.Cells[row, 7].Value = sv.TrangThai;
                row++;
            }

            string fileName = string.IsNullOrEmpty(maLop) ? "ChiTietTatCaLop.xlsx" : $"ChiTiet_{maLop}.xlsx";

            var stream = new MemoryStream(package.GetAsByteArray());
            stream.Position = 0;
            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        public async Task<IActionResult> XuatPdfChiTietTheoLop(string? maLop)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var query = from pdg in _context.PhieuDanhGia
                        join sv in _context.SinhVien on pdg.MaSV equals sv.MaSV
                        join lop in _context.Lop on sv.MaLop equals lop.MaLop
                        join khoa in _context.Khoa on lop.MaKhoa equals khoa.MaKhoa
                        join dot in _context.DotDanhGias on pdg.MaDot equals dot.MaDot
                        select new ThongKeChiTietLopViewModel
                        {
                            MaSV = sv.MaSV,
                            HoTen = sv.HoTen,
                            TenLop = lop.TenLop,
                            TenKhoa = khoa.TenKhoa,
                            Diem = pdg.TongDiem,
                            TrangThai = pdg.TrangThai ? "Đã duyệt" : "Chưa duyệt",
                            DotDanhGia = $"HK{dot.HocKy} - NH{dot.NamHoc}"
                        };

            if (!string.IsNullOrEmpty(maLop))
            {
                query = query.Where(x => x.TenLop == maLop);
            }

            var data = await query.ToListAsync();

            var stream = new MemoryStream();
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(30);
                    page.Header().Element(container =>
                    {
                        container
                            .PaddingBottom(10)
                            .AlignCenter()
                            .Text($"📄 Báo cáo chi tiết {(string.IsNullOrEmpty(maLop) ? "tất cả lớp" : $"lớp {maLop}")}")
                            .FontSize(18).Bold();
                    });


                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(1); // Mã SV
                            columns.RelativeColumn(2); // Họ tên
                            columns.RelativeColumn(2); // Lớp
                            columns.RelativeColumn(2); // Khoa
                            columns.RelativeColumn(1); // Điểm
                            columns.RelativeColumn(2); // Xếp loại
                            columns.RelativeColumn(2); // Trạng thái
                        });

                        // Header
                        table.Header(header =>
                        {
                            header.Cell().Element(CellStyle).Text("Mã SV").Bold();
                            header.Cell().Element(CellStyle).Text("Họ tên").Bold();
                            header.Cell().Element(CellStyle).Text("Lớp").Bold();
                            header.Cell().Element(CellStyle).Text("Khoa").Bold();
                            header.Cell().Element(CellStyle).Text("Điểm").Bold();
                            header.Cell().Element(CellStyle).Text("Xếp loại").Bold();
                            header.Cell().Element(CellStyle).Text("Trạng thái").Bold();
                        });

                        // Body
                        foreach (var sv in data)
                        {
                            var xepLoai = sv.XepLoai;

                            table.Cell().Element(CellStyle).Text(sv.MaSV);
                            table.Cell().Element(CellStyle).Text(sv.HoTen);
                            table.Cell().Element(CellStyle).Text(sv.TenLop);
                            table.Cell().Element(CellStyle).Text(sv.TenKhoa);
                            table.Cell().Element(CellStyle).Text(sv.Diem.ToString("0.##"));
                            table.Cell().Element(CellStyle).Text(xepLoai);
                            table.Cell().Element(CellStyle).Text(sv.TrangThai);
                        }

                        static IContainer CellStyle(IContainer container)
                        {
                            return container.PaddingVertical(2).PaddingHorizontal(4);
                        }
                    });

                    page.Footer()
                        .AlignCenter()
                        .Text(txt =>
                        {
                            txt.Span("Trang ").FontSize(10);
                            txt.CurrentPageNumber().FontSize(10);
                            txt.Span(" / ").FontSize(10);
                            txt.TotalPages().FontSize(10);
                        });
                });
            })
            .GeneratePdf(stream);

            stream.Position = 0;
            var fileName = string.IsNullOrEmpty(maLop) ? "ChiTietTatCaLop.pdf" : $"ChiTiet_{maLop}.pdf";
            return File(stream, "application/pdf", fileName);
        }

        [HttpGet]
        public async Task<IActionResult> BieuDoChiTietLop(string maLop)
        {
            if (string.IsNullOrEmpty(maLop))
                return BadRequest("Vui lòng chọn lớp.");

            // Truy vấn dữ liệu và ánh xạ sang ViewModel
            var danhSachVM = await _context.PhieuDanhGia
                .Where(p => p.SinhVien.Lop.MaLop == maLop)
                .Include(p => p.SinhVien)
                    .ThenInclude(sv => sv.Lop)
                        .ThenInclude(l => l.Khoa)
                .Select(p => new PhieuDanhGiaVM
                {
                    MaSV = p.MaSV,
                    TongDiem = p.TongDiem,
                    TrangThai = p.TrangThai,
                    MaDot = p.MaDot,
                    TenKhoa = p.SinhVien.Lop.Khoa.TenKhoa
                })
                .ToListAsync();

            // Thống kê theo xếp loại
            var thongKe = danhSachVM
                .GroupBy(p =>
                    p.TongDiem >= 90 ? "Xuất sắc" :
                    p.TongDiem >= 80 ? "Tốt" :
                    p.TongDiem >= 65 ? "Khá" :
                    p.TongDiem >= 50 ? "Trung bình" : "Yếu")
                .Select(g => new
                {
                    XepLoai = g.Key,
                    SoLuong = g.Count()
                })
                .ToList();

            return Json(thongKe);
        }







    }
}
