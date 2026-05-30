using DAL.Interfaces;
using DAL.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LOGIC.SettingsLogic
{
    public class FreightSettingsLogic
    {
        private readonly IFreightSettings freightSettings;

        public FreightSettingsLogic(IFreightSettings freightSettings)
        {
            this.freightSettings = freightSettings;
        }

        public async Task<FreightSettings> FetchFreightSettings()
        {
            var settings = await freightSettings.FetchFreightSettings();
            return settings;
        }

        public async Task<FreightSettings> UpdateFreightSettings(double? generalmargin, double? custommargin)
        {
            var updatedSettings = await freightSettings.UpdateFreightSettings(generalmargin, custommargin);
            return updatedSettings;
        }
    }
}
