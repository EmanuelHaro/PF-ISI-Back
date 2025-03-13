using InfoTrack.Infraestructura.Contrato;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using InfoTrack.Dominio.Models;

namespace InfoTrack.Infraestructura.Servicio
{

    public class CrudRepositorio<TModelo> : ICrudRepositorio<TModelo> where TModelo : class
    {
        private readonly DBInfotrackContext _dbContext;
        public CrudRepositorio(DBInfotrackContext dbContext)
        {
            _dbContext = dbContext;
        }

        public IQueryable<TModelo> Obtener(Expression<Func<TModelo, bool>>? filtro = null)
        {
            //Si filtro es nulo no aplico el filtro
            IQueryable<TModelo> consulta = (filtro == null) ? _dbContext.Set<TModelo>() : _dbContext.Set<TModelo>().Where(filtro);
            return consulta;
        }

        public async Task<TModelo> Crear(TModelo modelo)
        {
            try
            {
                _dbContext.Set<TModelo>().Add(modelo); //_dbcontext.Articulo.Add(articulo) si recibo Set<Articulo>()
                await _dbContext.SaveChangesAsync();



                return modelo;
            }
            catch
            {
                throw;
            }
        }

        public async Task<TModelo> Modificar(TModelo modelo)
        {
            try
            {
                _dbContext.Set<TModelo>().Update(modelo);
                await _dbContext.SaveChangesAsync();
                return modelo;
            }
            catch
            {
                throw;
            }
        }

        public async Task<bool> Eliminar(int idT)
        {
            try
            {
                var modelo = await _dbContext.Set<TModelo>().FindAsync(idT);
                if (modelo != null)
                {
                    _dbContext.Set<TModelo>().Remove(modelo);
                    await _dbContext.SaveChangesAsync();
                    return true;
                }
                return false;
            }
            catch
            {
                throw;
            }
        }
    }
}

      
