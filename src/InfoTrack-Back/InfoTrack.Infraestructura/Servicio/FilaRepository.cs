using InfoTrack.Dominio.Models;
using InfoTrack.Infraestructura.Contrato;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Infraestructura.Servicio
{
    public class FilaRepository: IFilaRepository
    {
        private readonly DBInfotrackContext _dbContext;
        public FilaRepository(DBInfotrackContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<int> CantidadPersonasAdelanteAsync(int idTurno)
        {

            var turno = await _dbContext.Turnos.FirstOrDefaultAsync(t => t.IdTurno == idTurno);
            return await _dbContext.Turnos
                .Where(t => t.IdEstadoTurno == 1 && t.FechaDeCreacion < turno.FechaDeCreacion)
                .CountAsync();
        }

        public async Task<List<FilaVirtualDTO>> ObtenerFila()
        {
            return await _dbContext.FilasVirtuales.ToListAsync();
        }

        public async Task<FilaVirtualDTO> ObtenerFilaEnAtencion()
        {
            var filaConTurnoPendiente = await _dbContext.FilasVirtuales
           .Include(f => f.Turno) // Incluimos la relación para poder acceder al estado del turno
           .Where(f => f.Turno.IdEstadoTurno == (int)IdEstadoTurno.Atendiendo) // Filtramos por el estado del turno
           .OrderByDescending(f => f.Turno.FechaDeCreacion) // Ordenar por fecha de creación del turno de manera descendente
           .FirstOrDefaultAsync();

            return filaConTurnoPendiente;
        }

        public async Task<FilaVirtualDTO> ObtenerFilaPorLegajo(double? legajo)
        {
            // Si el legajo es nulo, no hay riesgo de duplicados por legajo, 
            // así que retornamos null para que el servicio continúe.
            if (legajo == null) return null;

            return await _dbContext.FilasVirtuales
                .Include(f => f.Turno)
                .FirstOrDefaultAsync(f => f.Turno.Legajo == legajo);
        }
        //public async Task<FilaVirtualDTO> ObtenerFilaPorLegajo(double legajo)
        //{
        //    return await _dbContext.FilasVirtuales
        //        .Include(f => f.Turno)
        //        .Where(f => f.Turno.Legajo == legajo)
        //        .FirstOrDefaultAsync();
        //}

        //f.Turno.IdEstadoTurno == (int) IdEstadoTurno.Atendiendo

    }
}
