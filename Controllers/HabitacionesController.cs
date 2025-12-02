using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using hotelv1.Data;
using hotelv1.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace hotelv1.Controllers
{
    // Allow Limpieza/Mantenimiento to access Index and ToggleEstado only
    [Authorize]
    public class HabitacionesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HabitacionesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = "Mantenimiento")]
        public IActionResult EditEstado(int id)
        {
            var habitacion = _context.Habitaciones.Find(id);
            if (habitacion == null)
                return NotFound();
            var model = new HabitacionViewModel
            {
                HabitacionId = habitacion.HabitacionId,
                Numero = habitacion.Numero,
                Tipo = habitacion.Tipo,
                PrecioPorNoche = habitacion.PrecioPorNoche,
                Disponible = habitacion.Disponible,
                ObservacionEstado = habitacion.ObservacionEstado
            };
            return View("EditEstado", model);
        }

        [HttpPost]
        [Authorize(Roles = "Mantenimiento")]
        public IActionResult EditEstado(HabitacionViewModel model)
        {
            var habitacion = _context.Habitaciones.Find(model.HabitacionId);
            if (habitacion == null)
                return NotFound();
            if (ModelState.IsValid)
            {
                habitacion.Disponible = model.Disponible;
                habitacion.ObservacionEstado = model.ObservacionEstado;
                // Si se marca como no disponible forzar ocupada
                if (!habitacion.Disponible) habitacion.Ocupada = true;
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            // Solo mostrar los campos permitidos
            model.Numero = habitacion.Numero;
            model.Tipo = habitacion.Tipo;
            model.PrecioPorNoche = habitacion.PrecioPorNoche;
            return View("EditEstado", model);
        }

        
        public IActionResult Index(string filter = "all", int page = 1)
        {
            const int pageSize = 10;

            var query = _context.Habitaciones.AsNoTracking().AsQueryable();

            // Aplicar filtro solicitado
            filter = (filter ?? "all").ToLowerInvariant();
            ViewBag.Filter = filter;
            if (filter == "available")
            {
                query = query.Where(h => h.Disponible);
            }
            else if (filter == "unavailable")
            {
                query = query.Where(h => !h.Disponible);
            }

            var totalCount = query.Count();
            var totalPages = (int)System.Math.Ceiling(totalCount / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages && totalPages > 0) page = totalPages;

            var habitaciones = query
                .OrderBy(h => h.Numero)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;

            return View(habitaciones);
        }

        [Authorize(Roles = "Administrador")]
        public IActionResult Create()
        {
            return View(new HabitacionViewModel { TiposDisponibles = new List<string> { "Suite","Doble","Individual","Familiar" } });
        }

        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public IActionResult Create(hotelv1.Models.Entities.Habitacion habitacion)
        {
            // si NO está disponible, forzar Ocupada = true
            if (!habitacion.Disponible)
            {
                habitacion.Ocupada = true;
            }

            if (ModelState.IsValid)
            {
                _context.Habitaciones.Add(habitacion);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            return View(habitacion);
        }

        [Authorize(Roles = "Administrador")]
        public IActionResult Edit(int id)
        {
            var habitacion = _context.Habitaciones.Find(id);
            if (habitacion == null)
                return NotFound();
            var model = new HabitacionViewModel
            {
                HabitacionId = habitacion.HabitacionId,
                Numero = habitacion.Numero,
                Tipo = habitacion.Tipo,
                PrecioPorNoche = habitacion.PrecioPorNoche,
                Disponible = habitacion.Disponible,
                Descripcion = habitacion.Descripcion,
                ObservacionEstado = habitacion.ObservacionEstado,
                Ocupada = habitacion.Ocupada,
                FotoUrl = habitacion.FotoUrl,
                TiposDisponibles = new List<string> { "Suite", "Doble", "Individual", "Familiar" }
            };
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Administrador")]
        public IActionResult Edit(int id, HabitacionViewModel model)
        {
            var habitacion = _context.Habitaciones.Find(id);
            if (habitacion == null)
                return NotFound();
            // Validar número único (excepto la misma habitación)
            if (_context.Habitaciones.Any(h => h.Numero == model.Numero && h.HabitacionId != id))
            {
                ModelState.AddModelError("Numero", "Ya existe una habitación con ese número.");
            }

            // Validación estricta de precio (>30 y <100)
            if (model.PrecioPorNoche <= 29m || model.PrecioPorNoche >= 101m)
            {
                ModelState.AddModelError("PrecioPorNoche", "El precio debe ser mayor a S/. 30 y menor a S/. 100.");
            }

            // Procesar archivo de foto si se subió uno nuevo
            var file = Request.Form.Files["FotoFile"];
            if (file != null && file.Length > 0)
            {
                var uploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/img/habitaciones");
                if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);
                var fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                var filePath = Path.Combine(uploads, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    file.CopyTo(stream);
                }
                habitacion.FotoUrl = "/img/habitaciones/" + fileName;
            }
            else
            {
                // Si no se sube nueva foto, mantener la actual
                habitacion.FotoUrl = model.FotoUrl;
            }
            if (ModelState.IsValid)
            {
                habitacion.Numero = model.Numero;
                habitacion.Tipo = model.Tipo;
                habitacion.PrecioPorNoche = model.PrecioPorNoche;
                habitacion.Disponible = model.Disponible;
                habitacion.Descripcion = model.Descripcion;
                habitacion.ObservacionEstado = model.ObservacionEstado;
                // Si se marca No disponible forzar Ocupada = true
                habitacion.Ocupada = model.Disponible ? model.Ocupada : true;
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            // Recargar tipos disponibles si hay error
            model.TiposDisponibles = new List<string> { "Suite", "Doble", "Individual", "Familiar" };
            return View(model);
        }

        [Authorize(Roles = "Administrador")]
        public IActionResult Delete(int id)
        {
            var habitacion = _context.Habitaciones.Find(id);
            if (habitacion == null)
                return NotFound();
            return View(habitacion);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Administrador")]
        public IActionResult DeleteConfirmed(int id)
        {
            var habitacion = _context.Habitaciones.Find(id);
            if (habitacion != null)
            {
                _context.Habitaciones.Remove(habitacion);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [Authorize(Roles = "Mantenimiento")]
        public IActionResult ToggleEstado(int id)
        {
            var habitacion = _context.Habitaciones.Find(id);
            if (habitacion == null)
                return NotFound();
            habitacion.Disponible = !habitacion.Disponible;
            if (!habitacion.Disponible) habitacion.Ocupada = true;
            _context.SaveChanges();
            return RedirectToAction("Index");
        }
    }
}