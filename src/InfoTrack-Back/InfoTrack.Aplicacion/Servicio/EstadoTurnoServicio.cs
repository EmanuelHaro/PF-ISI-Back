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
        private readonly IGenericoRepositorio<EstadoTurnoDTO> _modeloRepositorio;

        public EstadoTurnoServicio(IMapper mapper,IGenericoRepositorio<EstadoTurnoDTO> modeloRepositorio)
        {
            _mapper = mapper;
            _modeloRepositorio = modeloRepositorio;
        }

        public async Task<bool> AgregarEstadoTurno(EstadoTurno estadoTurno)
        {
            try
            {
                var dbEstadoTurno = _mapper.Map<EstadoTurnoDTO>(estadoTurno);


                var respModelo = await _modeloRepositorio.Crear(dbEstadoTurno);

                if (!respModelo)
                    throw new TaskCanceledException("No se pudo agregar el articulo");

                return respModelo;

            }
            catch (Exception ex)
            {
                throw;
            }


            //throw new NotImplementedException();
        }

        public async Task<bool> EliminarEstadoTurno(int idEstadoTurno)
        {
            try
            {
                var dbEstadoTurno = _modeloRepositorio.Obtener(p => p.IdEstadoTurno == idEstadoTurno); //devuelve un IQueryable
                var fromDbModelo = await dbEstadoTurno.FirstOrDefaultAsync(); // a revisar

                if (fromDbModelo != null)
                {
                    var respuesta = await _modeloRepositorio.Eliminar(fromDbModelo);
                    if (!respuesta)
                        throw new TaskCanceledException("No se pudo eliminar");
                    return respuesta;
                }
                else
                    throw new TaskCanceledException("No se encontraron resultados");

            }
            catch (Exception ex)
            {
                throw;
            }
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

        public async Task<bool> ModificarEstadoTurno(int idEstadoTurno, EstadoTurno EstadoTurno)
        {
            try
            {
                var dbEstadoTurno = await _modeloRepositorio.Obtener(c => c.IdEstadoTurno == idEstadoTurno).FirstOrDefaultAsync();

                if (dbEstadoTurno == null)
                    throw new TaskCanceledException("No se encontro al estado turno");

                // actualizo propiedades
                _mapper.Map(EstadoTurno, dbEstadoTurno);

                var respuesta = await _modeloRepositorio.Modificar(dbEstadoTurno);

                if (!respuesta)
                    throw new TaskCanceledException("No se pudo editar");
                return respuesta;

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
