using DiemRenLuyen.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using DiemRenLuyen.Models.GiangVienViewModels;
using DiemRenLuyen.Models.GiangVienModels;
using DiemRenLuyen.Models.SinhVienModels;
using DiemRenLuyen.Models.SinhVienViewModels;
using System.Text.RegularExpressions;
namespace DiemRenLuyen.Controllers
{
    public class GiangViensController : Controller
    {
        private readonly DiemRenLuyenContext _context;

        public GiangViensController(DiemRenLuyenContext context)
        {
            _context = context;
        }

        // Trang chính
        public IActionResult Index()
        {
            var maGV = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maGV))
                return RedirectToAction("Index", "TaiKhoans"); // Chưa đăng nhập

            var gv = _context.GiangVien.FirstOrDefault(s => s.MaGV == maGV);
            return View(gv);
        }

        public IActionResult DanhSachPhieu(string? maLop, string? maKhoa, string? maDot)
        {
            var maGV = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maGV)) return RedirectToAction("Index", "TaiKhoans");

            var dsLop = _context.Lop.Where(l => l.MaGV == maGV).ToList();
            ViewBag.DanhSachLop = dsLop;
            ViewBag.LopDangChon = maLop;

            var dsKhoa = _context.Khoa.ToList();
            ViewBag.DanhSachKhoa = dsKhoa;
            ViewBag.KhoaDangChon = maKhoa;

            var dsDot = _context.DotDanhGias.ToList();
            ViewBag.DanhSachDot = dsDot;
            ViewBag.DotDangChon = maDot;

            var query = _context.PhieuDanhGia
                .Include(p => p.SinhVien)
                .ThenInclude(sv => sv.Lop)
                .AsQueryable();
            var gv = _context.GiangVien.FirstOrDefault(g => g.MaGV == maGV);
            if (gv == null) return NotFound();

            ViewBag.TenGV = gv.TenGV;
            if (!string.IsNullOrEmpty(maLop))
                query = query.Where(p => p.SinhVien.MaLop == maLop);

            if (!string.IsNullOrEmpty(maKhoa))
                query = query.Where(p => p.SinhVien.Lop.MaKhoa == maKhoa);

            if (!string.IsNullOrEmpty(maDot))
                query = query.Where(p => p.MaDot == maDot);

            query = query.Where(p => p.SinhVien.Lop.MaGV == maGV && !p.TrangThai)
                         .OrderBy(p => p.NgayNop);

            return View(query.ToList());
        }


        public IActionResult DuyetPhieu(string maPhieu)
        {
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
                DanhSachChiTiet = chiTiet.Select(ct => new DiemRenLuyen.Models.GiangVienViewModels.ChiTietPhieuViewModel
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
        [HttpPost]
        public async Task<IActionResult> DuyetPhieu(DuyetPhieuPostModel model)
        {
            if (!ModelState.IsValid)
                return BadRequest("Dữ liệu không hợp lệ.");

            var phieu = await _context.PhieuDanhGia.FindAsync(model.MaPhieu);
            if (phieu == null) return NotFound();

            for (int i = 0; i < model.MaTCs.Count; i++)
            {
                var chiTiet = await _context.ChiTietPhieu
                    .FirstOrDefaultAsync(c => c.MaPhieu == model.MaPhieu && c.MaTC == model.MaTCs[i]);

                if (chiTiet != null)
                    chiTiet.DiemSV = model.Diems[i];
            }

            var nhomB_Grouped = model.MaTCs
                .Select((maTC, i) => new { MaTC = maTC, Diem = model.Diems[i] })
                .Where(x => x.MaTC.StartsWith("B"))
                .GroupBy(x => x.MaTC.Length >= 3 ? x.MaTC.Substring(0, 3) : x.MaTC)
                .Select(g => g.Max(x => x.Diem))
                .Sum();

            var nhomC_Tong = model.MaTCs
                .Select((maTC, i) => new { MaTC = maTC, Diem = model.Diems[i] })
                .Where(x => x.MaTC.StartsWith("C"))
                .Sum(x => x.Diem);

            float tong = 65 + nhomB_Grouped - nhomC_Tong;

            phieu.TrangThai = true;

            var maGV = HttpContext.Session.GetString("Ma");

            _context.DuyetPhieu.Add(new DuyetPhieu
            {
                MaPhieu = model.MaPhieu,
                MaGV = maGV!,
                NgayDuyet = DateTime.Now,
                DiemDeXuat = tong,
                GhiChu = model.GhiChu,
                TrangThai = false 
            });

            await _context.SaveChangesAsync();
            return RedirectToAction("DanhSachPhieu");
        }


        public IActionResult DaDuyet(string? maLop)
        {
            var maGV = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maGV))
                return RedirectToAction("Index", "TaiKhoans");

            var dsLop = _context.Lop.Where(l => l.MaGV == maGV).ToList();
            ViewBag.DanhSachLop = dsLop;
            ViewBag.LopDangChon = maLop;

            var query = _context.DuyetPhieu
                .Include(d => d.PhieuDanhGia)
                .ThenInclude(p => p.SinhVien)
                .ThenInclude(sv => sv.Lop)
                .Where(d => d.MaGV == maGV);

            if (!string.IsNullOrEmpty(maLop))
                query = query.Where(d => d.PhieuDanhGia.SinhVien.MaLop == maLop);

            var list = query.OrderByDescending(d => d.NgayDuyet).ToList();
            return View(list);
        }
        public async Task<IActionResult> GuiLenKhoa(string maLop)
        {
            var maGV = HttpContext.Session.GetString("Ma");
            if (string.IsNullOrEmpty(maGV)) return RedirectToAction("Index", "TaiKhoans");

            var danhSach = _context.DuyetPhieu
                .Include(dp => dp.PhieuDanhGia)
                .ThenInclude(pd => pd.SinhVien)
                .Where(dp => dp.PhieuDanhGia.SinhVien.MaLop == maLop
                    && dp.MaGV == maGV
                    && dp.TrangThai == false)
                    .ToList();

            Console.WriteLine($"maGV session: {maGV}");
            Console.WriteLine($"maLop: {maLop}");
            Console.WriteLine($"Số lượng danh sách: {danhSach.Count}");

            foreach (var item in danhSach)
            {
                Console.WriteLine($"→ MaPhieu: {item.MaPhieu}, TrangThai hiện tại: {item.TrangThai}");
                item.TrangThai = true;
            }
            await _context.SaveChangesAsync();
            TempData["Message"] = "Đã gửi toàn bộ phiếu đã duyệt lên khoa.";
            return RedirectToAction("DaDuyet", new { maLop });
        }



        public async Task<IActionResult> XemLai_Update(string maPhieu)
        {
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
                DanhSachChiTiet = chiTiet.Select(ct => new DiemRenLuyen.Models.GiangVienViewModels.ChiTietPhieuViewModel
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
        public async Task<IActionResult> XemLai_Update(DuyetPhieuPostModel model)
        {
            if (!ModelState.IsValid)
                return BadRequest("Dữ liệu không hợp lệ.");

            var phieu = await _context.PhieuDanhGia.FindAsync(model.MaPhieu);
            if (phieu == null) return NotFound();

            for (int i = 0; i < model.MaTCs.Count; i++)
            {
                var chiTiet = await _context.ChiTietPhieu
                    .FirstOrDefaultAsync(c => c.MaPhieu == model.MaPhieu && c.MaTC == model.MaTCs[i]);

                if (chiTiet != null)
                    chiTiet.DiemSV = model.Diems[i];
            }

            var nhomB_Grouped = model.MaTCs
                .Select((maTC, i) => new { MaTC = maTC, Diem = model.Diems[i] })
                .Where(x => x.MaTC.StartsWith("B"))
                .GroupBy(x => x.MaTC.Length >= 3 ? x.MaTC.Substring(0, 3) : x.MaTC)
                .Select(g => g.Max(x => x.Diem))
                .Sum();

            var nhomC_Tong = model.MaTCs
                .Select((maTC, i) => new { MaTC = maTC, Diem = model.Diems[i] })
                .Where(x => x.MaTC.StartsWith("C"))
                .Sum(x => x.Diem);

            float tong = 65 + nhomB_Grouped - nhomC_Tong;

            phieu.TrangThai = true; 

            var maGV = HttpContext.Session.GetString("Ma");



            var duyetPhieu = await _context.DuyetPhieu
        .FirstOrDefaultAsync(dp => dp.MaPhieu == model.MaPhieu && dp.MaGV == maGV);

            if (duyetPhieu != null)
            {
                duyetPhieu.NgayDuyet = DateTime.Now;
                duyetPhieu.DiemDeXuat = tong;
                duyetPhieu.GhiChu = model.GhiChu;
                duyetPhieu.TrangThai = false;
                phieu.GiangVien_DaXetPhanHoi = true;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction("PhanHoiCuaSinhVien");
        }

        public IActionResult PhanHoiCuaSinhVien()
        {
            var danhSachPhanHoi = (from pdg in _context.PhieuDanhGia
                                   join sv in _context.SinhVien on pdg.MaSV equals sv.MaSV
                                   where pdg.PhanHoiTuSinhVien == true && pdg.GiangVien_DaXetPhanHoi == false
                                   select new
                                   {
                                       pdg.MaPhieu,
                                       sv.MaSV,
                                       sv.HoTen,
                                       pdg.NoiDungPhanHoi
                                   }).AsEnumerable() 
                          .Select(x => {
                              string noiDung = x.NoiDungPhanHoi ?? "";
                              string? tepMinhChung = null;

                              
                              var match = Regex.Match(noiDung, @"\[Đính kèm:\s*(.*?)\]");
                              if (match.Success)
                              {
                                  tepMinhChung = match.Groups[1].Value.Trim();
                                 
                                  noiDung = Regex.Replace(noiDung, @"\[Đính kèm:\s*.*?\]", "").Trim();
                              }

                              return new PhanHoiViewModelGV
                              {
                                  MaPhieu = x.MaPhieu,
                                  MaSV = x.MaSV,
                                  HoTen = x.HoTen,
                                  NoiDungPhanHoi = noiDung,
                                  TepMinhChung = tepMinhChung
                              };
                          }).ToList();

            return View(danhSachPhanHoi);
        }

    }
}

