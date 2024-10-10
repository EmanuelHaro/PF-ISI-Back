using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Internal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InfoTrack.Shared.Models
{
    public class DBInfotrackContext: DbContext
    {
        public DBInfotrackContext(DbContextOptions<DBInfotrackContext> Options): base(Options)
        {
                
        }
    }
}
