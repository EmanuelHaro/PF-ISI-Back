using InfoTrack.Infraestructura.Contrato;
using InfoTrack.Dominio.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Infraestructura.Servicio
{
    public class TurnoRepository: ITurnoRepository
    {
        private readonly DBInfotrackContext _dbContext;
        public TurnoRepository(DBInfotrackContext dbContext)
        {
            _dbContext = dbContext;
        }

        // Obtener el próximo turno pendiente
        public async Task<TurnoDTO> ObtenerProximoTurnoAsync()
        {
            try
            {
                return await _dbContext.Turnos
                .Include(t => t.IdEstadoTurno)
                .Include(t => t.IdTramite)
                .Where(t => t.EstadoTurno.Descripcion == "Pendiente")
                .OrderBy(t => t.HoraDePedido)
                .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                throw ex;
            }
            
        }

        // Obtener todos los turnos pendientes
        public async Task<List<TurnoDTO>> ObtenerTurnosPendientesAsync()
        {
            return await _dbContext.Turnos
                .Include(t => t.EstadoTurno)
                .Include(t => t.Tramite)
                .Where(t => t.EstadoTurno.Descripcion == "Pendiente")
                .ToListAsync();
        }

        // Contar cuántas personas están adelante en la fila
        public async Task<int> CantidadPersonasAdelanteAsync(string numeroTurno)
        {
            var turno = await _dbContext.Turnos.FirstOrDefaultAsync(t => t.NombreTurno == numeroTurno);
            return await _dbContext.Turnos
                .Where(t => t.EstadoTurno.Descripcion == "Pendiente" && t.HoraDePedido < turno.HoraDePedido)
                .CountAsync();
        }

        // Actualizar el estado de un turno
        public async Task ActualizarEstadoTurnoAsync(string nombreTurno, int nuevoEstado)
        {
            var turno = await _dbContext.Turnos.FirstOrDefaultAsync(c => c.NombreTurno == nombreTurno);
            if (turno != null)
            {
                var estado = await _dbContext.EstadoTurnos.FirstOrDefaultAsync(e => e.IdEstadoTurno == nuevoEstado);
                if (estado != null)
                {
                    turno.IdEstadoTurno = estado.IdEstadoTurno;
                    turno.HoraRealAtencion = estado.Descripcion == "En Atencion" ? DateTime.Now : turno.HoraRealAtencion;
                    await _dbContext.SaveChangesAsync();
                }
            }
        }

        // Crear un nuevo turno
        public async Task CrearTurnoAsync(TurnoDTO turno)
        {
            _dbContext.Turnos.Add(turno);
            await _dbContext.SaveChangesAsync();
        }

    }
}

