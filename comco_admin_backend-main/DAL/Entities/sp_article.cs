using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Entities
{
    public class sp_article
    {

        public string sp_date { get; set; }
        public string sp_quantity { get; set; }
        public string sp_price { get; set; }
        public string sp_quantity_future { get; set; }


    }
}
