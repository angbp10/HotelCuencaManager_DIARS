using hotelv1.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace hotelv1.Data
{
    public static class SeedDemoData
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            var rng = new Random();

            if (!context.Habitaciones.Any())
            {
                var habitaciones = new List<Habitacion>();
                for (int i = 1; i <= 50; i++)
                {
                    // Precio dentro del rango permitido (mayor a 30 y menor a 100)
                    decimal precio = 35 + (i % 6) * 10; // 35,45,55,65,75,85

                    // Determinar motivos de no disponibilidad:
                    // mantenimiento (cada 5), ocupada por regla (cada 7), resto potencialmente disponible
                    bool esMantenimiento = (i % 5 == 0);
                    bool esOcupadaPorRegla = (i % 7 == 0);

                    // Si alguna de las dos condiciones se cumple, la habitación NO está disponible
                    bool disponible = !(esMantenimiento || esOcupadaPorRegla);

                    string observacion = null;
                    bool ocupada;

                    if (!disponible)
                    {
                        // No disponible -> siempre ocupada y observación entre las opciones solicitadas
                        ocupada = true;
                        if (esMantenimiento)
                        {
                            observacion = "En mantenimiento";
                        }
                        else
                        {
                            observacion = "Falta limpieza";
                        }
                    }
                    else
                    {
                        // Disponible -> puede estar ocupada o libre (aleatorio)
                        ocupada = rng.Next(0, 2) == 0; // true o false
                        // Si está disponible no dejamos observación de estado
                        observacion = null;
                    }

                    var habitacion = new Habitacion
                    {
                        Numero = (100 + i).ToString(),
                        Tipo = i % 4 == 0 ? "Suite" : i % 3 == 0 ? "Familiar" : i % 2 == 0 ? "Doble" : "Individual",
                        PrecioPorNoche = precio,
                        Disponible = disponible,
                        Descripcion = $"Habitación de prueba número {i}",
                        ObservacionEstado = observacion,
                        Ocupada = ocupada,
                        FotoUrl = null
                    };

                    habitaciones.Add(habitacion);
                }
                context.Habitaciones.AddRange(habitaciones);
            }

            if (!context.Clientes.Any())
            {
                var clientes = new List<Cliente>();
                for (int i = 1; i <= 30; i++)
                {
                    clientes.Add(new Cliente
                    {
                        Nombre = $"Cliente{i}",
                        Apellido = $"Apellido{i}",
                        Email = $"cliente{i}@demo.com",
                        Telefono = $"099000{i:0000}",
                        Direccion = $"Calle {i} #123"
                    });
                }
                context.Clientes.AddRange(clientes);
            }

            if (!context.Empleados.Any())
            {
                var empleados = new List<Empleado>();
                for (int i = 1; i <= 10; i++)
                {
                    empleados.Add(new Empleado
                    {
                        Nombre = $"Empleado{i}",
                        Apellido = $"Apellido{i}",
                        Email = $"empleado{i}@hotel.com",
                        Telefono = $"098100{i:0000}",
                        Puesto = i % 2 == 0 ? "Recepcionista" : "Limpieza",
                        FechaContratacion = DateTime.Today.AddDays(-i * 30),
                        Activo = true
                    });
                }
                context.Empleados.AddRange(empleados);
            }

            if (!context.Servicios.Any())
            {
                var servicios = new List<Servicio>
                {
                    new Servicio { Nombre = "Desayuno", Precio = 10 },
                    new Servicio { Nombre = "Almuerzo", Precio = 18 },
                    new Servicio { Nombre = "Spa", Precio = 25 },
                    new Servicio { Nombre = "Lavandería", Precio = 8 },
                    new Servicio { Nombre = "Transporte", Precio = 15 }
                };
                context.Servicios.AddRange(servicios);
            }

            await context.SaveChangesAsync();
        }

        public static async Task DeleteAllAsync(ApplicationDbContext context)
        {
            context.Reservas.RemoveRange(context.Reservas);
            context.Facturas.RemoveRange(context.Facturas);
            context.Habitaciones.RemoveRange(context.Habitaciones);
            context.Clientes.RemoveRange(context.Clientes);
            context.Empleados.RemoveRange(context.Empleados);
            context.Servicios.RemoveRange(context.Servicios);
            await context.SaveChangesAsync();
        }
    }
}
