using InfoTrack.Infraestructura.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Utilities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Infraestructura.Servicio
{
    public class TurnoRepository : ITurnoRepository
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
                .OrderBy(t => t.FechaDeCreacion)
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
        public async Task<int> CantidadPersonasAdelanteAsync(int idTurno)
        {
            var turno = await _dbContext.Turnos.FirstOrDefaultAsync(t => t.IdTurno == idTurno);
            return await _dbContext.Turnos
                .Where(t => t.IdEstadoTurno == 1 && t.FechaDeCreacion < turno.FechaDeCreacion)
                .CountAsync();
        }


        // Crear un nuevo turno
        public async Task<bool> CrearTurnoAsync(TurnoDTO turno)
        {
            try
            {
                _dbContext.Turnos.Add(turno);
                await _dbContext.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                throw ex;
            }
            
        }

        public async Task<TurnoDTO> ObtenerUltimoTurnoDeHoy()
        {
            // Use UTC day boundary to avoid host/container timezone drift.
            var todayUtc = SystemClock.UtcTodayDate;
            var result = await _dbContext.Turnos
                .Where(t => t.FechaDeCreacion.Date == todayUtc)
                .OrderByDescending(t => t.FechaDeCreacion)
                .FirstOrDefaultAsync();

            return result;
        }

        public Task<int> ObtenerEstadoTurno(int idTurno)
        {
            return _dbContext.Turnos
                .Where(t => t.IdTurno == idTurno)
                .Select(t => t.IdEstadoTurno)
                .FirstOrDefaultAsync();
        }
    }
}
