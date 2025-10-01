using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DiemRenLuyen.Data;
using DiemRenLuyen.Models.SinhVienModels;

namespace sieunhanPCTSV.Controllers
{
    public class DotDanhGiaController : Controller
    {
        private readonly DiemRenLuyenContext _context;

        public DotDanhGiaController(DiemRenLuyenContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _context.DotDanhGias.ToListAsync());
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(DotDanhGia model)
        {
            if (ModelState.IsValid)
            {
                _context.DotDanhGias.Add(model);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            return View(model);
        }

        public async Task<IActionResult> Edit(string id)
        {
            if (id == null) return NotFound();
            var dot = await _context.DotDanhGias.FindAsync(id);
            if (dot == null) return NotFound();
            return View(dot);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(DotDanhGia model)
        {
            if (ModelState.IsValid)
            {
                _context.DotDanhGias.Update(model);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            var dot = await _context.DotDanhGias.FindAsync(id);
            if (dot != null)
            {
                _context.DotDanhGias.Remove(dot);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }
    }
}
