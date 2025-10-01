using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DiemRenLuyen.Data;
using DiemRenLuyen.Models.SinhVienModels;

namespace sieunhanPCTSV.Controllers
{
    public class TieuChiController : Controller
    {
        private readonly DiemRenLuyenContext _context;

        public TieuChiController(DiemRenLuyenContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _context.TieuChi.ToListAsync());
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(TieuChi model)
        {
            if (ModelState.IsValid)
            {
                _context.TieuChi.Add(model);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (id == null)
                return NotFound();

            var tc = await _context.TieuChi.FindAsync(id);
            if (tc == null)
                return NotFound();

            return View(tc);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(TieuChi model)
        {
            if (ModelState.IsValid)
            {
                _context.Update(model);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index");
            }
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            var tc = await _context.TieuChi.FindAsync(id);
            if (tc != null)
            {
                _context.TieuChi.Remove(tc);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }
    }
}
