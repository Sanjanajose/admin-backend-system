using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class articleqtz
    {
        
        public string artikel { get; set; }
        public string date { get; set; }
        public string qty { get; set; }
        public string movement_type { get; set; }
        public string stock { get; set; }


    }
}
