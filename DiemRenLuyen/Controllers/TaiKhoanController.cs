using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using DiemRenLuyen.Data;
using DiemRenLuyen.Models;
using DiemRenLuyen.Models.SinhVienModels;

public class TaiKhoanController : Controller
{
    private readonly DiemRenLuyenContext _context;

    public TaiKhoanController(DiemRenLuyenContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.LopList = new SelectList(await _context.Lop.ToListAsync(), "MaLop", "TenLop");
        ViewBag.KhoaList = new SelectList(await _context.Khoa.ToListAsync(), "MaKhoa", "TenKhoa");
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Create(TaiKhoan tk, IFormCollection form)
    {
        ViewBag.LopList = new SelectList(await _context.Lop.ToListAsync(), "MaLop", "TenLop");
        ViewBag.KhoaList = new SelectList(await _context.Khoa.ToListAsync(), "MaKhoa", "TenKhoa");

        if (ModelState.IsValid)
        {
            _context.TaiKhoan.Add(tk);

            try
            {
                if (tk.VaiTro == "SV")
                {
                    string maLop = form["MaLop"];
                    if (!await _context.Lop.AnyAsync(l => l.MaLop == maLop))
                    {
                        ModelState.AddModelError("", "❌ Mã lớp không tồn tại.");
                        return View(tk);
                    }

                    var sv = new SinhVien
                    {
                        MaSV = tk.TenDangNhap,
                        HoTen = form["HoTen"],
                        NgaySinh = DateTime.Parse(form["NgaySinh"]),
                        GioiTinh = bool.Parse(form["GioiTinh"]),
                        QueQuan = form["QueQuan"],
                        MaLop = maLop,
                        Email = form["Email"]
                    };
                    _context.SinhVien.Add(sv);
                }
                else if (tk.VaiTro == "GV")
                {
                    string maKhoa = form["MaKhoa"];
                    if (!await _context.Khoa.AnyAsync(k => k.MaKhoa == maKhoa))
                    {
                        ModelState.AddModelError("", "❌ Mã khoa không tồn tại.");
                        return View(tk);
                    }

                    var gv = new GiangVien
                    {
                        MaGV = tk.TenDangNhap,
                        TenGV = form["TenGV"],
                        Email = form["Email"],
                        DienThoai = form["DienThoai"],
                        MaKhoa = maKhoa
                    };
                    _context.GiangVien.Add(gv);
                }
                else if (tk.VaiTro == "KH")
                {
                    string maKhoa = form["MaKhoa"];
                    if (await _context.Khoa.AnyAsync(k => k.MaKhoa == maKhoa))
                    {
                        ModelState.AddModelError("", "❌ Mã khoa đã tồn tại.");
                        return View(tk);
                    }

                    var khoa = new Khoa
                    {
                        MaKhoa = maKhoa,
                        TenKhoa = form["TenKhoa"],
                        MaGVTruongKhoa = string.IsNullOrWhiteSpace(form["MaGVTruongKhoa"]) ? null : form["MaGVTruongKhoa"].ToString()
                    };
                    _context.Khoa.Add(khoa);
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = "✅ Tạo tài khoản thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "❌ Lỗi lưu CSDL: " + ex.Message);
            }
        }

        return View(tk);
    }

    public async Task<IActionResult> Index()
    {
        if (TempData["Success"] != null)
        {
            ViewBag.Success = TempData["Success"];
        }

        var list = await _context.TaiKhoan.ToListAsync();
        return View(list);
    }

    // GET: Edit
    public async Task<IActionResult> Edit(string id)
    {
        if (id == null) return NotFound();

        var tk = await _context.TaiKhoan.FindAsync(id);
        if (tk == null) return NotFound();

        ViewBag.LopList = new SelectList(await _context.Lop.ToListAsync(), "MaLop", "TenLop");
        ViewBag.KhoaList = new SelectList(await _context.Khoa.ToListAsync(), "MaKhoa", "TenKhoa");

        ViewBag.VaiTro = tk.VaiTro;

        if (tk.VaiTro == "SinhVien")
            ViewBag.SinhVien = await _context.SinhVien.FirstOrDefaultAsync(s => s.MaSV == id);
        else if (tk.VaiTro == "GiangVien")
            ViewBag.GiangVien = await _context.GiangVien.FirstOrDefaultAsync(g => g.MaGV == id);
        else if (tk.VaiTro == "Khoa")
            ViewBag.Khoa = await _context.Khoa.FirstOrDefaultAsync(k => k.MaKhoa == id);

        return View(tk);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(string id, TaiKhoan tk, IFormCollection form)
    {
        if (id != tk.TenDangNhap) return NotFound();

        if (ModelState.IsValid)
        {
            _context.Update(tk);

            if (tk.VaiTro == "SinhVien")
            {
                var sv = await _context.SinhVien.FirstOrDefaultAsync(s => s.MaSV == id);
                if (sv != null)
                {
                    sv.HoTen = form["HoTen"];
                    sv.NgaySinh = DateTime.Parse(form["NgaySinh"]);
                    sv.GioiTinh = bool.Parse(form["GioiTinh"]);
                    sv.QueQuan = form["QueQuan"];
                    sv.MaLop = form["MaLop"];
                    sv.Email = form["Email"];  
                }
            }
            else if (tk.VaiTro == "GiangVien")
            {
                var gv = await _context.GiangVien.FirstOrDefaultAsync(g => g.MaGV == id);
                if (gv != null)
                {
                    gv.TenGV = form["TenGV"];
                    gv.Email = form["Email"];
                    gv.DienThoai = form["DienThoai"];
                    gv.MaKhoa = form["MaKhoa"];
                }
            }
            else if (tk.VaiTro == "Khoa")
            {
                var khoa = await _context.Khoa.FirstOrDefaultAsync(k => k.MaKhoa == id);
                if (khoa != null)
                {
                    khoa.TenKhoa = form["TenKhoa"];
                    khoa.MaGVTruongKhoa = string.IsNullOrWhiteSpace(form["MaGVTruongKhoa"])
                                            ? null
                                            : form["MaGVTruongKhoa"].ToString();
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "✅ Cập nhật thành công!";
            return RedirectToAction(nameof(Index));
        }

        return View(tk);
    }

    // GET: Delete
    public async Task<IActionResult> Delete(string id)
    {
        var tk = await _context.TaiKhoan.FindAsync(id);
        if (tk == null) return NotFound();
        return View(tk);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(string id)
    {
        var tk = await _context.TaiKhoan.FindAsync(id);
        if (tk == null) return NotFound();

        // Xoá dữ liệu liên quan
        if (tk.VaiTro == "SinhVien")
        {
            var sv = await _context.SinhVien.FirstOrDefaultAsync(s => s.MaSV == id);
            if (sv != null) _context.SinhVien.Remove(sv);
        }
        else if (tk.VaiTro == "GiangVien")
        {
            var gv = await _context.GiangVien.FirstOrDefaultAsync(g => g.MaGV == id);
            if (gv != null) _context.GiangVien.Remove(gv);
        }
        else if (tk.VaiTro == "Khoa")
        {
            var khoa = await _context.Khoa.FirstOrDefaultAsync(k => k.MaKhoa == id);
            if (khoa != null) _context.Khoa.Remove(khoa);
        }

        _context.TaiKhoan.Remove(tk);
        await _context.SaveChangesAsync();

        TempData["Success"] = "🗑️ Đã xoá tài khoản và dữ liệu liên quan.";
        return RedirectToAction(nameof(Index));
    }

}
