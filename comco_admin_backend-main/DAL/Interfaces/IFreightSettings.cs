using DAL.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Interfaces
{
    public interface IFreightSettings
    {
        Task<FreightSettings> UpdateFreightSettings(double? generalmargin, double? custommagin);
        Task<FreightSettings> FetchFreightSettings();

    }
}
