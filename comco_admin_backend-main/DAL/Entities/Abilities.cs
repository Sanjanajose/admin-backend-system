
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class Abilities
    {
        public int Id { get; set; }
        public string Module { get; set; }
        
        public string Action { get; set; }

        [JsonIgnore]
        public ICollection<RolesAbilities>? RolesAbilities { get; set; }

    }
}
