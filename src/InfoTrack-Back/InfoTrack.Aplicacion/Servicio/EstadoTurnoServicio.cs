using AutoMapper;
using InfoTrack.Infraestructura.Contrato;
using InfoTrack.Services.Contrato;
using InfoTrack.Dominio.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Services.Servicio
{
    public class EstadoTurnoServicio: IEstadoTurnoServicio
    {
        private readonly IMapper _mapper;
        private readonly ICrudRepositorio<EstadoTurnoDTO> _modeloRepositorio;

        public EstadoTurnoServicio(IMapper mapper,ICrudRepositorio<EstadoTurnoDTO> modeloRepositorio)
        {
            _mapper = mapper;
            _modeloRepositorio = modeloRepositorio;
        }


        public async Task<List<EstadoTurno>> ListarEstadoTurnos()
        {
            try
            {
                List<EstadoTurnoDTO> listaEstadoTurno = new List<EstadoTurnoDTO>();
                var listaDB = await _modeloRepositorio.Obtener().ToListAsync();

                foreach (var estadoTurno in listaDB)
                {
                    listaEstadoTurno.Add(estadoTurno);
                }

                List<EstadoTurno> lista = _mapper.Map<List<EstadoTurno>>(listaEstadoTurno);
                return lista;

            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<EstadoTurno> ObtenerEstadoTurno(int idEstadoTurno)
        {
            try
            {
                var dbEstadoTurno = await _modeloRepositorio.Obtener(c => c.IdEstadoTurno == idEstadoTurno).FirstOrDefaultAsync();

                if (dbEstadoTurno == null)
                {
                    throw new TaskCanceledException("No se encontraron resultados");
                }

                var estTurno = _mapper.Map<EstadoTurno>(dbEstadoTurno);

                return estTurno;

            }
            catch (Exception ex)
            {
                throw;
            }
        }
    }
}
