using DAL.Entities;
using DAL.Interfaces;
using DAL.DataContext;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Functions
{
    public class FreightSettingsFunctions : IFreightSettings
    {
        private readonly DBContext dBContext;
        public FreightSettingsFunctions(DBContext context)
        {
            dBContext = context;
        }
        public async Task<FreightSettings> FetchFreightSettings()
        {
            try
            {
                var freightSettings = await dBContext.FreightSettings.FirstOrDefaultAsync();
                if (freightSettings is null)
                {
                    freightSettings = new FreightSettings { 
                        GeneralMargin = 0.1,
                        CustomMargin = 0,
                    };
                    dBContext.FreightSettings.Add(freightSettings);
                    await dBContext.SaveChangesAsync();
                }

                return freightSettings;
            }
            catch (Exception ex)
            {
                throw new Exception("Error fetching freight settings");
            }
        }

        public async Task<FreightSettings> UpdateFreightSettings(double? generalmargin, double? custommargin)
        {
            try
            {
                var freightSettings = await FetchFreightSettings();

                if (generalmargin.HasValue)
                    freightSettings.GeneralMargin = generalmargin.Value;
                if (custommargin.HasValue)
                    freightSettings.CustomMargin = custommargin.Value;

                dBContext.FreightSettings.Update(freightSettings);
                await dBContext.SaveChangesAsync();

                return freightSettings;
            }
            catch (Exception ex)
            {
                throw new Exception("Error updating freight settings");
            }
        }
    }
}
