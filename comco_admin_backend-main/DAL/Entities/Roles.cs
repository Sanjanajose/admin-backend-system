using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class Roles
    {
        public int Id { get; set; }
        public string Name { get; set; }
        
        public ICollection<RolesAbilities>? RolesAbilities { get; set; }
    }
}
