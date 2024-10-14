using InfoTrack.Shared.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InfoTrack.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EstadoTurnoController : ControllerBase
    {
        private readonly DBInfotrackContext _context;

        public EstadoTurnoController(DBInfotrackContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<EstadoTurno>>> GetEstadoTurnos()
        {
            return await _context.EstadoTurnos.ToListAsync();
        }
    }
}
