using Microsoft.AspNetCore.Mvc;
using hotelv1.ViewModels;
using hotelv1.Data;
using Microsoft.AspNetCore.Authorization;
using System.Linq;

namespace hotelv1.Controllers
{
    [Authorize(Roles = "Administrador,Recepcionista,Gerente")]
    public class ClientesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClientesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(int page = 1)
        {
            const int pageSize = 10;
            var totalCount = _context.Clientes.Count();
            var totalPages = (int)System.Math.Ceiling(totalCount / (double)pageSize);
            if (page < 1) page = 1;
            if (page > totalPages && totalPages > 0) page = totalPages;

            var clientes = _context.Clientes
                .OrderBy(c => c.Apellido).ThenBy(c => c.Nombre)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            return View(clientes);
        }

        [Authorize(Roles = "Administrador,Recepcionista")] // Solo admin y recepcionista pueden crear
        public IActionResult Create()
        {
            return View(new ClienteViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Recepcionista")]
        public IActionResult Create(ClienteViewModel model)
        {
            // Normalizar valores para comparación
            var nombreNorm = (model.Nombre ?? string.Empty).Trim().ToLowerInvariant();
            var apellidoNorm = (model.Apellido ?? string.Empty).Trim().ToLowerInvariant();
            var telefonoNorm = (model.Telefono ?? string.Empty).Trim();
            var emailNorm = (model.Email ?? string.Empty).Trim().ToLowerInvariant();

            // Comprobar duplicados: mismo nombre + apellido y (mismo teléfono OR mismo email)
            bool existeDuplicado = false;

            if (!string.IsNullOrEmpty(telefonoNorm))
            {
                existeDuplicado = _context.Clientes.Any(c =>
                    (c.Nombre ?? string.Empty).ToLower() == nombreNorm &&
                    (c.Apellido ?? string.Empty).ToLower() == apellidoNorm &&
                    (c.Telefono ?? string.Empty) == telefonoNorm
                );
            }

            if (!existeDuplicado && !string.IsNullOrEmpty(emailNorm))
            {
                existeDuplicado = _context.Clientes.Any(c =>
                    (c.Nombre ?? string.Empty).ToLower() == nombreNorm &&
                    (c.Apellido ?? string.Empty).ToLower() == apellidoNorm &&
                    ((c.Email ?? string.Empty).ToLower()) == emailNorm
                );
            }

            if (existeDuplicado)
            {
                ModelState.AddModelError(string.Empty, "Ya existe un cliente con esos datos (nombre/apellido y teléfono o email).");
            }

            if (ModelState.IsValid)
            {
                var cliente = new hotelv1.Models.Entities.Cliente
                {
                    Nombre = model.Nombre,
                    Apellido = model.Apellido,
                    Telefono = model.Telefono,
                    Email = model.Email,
                    Direccion = model.Direccion,
                    FechaRegistro = model.FechaRegistro,
                    Activo = model.Activo
                };

                _context.Clientes.Add(cliente);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }

            // Si falla la validación, devolver la vista con el modelo para mostrar errores
            return View(model);
        }

        [Authorize(Roles = "Administrador,Recepcionista")]
        public IActionResult Edit(int id)
        {
            var cliente = _context.Clientes.Find(id);
            if (cliente == null)
                return NotFound();
            var model = new ClienteViewModel
            {
                ClienteId = cliente.ClienteId,
                Nombre = cliente.Nombre,
                Apellido = cliente.Apellido,
                Telefono = cliente.Telefono,
                Email = cliente.Email,
                Direccion = cliente.Direccion,
                FechaRegistro = cliente.FechaRegistro,
                Activo = cliente.Activo
            };
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = "Administrador,Recepcionista")]
        public IActionResult Edit(int id, ClienteViewModel model)
        {
            var cliente = _context.Clientes.Find(id);
            if (cliente == null)
                return NotFound();
            if (ModelState.IsValid)
            {
                cliente.Nombre = model.Nombre;
                cliente.Apellido = model.Apellido;
                cliente.Telefono = model.Telefono;
                cliente.Email = model.Email;
                cliente.Direccion = model.Direccion;
                cliente.FechaRegistro = model.FechaRegistro;
                cliente.Activo = model.Activo;
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(model);
        }

        [Authorize(Roles = "Administrador")]
        public IActionResult Delete(int id)
        {
            var cliente = _context.Clientes.Find(id);
            if (cliente == null)
                return NotFound();
            return View(cliente);
        }

        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Administrador")]
        public IActionResult DeleteConfirmed(int id)
        {
            var cliente = _context.Clientes.Find(id);
            if (cliente != null)
            {
                _context.Clientes.Remove(cliente);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }
    }
}