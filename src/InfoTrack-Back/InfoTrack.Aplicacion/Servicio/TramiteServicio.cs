using AutoMapper;
using InfoTrack.Aplicacion.Contrato;
using InfoTrack.Dominio.Models;
using InfoTrack.Infraestructura.Contrato;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Aplicacion.Servicio
{
    public class TramiteServicio : ITramiteServicio
    {
        private readonly IGenericoRepositorio<TramiteDTO> _modeloRepositorio;
        private readonly IMapper _mapper;
        public TramiteServicio(IGenericoRepositorio<TramiteDTO> modeloRepo,IMapper mapper)
        {
            _modeloRepositorio = modeloRepo;
            _mapper = mapper;
        }

        public async Task<List<Tramite>> ListarTramites()
        {
            try
            {
                List<TramiteDTO> listaTramite = new List<TramiteDTO>();
                var listaDB = await _modeloRepositorio.Obtener().ToListAsync();

                foreach (var tramite in listaDB)
                {
                    listaTramite.Add(tramite);
                }

                List<Tramite> lista = _mapper.Map<List<Tramite>>(listaTramite);
                return lista;

            }
            catch (Exception ex)
            {
                throw;
            }
        }
    }
}
