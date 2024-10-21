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
        private readonly IGenericoRepositorio<TurnoDTO> _modeloRepositorio;
        private readonly IMapper _mapper;
        private readonly ITurnoRepository _turnoRepository;

       public TurnoServicio(IGenericoRepositorio<TurnoDTO> modelorepo, IMapper mapper, ITurnoRepository turnoRepo)
        {
            _modeloRepositorio = modelorepo;
            _mapper = mapper;
            _turnoRepository = turnoRepo;
        }

        public async Task<bool> AgregarTurno(double legajo,int tipoDeTramite)
        {

            var nuevoTurno = new Turno
            {
                NombreTurno = GenerarNumeroTurno(), // Generas el número según reglas
                Legajo = legajo,
                IdTramite = 1, //TODO
                HoraDePedido = DateTime.Now,
                IdEstadoTurno = 2, // TODO
                FechaTurno = DateTime.Now
            };

            var respModelo = await _modeloRepositorio.Crear(_mapper.Map<TurnoDTO>(nuevoTurno));

            if (!respModelo)
                throw new TaskCanceledException("No se pudo agregar el articulo");

            return respModelo;
        }

        public async Task<bool> CambiarEstadoDeTurno(string nombre, int estadoTurno) //usamos id del turno o nombre como "Atendido"?
        {
            try
            {
                var dbTurno = await _modeloRepositorio.Obtener(c => c.NombreTurno == nombre).FirstOrDefaultAsync();

                if (dbTurno == null)
                    throw new TaskCanceledException("No se encontro al turno");

                dbTurno.IdEstadoTurno = estadoTurno; //el id dice si es cancelado o atendido

                if(estadoTurno!=2) //si no es atendido, no se pone la hora de atencion (TODO: hacer con enum)
                {
                    dbTurno.HoraRealAtencion = DateTime.Now;
                }
                

                var respuesta = await _modeloRepositorio.Modificar(dbTurno);

                if (!respuesta)
                    throw new TaskCanceledException("No se pudo editar");
                return respuesta;

            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<Turno> ObtenerTurnoById(string nombre)
        {
            try
            {
                
                var dbTurno = await _modeloRepositorio.Obtener(c => c.NombreTurno == nombre).FirstOrDefaultAsync();


                if (dbTurno == null)
                {
                    throw new TaskCanceledException("No se encontraron resultados");
                }


                var dbEstadoTurno = await _turnoRepository.ObtenerNombreEstadoTurno(dbTurno.IdEstadoTurno);
                var dbTramite = await _turnoRepository.ObtenerNombreTramite(dbTurno.IdTramite);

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
                var dbTurno = await _modeloRepositorio.Obtener().ToListAsync();
                if (dbTurno == null)
                {
                    throw new TaskCanceledException("No se encontraron resultados");
                }

                List<TurnoDTO> listaTurnos = new List<TurnoDTO>();
                foreach ( var turno in dbTurno)
                {
                    var dbEstadoTurno = await _turnoRepository.ObtenerNombreEstadoTurno(turno.IdEstadoTurno);
                    var dbTramite = await _turnoRepository.ObtenerNombreTramite(turno.IdTramite);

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
                        var dbEstadoTurno = await _turnoRepository.ObtenerNombreEstadoTurno(turno.IdEstadoTurno);
                        var dbTramite = await _turnoRepository.ObtenerNombreTramite(turno.IdTramite);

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

                var dbEstadoTurno = await _turnoRepository.ObtenerNombreEstadoTurno(response.IdEstadoTurno);
                var dbTramite = await _turnoRepository.ObtenerNombreTramite(response.IdTramite);

                if (dbEstadoTurno != null && dbTramite != null)
                {
                    response.EstadoTurno = dbEstadoTurno;
                    response.Tramite = dbTramite;
                }

                return _mapper.Map<Turno>(response);
            }
            return null;

            
        }



        private string GenerarNumeroTurno()
        {
            // Lógica para generar el número de turno (e.g., D34)
            return $"D{new Random().Next(10, 100)}";
        }

    }
}
