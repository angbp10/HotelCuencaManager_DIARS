using Microsoft.AspNetCore.Mvc;
using hotelv1.ViewModels;
using hotelv1.Data;
using Microsoft.AspNetCore.Authorization;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace hotelv1.Controllers
{
    [Authorize(Roles = "Administrador,Recepcionista,Gerente")]
    public class FacturasController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FacturasController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(int page = 1)
        {
            const int pageSize = 10;
            var query = _context.Facturas.Include(f => f.Reserva).ThenInclude(r => r.Cliente);
            var totalCount = query.Count();
            var totalPages = (int)System.Math.Ceiling(totalCount / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages && totalPages > 0) page = totalPages;

            var facturas = query
                .OrderByDescending(f => f.FechaEmision)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            return View(facturas);
        }

        [Authorize(Roles = "Administrador,Recepcionista")]
        public IActionResult Create()
        {
            var reservas = _context.Reservas.Include(r => r.Habitacion).ToList();
            return View(new FacturaViewModel { FechaEmision = DateTime.Today, Reservas = reservas });
        }

        [HttpPost]
        [Authorize(Roles = "Administrador,Recepcionista")]
        public IActionResult Create(FacturaViewModel model)
        {
            if (ModelState.IsValid)
            {
                // Validar que la reserva existe
                var reserva = _context.Reservas.FirstOrDefault(r => r.ReservaId == model.ReservaId);
                if (reserva == null)
                {
                    ModelState.AddModelError("ReservaId", "La reserva seleccionada no existe.");
                }
                else
                {
                    var factura = new hotelv1.Models.Entities.Factura
                    {
                        ReservaId = model.ReservaId,
                        FechaEmision = model.FechaEmision,
                        MontoTotal = model.MontoTotal,
                        Detalle = model.Detalle
                    };
                    _context.Facturas.Add(factura);
                    _context.SaveChanges();
                    return RedirectToAction("Index");
                }
            }
            model.Reservas = _context.Reservas.Include(r => r.Habitacion).ToList();
            return View(model);
        }

        [Authorize(Roles = "Administrador,Recepcionista")]
        public IActionResult Edit(int id)
        {
            var factura = _context.Facturas.Find(id);
            if (factura == null)
                return NotFound();
            var reservas = _context.Reservas.Include(r => r.Habitacion).ToList();
            var model = new FacturaViewModel
            {
                FacturaId = factura.FacturaId,
                ReservaId = factura.ReservaId,
                FechaEmision = factura.FechaEmision,
                MontoTotal = factura.MontoTotal,
                Detalle = factura.Detalle,
                Reservas = reservas ?? new List<hotelv1.Models.Entities.Reserva>()
            };
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Administrador,Recepcionista")]
        public IActionResult Edit(int id, FacturaViewModel model)
        {
            var factura = _context.Facturas.Find(id);
            if (factura == null)
                return NotFound();
            if (ModelState.IsValid)
            {
                var reserva = _context.Reservas.FirstOrDefault(r => r.ReservaId == model.ReservaId);
                if (reserva == null)
                {
                    ModelState.AddModelError("ReservaId", "La reserva seleccionada no existe.");
                }
                else
                {
                    factura.ReservaId = model.ReservaId;
                    factura.FechaEmision = model.FechaEmision;
                    factura.MontoTotal = model.MontoTotal;
                    factura.Detalle = model.Detalle;
                    _context.SaveChanges();
                    return RedirectToAction("Index");
                }
            }
            model.Reservas = _context.Reservas.Include(r => r.Habitacion).ToList() ?? new List<hotelv1.Models.Entities.Reserva>();
            return View(model);
        }

        [Authorize(Roles = "Administrador")]
        public IActionResult Delete(int id)
        {
            var factura = _context.Facturas.Find(id);
            if (factura == null)
                return NotFound();
            return View(factura);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Administrador")]
        public IActionResult DeleteConfirmed(int id)
        {
            var factura = _context.Facturas.Find(id);
            if (factura != null)
            {
                _context.Facturas.Remove(factura);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }
    }
}