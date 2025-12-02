using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using hotelv1.ViewModels;
using hotelv1.Models;
using hotelv1.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace hotelv1.Controllers
{
    [Authorize(Roles = "Administrador,Recepcionista,Gerente")]
    public class ReservasController : Controller
    {

        private readonly ApplicationDbContext _context;

        public ReservasController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Index (reservas)
        public IActionResult Index(int page = 1)
        {
            const int pageSize = 10;
            var query = _context.Reservas.Include(r => r.Cliente).Include(r => r.Habitacion);
            var totalCount = query.Count();
            var totalPages = (int)System.Math.Ceiling(totalCount / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages && totalPages > 0) page = totalPages;

            var reservas = query
                .OrderByDescending(r => r.FechaEntrada)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            return View(reservas);
        }

        [Authorize(Roles = "Administrador,Recepcionista")]
        public IActionResult Create(int? habitacionId)
        {
            var model = new ReservaViewModel
            {
                Clientes = _context.Clientes.ToList(),
                Habitaciones = _context.Habitaciones
                    .Where(h => (h.Disponible && !h.Ocupada) || (habitacionId != null && h.HabitacionId == habitacionId))
                    .ToList(),
                Servicios = _context.Servicios.ToList(),
                FechaEntrada = DateTime.Today,
                FechaSalida = DateTime.Today.AddDays(1),
                Estado = "Pendiente",
                HabitacionId = habitacionId ?? 0
            };
            ViewBag.HabitacionBloqueada = habitacionId != null;
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Administrador,Recepcionista")]
        public IActionResult Create(ReservaViewModel model)
        {
            // Validaciones años y diferencia entre fechas
            if (model.FechaEntrada.Year < 2023 || model.FechaEntrada.Year > 2028)
            {
                ModelState.AddModelError(nameof(model.FechaEntrada), "La fecha de entrada debe estar entre 2023 y 2028.");
            }
            if (model.FechaSalida.Year < 2023 || model.FechaSalida.Year > 2028)
            {
                ModelState.AddModelError(nameof(model.FechaSalida), "La fecha de salida debe estar entre 2023 y 2028.");
            }
            if (model.FechaEntrada.Date == model.FechaSalida.Date)
            {
                ModelState.AddModelError(nameof(model.FechaSalida), "La fecha de salida no puede ser la misma que la fecha de entrada.");
            }

            // Calcular total y servicios antes de validar el modelo
            var habitacionRef = _context.Habitaciones.FirstOrDefault(h => h.HabitacionId == model.HabitacionId);
            var dias = (model.FechaSalida - model.FechaEntrada).Days;
            if (dias < 1) dias = 1;
            decimal totalCalc = habitacionRef != null ? habitacionRef.PrecioPorNoche * dias : 0;
            var serviciosSeleccionados = _context.Servicios.Where(s => model.ServiciosSeleccionados.Contains(s.ServicioId)).ToList();
            decimal totalServicios = serviciosSeleccionados.Sum(s => s.Precio);
            totalCalc += totalServicios;

            if (string.Equals(model.Estado, "Cancelada", StringComparison.OrdinalIgnoreCase))
            {
                // En reservas canceladas, total = 0 pero no asignar null a MetodoPago
                totalCalc = 0m;
                model.Total = 0m;
            }
            else
            {
                model.Total = totalCalc;
            }

            if (ModelState.IsValid)
            {
                var reserva = new hotelv1.Models.Entities.Reserva
                {
                    ClienteId = model.ClienteId,
                    HabitacionId = model.HabitacionId,
                    FechaEntrada = model.FechaEntrada,
                    FechaSalida = model.FechaSalida,
                    Estado = model.Estado,
                    Total = model.Total,
                    // Asegurar que MetodoPago no sea null al persistir 
                    MetodoPago = string.IsNullOrWhiteSpace(model.MetodoPago) ? "Efectivo" : model.MetodoPago
                };
                _context.Reservas.Add(reserva);
                _context.SaveChanges(); 
                // Guardar relación muchos a muchos
                foreach (var servicio in serviciosSeleccionados)
                {
                    _context.ReservaServicios.Add(new hotelv1.Models.Entities.ReservaServicio
                    {
                        ReservaId = reserva.ReservaId,
                        ServicioId = servicio.ServicioId
                    });
                }
                // Marcar habitación como ocupada sólo si la reserva NO está cancelada
                if (habitacionRef != null && !string.Equals(model.Estado, "Cancelada", StringComparison.OrdinalIgnoreCase))
                {
                    habitacionRef.Ocupada = true;
                }
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            model.Clientes = _context.Clientes.ToList();
            model.Habitaciones = _context.Habitaciones.Where(h => h.Disponible && !h.Ocupada).ToList();
            model.Servicios = _context.Servicios.ToList();
            return View(model);
        }

        [Authorize(Roles = "Administrador,Recepcionista")]
        public IActionResult Edit(int id)
        {
            var reserva = _context.Reservas.Find(id);
            if (reserva == null)
                return NotFound();
            var serviciosReserva = _context.ReservaServicios.Where(rs => rs.ReservaId == id).Select(rs => rs.ServicioId).ToList();
            var model = new ReservaViewModel
            {
                ClienteId = reserva.ClienteId,
                HabitacionId = reserva.HabitacionId,
                FechaEntrada = reserva.FechaEntrada,
                FechaSalida = reserva.FechaSalida,
                Estado = reserva.Estado,
                Total = reserva.Total,
                MetodoPago = reserva.MetodoPago,
                Clientes = _context.Clientes.ToList(),
                Habitaciones = _context.Habitaciones
                    .Where(h => (h.Disponible && !h.Ocupada) || h.HabitacionId == reserva.HabitacionId)
                    .ToList(),
                Servicios = _context.Servicios.ToList(),
                ServiciosSeleccionados = serviciosReserva
            };
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Administrador,Recepcionista")]
        public IActionResult Edit(int id, ReservaViewModel model)
        {
            var reserva = _context.Reservas.Find(id);
            if (reserva == null)
                return NotFound();
            // Validaciones 
            if (model.FechaEntrada.Year < 2023 || model.FechaEntrada.Year > 2028)
            {
                ModelState.AddModelError(nameof(model.FechaEntrada), "La fecha de entrada debe estar entre 2023 y 2028.");
            }
            if (model.FechaSalida.Year < 2023 || model.FechaSalida.Year > 2028)
            {
                ModelState.AddModelError(nameof(model.FechaSalida), "La fecha de salida debe estar entre 2023 y 2028.");
            }
            if (model.FechaEntrada.Date == model.FechaSalida.Date)
            {
                ModelState.AddModelError(nameof(model.FechaSalida), "La fecha de salida no puede ser la misma que la fecha de entrada.");
            }

            // Calcular total y servicios antes de validar el modelo
            var habitacion = _context.Habitaciones.FirstOrDefault(h => h.HabitacionId == model.HabitacionId);
            var dias = (model.FechaSalida - model.FechaEntrada).Days;
            if (dias < 1) dias = 1;
            decimal totalCalc = habitacion != null ? habitacion.PrecioPorNoche * dias : 0;
            var serviciosSeleccionados = _context.Servicios.Where(s => model.ServiciosSeleccionados.Contains(s.ServicioId)).ToList();
            decimal totalServicios = serviciosSeleccionados.Sum(s => s.Precio);
            totalCalc += totalServicios;

            if (string.Equals(model.Estado, "Cancelada", StringComparison.OrdinalIgnoreCase))
            {
                // No asignar null a MetodoPago: mantener valor existente en la entidad o un valor por defecto
                totalCalc = 0m;
                model.Total = 0m;
            }
            else
            {
                model.Total = totalCalc;
            }

            if (ModelState.IsValid)
            {
                // Si la reserva se marca como Cancelada: liberar habitaciones
                if (string.Equals(model.Estado, "Cancelada", StringComparison.OrdinalIgnoreCase))
                {
                    // Liberar la habitación anterior (si existe)
                    var habitacionAnterior = _context.Habitaciones.FirstOrDefault(h => h.HabitacionId == reserva.HabitacionId);
                    if (habitacionAnterior != null)
                    {
                        habitacionAnterior.Ocupada = false;
                    }
                    // Liberar la habitación seleccionada (si exista)
                    if (habitacion != null)
                    {
                        habitacion.Ocupada = false;
                    }
                }
                else
                {
                    // Si se cambia de habitación, liberar la anterior y ocupar la nueva
                    if (reserva.HabitacionId != model.HabitacionId)
                    {
                        var habitacionAnterior = _context.Habitaciones.FirstOrDefault(h => h.HabitacionId == reserva.HabitacionId);
                        if (habitacionAnterior != null)
                        {
                            habitacionAnterior.Ocupada = false;
                        }
                        if (habitacion != null)
                        {
                            habitacion.Ocupada = true;
                        }
                    }
                }

                reserva.ClienteId = model.ClienteId;
                reserva.HabitacionId = model.HabitacionId;
                reserva.FechaEntrada = model.FechaEntrada;
                reserva.FechaSalida = model.FechaSalida;
                reserva.Estado = model.Estado;
                // Si la reserva queda cancelada guardar total 0
                reserva.Total = model.Total;
                // Evitar asignar null a la entidad; conservar el valor anterior o usar un valor por defecto
                reserva.MetodoPago = string.IsNullOrWhiteSpace(model.MetodoPago) ? (reserva.MetodoPago ?? "Efectivo") : model.MetodoPago;
                // Actualizar servicios asociados
                var serviciosActuales = _context.ReservaServicios.Where(rs => rs.ReservaId == reserva.ReservaId).ToList();
                _context.ReservaServicios.RemoveRange(serviciosActuales);
                foreach (var servicio in serviciosSeleccionados)
                {
                    _context.ReservaServicios.Add(new hotelv1.Models.Entities.ReservaServicio
                    {
                        ReservaId = reserva.ReservaId,
                        ServicioId = servicio.ServicioId
                    });
                }
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            model.Clientes = _context.Clientes.ToList();
            model.Habitaciones = _context.Habitaciones
                .Where(h => (h.Disponible && !h.Ocupada) || h.HabitacionId == reserva.HabitacionId)
                .ToList();
            model.Servicios = _context.Servicios.ToList();
            return View(model);
        }

        [Authorize(Roles = "Administrador")]
        public IActionResult Delete(int id)
        {
            var reserva = _context.Reservas.Include(r => r.Cliente).Include(r => r.Habitacion).FirstOrDefault(r => r.ReservaId == id);
            if (reserva == null)
                return NotFound();
            return View(reserva);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Administrador")]
        public IActionResult DeleteConfirmed(int id)
        {
            var reserva = _context.Reservas.Find(id);
            if (reserva != null)
            {
                // Eliminar servicios asociados primero para evitar error de FK
                var servicios = _context.ReservaServicios.Where(rs => rs.ReservaId == id).ToList();
                if (servicios.Any())
                {
                    _context.ReservaServicios.RemoveRange(servicios);
                }
                // Liberar habitación asociada al eliminar la reserva
                var habitacion = _context.Habitaciones.FirstOrDefault(h => h.HabitacionId == reserva.HabitacionId);
                if (habitacion != null)
                {
                    habitacion.Ocupada = false;
                }
                _context.Reservas.Remove(reserva);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // Métodos para Factura
        public IActionResult FacturaIndex()
        {
            var facturas = _context.Facturas.Include(f => f.Reserva).ThenInclude(r => r.Cliente).ToList();
            return View(facturas);
        }

        // GET: FacturaCreate
        public IActionResult FacturaCreate()
        {
            // Cargar desde BD (incluye habitación) y luego filtrar en memoria por seguridad
            var reservasDisponibles = _context.Reservas
                .AsNoTracking()
                .Include(r => r.Habitacion)
                .ToList()
                .Where(r => !string.IsNullOrWhiteSpace(r.Estado) 
                            && !r.Estado.Trim().Equals("Cancelada", StringComparison.OrdinalIgnoreCase))
                .ToList();

            ViewBag.Reservas = reservasDisponibles
                .Select(r => new SelectListItem
                {
                    Value = r.ReservaId.ToString(),
                    Text = $"Hab. {r.Habitacion?.Numero} | {r.FechaEntrada:dd/MM/yyyy} - {r.FechaSalida:dd/MM/yyyy} | S/ {r.Total:0.00}"
                })
                .ToList();

            return View();
        }

        // POST: FacturaCreate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult FacturaCreate(int ReservaId, string Detalle, decimal? Monto)
        {
            if (ReservaId <= 0) ModelState.AddModelError("ReservaId", "Seleccione una reserva válida.");

            // Verificación server-side estricta usando Trim()
            var reserva = _context.Reservas.Find(ReservaId);
            if (reserva == null || string.Equals((reserva.Estado ?? string.Empty).Trim(), "Cancelada", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError("ReservaId", "La reserva seleccionada no está disponible para facturar.");
            }

            // Determinar monto final: preferir Monto enviado, luego total de la reserva, finalmente 0
            decimal montoFinal = 0m;
            if (Monto.HasValue)
            {
                montoFinal = Monto.Value;
            }
            else if (reserva != null && reserva.Total > 0m)
            {
                montoFinal = reserva.Total;
            }
            // si no hay monto y reserva.Total == 0 => montoFinal queda 0m (permitir guardar)

            if (!ModelState.IsValid)
            {
                // Re-popular ViewBag.Reservas (mismo filtro que en GET)
                var reservas = _context.Reservas
                    .AsNoTracking()
                    .Include(r => r.Habitacion)
                    .ToList()
                    .Where(r => !string.IsNullOrWhiteSpace(r.Estado) 
                                && !r.Estado.Trim().Equals("Cancelada", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                ViewBag.Reservas = reservas
                    .Select(r => new SelectListItem
                    {
                        Value = r.ReservaId.ToString(),
                        Text = $"Hab. {r.Habitacion?.Numero} | {r.FechaEntrada:dd/MM/yyyy} - {r.FechaSalida:dd/MM/yyyy} | S/ {r.Total:0.00}"
                    })
                    .ToList();

                return View();
            }

            // Crear la factura (MontoTotal sigue siendo decimal no-nullable, guardamos 0 si no hay monto)
            var factura = new hotelv1.Models.Entities.Factura
            {
                ReservaId = ReservaId,
                Detalle = Detalle,
                FechaEmision = DateTime.Now,
                MontoTotal = montoFinal
            };

            _context.Facturas.Add(factura);
            _context.SaveChanges();

            return RedirectToAction("FacturaIndex");
        }
    }
}