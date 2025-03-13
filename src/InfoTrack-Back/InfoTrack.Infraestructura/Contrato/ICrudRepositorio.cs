using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Infraestructura.Contrato
{
    public interface ICrudRepositorio<TModelo> where TModelo : class
    {
        //Consultar: Seria como un select * from Usuario where Rol = 'Administrador'
        IQueryable<TModelo> Obtener(Expression<Func<TModelo, bool>>? filtro = null);

        Task<TModelo> Crear(TModelo modelo);

        Task<TModelo> Modificar(TModelo modelo);

        Task<bool> Eliminar(int idT);
    }
}
