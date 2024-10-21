using AutoMapper;
using InfoTrack.Dominio.Models;

namespace InfoTrack.Utilities
{
    public class AutoMapperProfiles: Profile
    {
        public AutoMapperProfiles()
        {
            CreateMap<EstadoTurno, EstadoTurnoDTO>().ReverseMap();
            CreateMap<FilaVirtual, FilaVirtualDTO>().ReverseMap();
            CreateMap<Notificacion, NotificacionDTO>().ReverseMap();
            CreateMap<Tramite, TramiteDTO>().ReverseMap();
            CreateMap<Turno, TurnoDTO>().ReverseMap();
            CreateMap<Usuario, UsuarioDTO>().ReverseMap();
        }
    }
}
