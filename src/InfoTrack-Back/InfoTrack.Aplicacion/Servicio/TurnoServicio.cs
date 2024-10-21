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
                IdTramite = tipoDeTramite,
                HoraDePedido = DateTime.Now,
                IdEstadoTurno = 2, // Pendiente
            };

            var respModelo = await _modeloRepositorio.Crear(_mapper.Map<TurnoDTO>(nuevoTurno));

            if (!respModelo)
                throw new TaskCanceledException("No se pudo agregar el articulo");

            return respModelo;
        }

        public async Task<bool> CambiarEstadoDeTurno(string nombre, string estadoTurno) //usamos id del turno o nombre como "Atendido"?
        {
            try
            {
                var dbTurno = await _modeloRepositorio.Obtener(c => c.NombreTurno == nombre).FirstOrDefaultAsync();

                if (dbTurno == null)
                    throw new TaskCanceledException("No se encontro al turno");

                //if (dbTurno.EstadoTurno.Descripcion != null) //TODO: como controlar el estado del turno?
                //{
                //    dbTurno.EstadoTurno.Descripcion = dbTurno.EstadoTurno.IdEstadoTurno.ToString();
                //}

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

                var ListaTurno = _mapper.Map<List<Turno>>(dbTurno);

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
                return _mapper.Map<Turno>(response);
            }
            return null;

            
        }

        public async Task ActualizarEstadoTurnoAsync(int turnoId, string nuevoEstado)
        {
            try
            {
                //    var response = await _turnoRepository.ActualizarEstadoTurnoAsync(turnoId, nuevoEstado);
                //if (response != null)
                //    {
                //        return ;
                //    }
            }
            catch (Exception ex)
            {
                throw;
            }
            
        }

        private string GenerarNumeroTurno()
        {
            // Lógica para generar el número de turno (e.g., D34)
            return $"D{new Random().Next(10, 100)}";
        }

    }
}
