using AutoMapper;
using Azure;
using InfoTrack.Infraestructura.Contrato;
using InfoTrack.Infraestructura.Servicio;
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
    public class TurnoServicio: ITurnoServicio
    {
        private readonly ICrudRepositorio<TurnoDTO> _crudTurnoRepositorio;
        private readonly ICrudRepositorio<TramiteDTO> _crudTramiteRepositorio;
        private readonly ICrudRepositorio<EstadoTurnoDTO> _crudEstadoTurnoRepositorio;
        private readonly IMapper _mapper;
        private readonly ITurnoRepository _turnoRepository;

       public TurnoServicio(ICrudRepositorio<TurnoDTO> crudTurnoRepo, ICrudRepositorio<TramiteDTO> crudTramiteRepositorio, ICrudRepositorio<EstadoTurnoDTO> crudEstadoTurnoRepositorio, IMapper mapper, ITurnoRepository turnoRepo)
        {
            _crudTurnoRepositorio = crudTurnoRepo;
            _mapper = mapper;
            _turnoRepository = turnoRepo;
            _crudTramiteRepositorio = crudTramiteRepositorio;
            _crudEstadoTurnoRepositorio = crudEstadoTurnoRepositorio;
        }

        public async Task<TurnoDTO> AgregarTurno(Turno turno) // en fila servicio
        {

            var respModelo = await _crudTurnoRepositorio.Crear(_mapper.Map<TurnoDTO>(turno));

            if (respModelo==null)
                throw new TaskCanceledException("No se pudo agregar el turno");

            //var turnoCreado = await _crudTurnoRepositorio.Obtener(c => c.IdTurno == respModelo.IdTurno).FirstOrDefaultAsync();
            //if(turnoCreado==null)
            //    throw new TaskCanceledException("No se pudo crear el turno");

            return respModelo;
        }

        
        public async Task<Turno> ObtenerTurnoById(int idTurno)
        {
            try
            {
                var dbTurno = await _crudTurnoRepositorio.Obtener(c => c.IdTurno == idTurno).FirstOrDefaultAsync();

                if (dbTurno == null)
                {
                    throw new TaskCanceledException("No se encontraron resultados");
                }

                var dbEstadoTurno = await _crudEstadoTurnoRepositorio.Obtener(c => c.IdEstadoTurno == dbTurno.IdEstadoTurno).FirstOrDefaultAsync();
                var dbTramite = await _crudTramiteRepositorio.Obtener(c => c.IdTramite == dbTurno.IdTramite).FirstOrDefaultAsync();

                if(dbEstadoTurno != null && dbTramite!=null)
                {
                    dbTurno.EstadoTurno = dbEstadoTurno;
                    dbTurno.Tramite = dbTramite;
                }


                var turno = _mapper.Map<Turno>(dbTurno);

                return turno;

            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<IEnumerable<Turno>> ObtenerTurnos()
        {
            try
            {
                var dbTurno = await _crudTurnoRepositorio.Obtener().ToListAsync();
                if (dbTurno == null)
                {
                    throw new TaskCanceledException("No se encontraron resultados");
                }

                List<TurnoDTO> listaTurnos = new List<TurnoDTO>();
                foreach ( var turno in dbTurno)
                {
                    var dbEstadoTurno = await _crudEstadoTurnoRepositorio.Obtener(c => c.IdEstadoTurno == turno.IdEstadoTurno).FirstOrDefaultAsync();
                    var dbTramite = await _crudTramiteRepositorio.Obtener(c => c.IdTramite == turno.IdTramite).FirstOrDefaultAsync();


                    if (dbEstadoTurno != null && dbTramite != null)
                    {
                        turno.EstadoTurno = dbEstadoTurno;
                        turno.Tramite = dbTramite;
                    }
                    listaTurnos.Add(turno);
                }

                var ListaTurno = _mapper.Map<List<Turno>>(listaTurnos);

                return ListaTurno;

            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<List<Turno>> ObtenerTurnosPendientesAsync()
        {
            try
            {
                var response = await _turnoRepository.ObtenerTurnosPendientesAsync();

                if (response != null)
                {
                    List<TurnoDTO> listaTurnos = new List<TurnoDTO>();
                    foreach (var turno in response)
                    {
                        var dbEstadoTurno = await _crudEstadoTurnoRepositorio.Obtener(c => c.IdEstadoTurno == turno.IdEstadoTurno).FirstOrDefaultAsync();
                        var dbTramite = await _crudTramiteRepositorio.Obtener(c => c.IdTramite == turno.IdTramite).FirstOrDefaultAsync();

                        if (dbEstadoTurno != null && dbTramite != null)
                        {
                            turno.EstadoTurno = dbEstadoTurno;
                            turno.Tramite = dbTramite;
                        }
                        listaTurnos.Add(turno);
                    }

                    return _mapper.Map<List<Turno>>(response);
                }
                return null;
            }
            
            catch (Exception ex)
            {
                throw;
            }
        }
        public async Task<int> CantidadPersonasAdelanteAsync(string numeroTurno)
        {
            return await _turnoRepository.CantidadPersonasAdelanteAsync(numeroTurno);
        }

        public async Task<Turno> ObtenerProximoTurnoAsync()
        {
            var response = await _turnoRepository.ObtenerProximoTurnoAsync();
            if (response != null)
                {

                var dbEstadoTurno = await _crudEstadoTurnoRepositorio.Obtener(c => c.IdEstadoTurno == response.IdEstadoTurno).FirstOrDefaultAsync();
                var dbTramite = await _crudTramiteRepositorio.Obtener(c => c.IdTramite == response.IdTramite).FirstOrDefaultAsync();

                if (dbEstadoTurno != null && dbTramite != null)
                {
                    response.EstadoTurno = dbEstadoTurno;
                    response.Tramite = dbTramite;
                }

                return _mapper.Map<Turno>(response);
            }
            return null;

            
        }

    }
}
