namespace InfoTrack.Dominio.Models
{
    public class EstadoTurno
    {
        public IdEstadoTurno IdEstadoTurno { get; set; }
        public string Descripcion { get; set; } = string.Empty;

    }

    public enum IdEstadoTurno: int
    {
        Pendiente = 1,
        Atendiendo = 2,
        Atendido = 3,
        Cancelado = 4
    }
}
