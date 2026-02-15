using AutoMapper;
using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Infraestructura.Contrato;
using InfoTrack.Infraestructura.Servicio;
using InfoTrack.Services.Contrato;
using Microsoft.EntityFrameworkCore;
using InfoTrack.Utilities;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Aplicacion.Servicio
{
    public class FilaServicio: IFilaServicio
    {

        private readonly ICrudRepositorio<FilaVirtualDTO> _CrudFilaVirtualRepositorio;
        private readonly ICrudRepositorio<TramiteDTO> _CrudTramiteRepositorio;
        private readonly ICrudRepositorio<EstadoTurnoDTO> _CrudEstadoTurnoRepositorio;
        private readonly ICrudRepositorio<TurnoDTO> _crudTurnoRepositorio;
        private readonly IMapper _mapper;
        private readonly ITurnoRepository _turnoRepository;
        private readonly IFilaRepository _filaRepository;
        private readonly ITurnoServicio _turnoServicio;
        private readonly IWhatsAppServicio _whatsAppServicio;

        public FilaServicio(ICrudRepositorio<FilaVirtualDTO> filaVirtualRepo, IMapper mapper, ITurnoRepository turnoRepository, ITurnoServicio turnoServicio, ICrudRepositorio<TramiteDTO> tramiteRepositorio, ICrudRepositorio<EstadoTurnoDTO> crudEstadoTurnoRepositorio, ICrudRepositorio<TurnoDTO> crudTurnoRepositorio, IFilaRepository filaRepository, IWhatsAppServicio whatsAppServicio)
        {
            _CrudFilaVirtualRepositorio = filaVirtualRepo;
            _mapper = mapper;
            _turnoRepository = turnoRepository;
            _turnoServicio = turnoServicio;
            _CrudTramiteRepositorio = tramiteRepositorio;
            _CrudEstadoTurnoRepositorio = crudEstadoTurnoRepositorio;
            _crudTurnoRepositorio = crudTurnoRepositorio;
            _filaRepository = filaRepository;
            _whatsAppServicio = whatsAppServicio;
        }

        public async Task<Turno> AgregarTurnoAFila(double? legajo, int tipoDeTramite) 
        {
            try
            {
                var turnoConLegajoEnFila = await _filaRepository.ObtenerFilaPorLegajo(legajo);
                if(turnoConLegajoEnFila!=null)
                {
                    throw new TaskCanceledException("El legajo ya se encuentra en la fila, no se puede sacar 2 turnos");
                }


                var dbTramite = await _CrudTramiteRepositorio.Obtener(c => c.IdTramite == tipoDeTramite).FirstOrDefaultAsync();
                if(dbTramite==null)
                {
                    throw new TaskCanceledException("No se encontro el tramite");
                }

                var nuevoTurno = new Turno
                {
                    NombreTurno = GenerarNumeroTurno(), 
                    Legajo = legajo,
                    IdTramite = dbTramite.IdTramite,
                    IdEstadoTurno = (int)IdEstadoTurno.Pendiente, // estado: pendiente
                    FechaDeCreacion = SystemClock.UtcNow,
                    FechaUltimaModificacion = SystemClock.UtcNow
                };
               
                var turnoCreado = await _turnoServicio.AgregarTurno(nuevoTurno);
                

                if (turnoCreado==null)
                    throw new TaskCanceledException("No se pudo agregar el turno");

                var turnoEnFila = new FilaVirtual
                {
                    IdTurno = turnoCreado.IdTurno
                };

                var respAddFila = await _CrudFilaVirtualRepositorio.Crear(_mapper.Map<FilaVirtualDTO>(turnoEnFila));
                
                if (respAddFila==null)
                    throw new TaskCanceledException("No se pudo agregar el turno");

                

                return _mapper.Map<Turno>(turnoCreado);
            }
            catch (Exception)
            {

                throw;
            }
           
        }

        public async Task<bool> EliminarTurnoDeFila(int IdfilaVirtual)
        {
            try
            {
                var respEliminacionFila = await _CrudFilaVirtualRepositorio.Eliminar(IdfilaVirtual);
                if (!respEliminacionFila)
                    throw new TaskCanceledException("No se pudo eliminar la fila");
                return respEliminacionFila;
            }
            catch (Exception)
            {
                throw;
            }
        }

        public async Task<List<FilaVirtual>> ObtenerFila()
        {
            try
            {
                var dbFila = await _filaRepository.ObtenerFila();

                if (dbFila == null)
                {
                    throw new TaskCanceledException("No se encontraron resultados");
                }

                foreach(var fila in dbFila)
                {
                    var dbTurno = await _turnoServicio.ObtenerTurnoById(fila.IdTurno);
                    if(dbTurno!=null)
                    {
                        fila.Turno = _mapper.Map<TurnoDTO>(dbTurno);
                    }
                }

                var listaFila = _mapper.Map<List<FilaVirtual>>(dbFila);

                return listaFila;

            }
            catch (Exception ex)
            {
                throw;
            }
        }


        public async Task<Turno> AtenderTurno(int idTurno)
        {
            try
            {
                var filaEnAtencion = await _filaRepository.ObtenerFilaEnAtencion();
                if(filaEnAtencion!=null)
                {
                    throw new TaskCanceledException("Ya hay una fila en atencion");
                }

                var dbTurno = await _crudTurnoRepositorio.Obtener(c => c.IdTurno == idTurno).FirstOrDefaultAsync();

                if (dbTurno == null)
                    throw new TaskCanceledException("No se encontro al turno");

                dbTurno.IdEstadoTurno = (int)IdEstadoTurno.Atendiendo; //el id dice si es cancelado o atendido
                dbTurno.FechaUltimaModificacion = SystemClock.UtcNow;

                //var fila = await _CrudFilaVirtualRepositorio.Obtener(c => c.IdTurno == idTurno).FirstOrDefaultAsync();
                
                //if (fila == null)
                //    throw new TaskCanceledException("No se encontro la fila");

                //var eliminarFila = await _CrudFilaVirtualRepositorio.Eliminar(fila.IdFilaVirtual);
                //if(eliminarFila)
                //    throw new TaskCanceledException("No se pudo eliminar la fila");

                var respuesta = await _crudTurnoRepositorio.Modificar(dbTurno);

                if (respuesta == null)
                    throw new TaskCanceledException("No se pudo editar");

                // --- INICIO LÓGICA WHATSAPP ---
                // Verificamos si el turno tiene un teléfono registrado
                if (!string.IsNullOrEmpty(respuesta.Telefono))
                {
                    // Creamos un mensaje amigable. 
                    // Podés usar respuesta.Codigo o lo que identifique al turno en tu modelo.
                    string mensaje = $"¡Hola! Tu turno está siendo atendido. Por favor, acércate a la ventanilla correspondiente.";

                    // Llamamos al servicio (que por ahora es el Mock)
                    // No usamos await aquí para que la respuesta de la API sea instantánea 
                    // y el mensaje se envíe "en segundo plano".
                    _whatsAppServicio.EnviarNotificacionAsync(respuesta.Telefono, mensaje);
                }
                // --- FIN LÓGICA WHATSAPP ---


                return _mapper.Map<Turno>(respuesta);

            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<Turno> CancelarTurno(int idTurno)
        {
            try
            {
                var dbTurno = await _crudTurnoRepositorio.Obtener(c => c.IdTurno == idTurno).FirstOrDefaultAsync();

                if (dbTurno == null)
                    throw new TaskCanceledException("No se encontro al turno");

                dbTurno.IdEstadoTurno = (int)IdEstadoTurno.Cancelado; //el id dice si es cancelado o atendido
                dbTurno.FechaUltimaModificacion = SystemClock.UtcNow;

                var fila = await _CrudFilaVirtualRepositorio.Obtener(c => c.IdTurno == idTurno).FirstOrDefaultAsync();

                if (fila == null)
                    throw new TaskCanceledException("No se encontro la fila");

                var eliminarFila = await _CrudFilaVirtualRepositorio.Eliminar(fila.IdFilaVirtual);
                if (!eliminarFila)
                    throw new TaskCanceledException("No se pudo eliminar la fila");


                var respuesta = await _crudTurnoRepositorio.Modificar(dbTurno);

                if (respuesta == null)
                    throw new TaskCanceledException("No se pudo editar");
                return _mapper.Map<Turno>(respuesta);

            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<Turno> FinalizarAtencion()
        {
            try
            {
                var dbFilaEnAtencion = await _filaRepository.ObtenerFilaEnAtencion();

                if (dbFilaEnAtencion == null)
                    throw new TaskCanceledException("No se encontro fila en atencion");

                var dbTurno = dbFilaEnAtencion.Turno;

                dbTurno.IdEstadoTurno = (int)IdEstadoTurno.Atendido; //el id dice si es cancelado o atendido
                dbTurno.FechaUltimaModificacion = SystemClock.UtcNow;


                var eliminarFila = await _CrudFilaVirtualRepositorio.Eliminar(dbFilaEnAtencion.IdFilaVirtual);
                if (!eliminarFila)
                    throw new TaskCanceledException("No se pudo eliminar la fila");

                var respuesta = await _crudTurnoRepositorio.Modificar(dbTurno);

                if (respuesta == null)
                    throw new TaskCanceledException("No se pudo editar");


                return _mapper.Map<Turno>(respuesta);

            }
            catch (Exception ex)
            {
                throw;
            }

        }

        private string GenerarNumeroTurno()
        {
            var ultimoTurno = _turnoRepository.ObtenerUltimoTurnoDeHoy();
            if(ultimoTurno.Result == null)
            {
                return "A01";
            }

            var numero = ultimoTurno.Result.NombreTurno.Substring(1);
            var letra = ultimoTurno.Result.NombreTurno.Substring(0, 1);
            if(numero=="99")
            {
                return $"{(char)(letra[0] + 1)}01";
            }

            return $"{letra}{(int.Parse(numero) + 1).ToString("D2")}";
        }

        public async Task<int> CantidadPersonasAdelanteAsync(int idTurno)
        {
            return await _turnoRepository.CantidadPersonasAdelanteAsync(idTurno);
        }

        public async Task<int> ObtenerEstadoTurno(int idTurno)
        {
            return await _turnoRepository.ObtenerEstadoTurno(idTurno);
        }

        public async Task<bool> ActualizarTelefonoTurno(int idTurno, string? telefono)
        {
            // Buscamos el turno en la base de datos
            var turnoDb = await _crudTurnoRepositorio.Obtener(t => t.IdTurno == idTurno).FirstOrDefaultAsync();

            if (turnoDb == null) return false;

            // Actualizamos el campo Telefono (el que agregamos con el ALTER TABLE)
            var normalized = PhoneNormalizer.NormalizeForWhatsapp(telefono);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return false;
            }
            turnoDb.Telefono = normalized;

            // Guardamos los cambios usando tu repositorio genérico
            var resultado = await _crudTurnoRepositorio.Modificar(turnoDb);
            return resultado != null;
        }
    }
    
}
