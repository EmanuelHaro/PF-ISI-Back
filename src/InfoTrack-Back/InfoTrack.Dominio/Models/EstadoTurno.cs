namespace InfoTrack.Dominio.Models
{
    public class EstadoTurno
    {
        public IdEstadoTurno IdEstadoTurno { get; set; }
        public string Descripcion { get; set; }

    }

    public enum IdEstadoTurno: int
    {
        Pendiente = 1,
        Atendido = 2,
        Atendiendo = 3,
        Cancelado = 4
    }
}
