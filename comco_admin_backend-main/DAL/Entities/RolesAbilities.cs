using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class RolesAbilities
    {
        public int Id { get; set; }
        public int RolesId { get; set; }
        [JsonIgnore]
        public Roles? Roles { get; set; }
        public int AbilitiesId { get; set; }
        public Abilities? Abilities{ get; set; }
    }
}
