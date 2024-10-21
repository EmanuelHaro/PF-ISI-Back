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
                .Where(t => t.IdEstadoTurno == 1)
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
                .Where(t => t.IdEstadoTurno == 1)
                .ToListAsync();
        }

        // Contar cuántas personas están adelante en la fila
        public async Task<int> CantidadPersonasAdelanteAsync(string numeroTurno)
        {
            var turno = await _dbContext.Turnos.FirstOrDefaultAsync(t => t.NombreTurno == numeroTurno);
            return await _dbContext.Turnos
                .Where(t => t.IdEstadoTurno == 1 && t.HoraDePedido < turno.HoraDePedido)
                .CountAsync();
        }


        // Crear un nuevo turno
        public async Task CrearTurnoAsync(TurnoDTO turno)
        {
            _dbContext.Turnos.Add(turno);
            await _dbContext.SaveChangesAsync();
        }

        public Task<TramiteDTO> ObtenerNombreTramite(int id)
        {
            return _dbContext.Tramites.FirstOrDefaultAsync(c => c.IdTramite == id);
        }

        public Task<EstadoTurnoDTO> ObtenerNombreEstadoTurno(int id)
        {
            return _dbContext.EstadoTurnos.FirstOrDefaultAsync(c => c.IdEstadoTurno == id);
        }
    }
}

