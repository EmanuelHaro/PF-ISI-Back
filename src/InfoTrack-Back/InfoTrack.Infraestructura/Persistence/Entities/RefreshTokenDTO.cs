using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InfoTrack.Infraestructura.Persistence.Entities;

public class RefreshTokenDTO
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int IdRefreshToken { get; set; }

    public int IdUsuario { get; set; }

    [MaxLength(128)]
    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }

    [MaxLength(256)]
    public string? RevocationReason { get; set; }

    [ForeignKey("IdUsuario")]
    public virtual UsuarioDTO? Usuario { get; set; }
}
