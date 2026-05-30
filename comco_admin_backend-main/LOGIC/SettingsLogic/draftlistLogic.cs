using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DAL.Entities;
using DAL.Interfaces;

namespace LOGIC.SettingsLogic
{
    public class draftlistLogic
    {
        private i_draftlist _drafts = new DAL.Functions.draftlistFunction();
        public async Task<Boolean> CreateNew(draftlist obj)
        {
            try
            {
                if (Convert.ToInt64(obj.id) > 0)
                {
                    var get = _drafts.Update(obj);
                    if (get.Id > 0)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }

                }
                else
                {
                    var result = await _drafts.Add(obj);
                    if (result.id > 0)
                    {
                        return true;
                    }
                    else
                    {
                        return false;
                    }

                }

            }
            catch (Exception error)
            {
                return false;
            }
        }

        public async Task<List<draftlist>> GetAll(string id)
        {
            List<draftlist> getlist = await _drafts.GetAll(id);
            return getlist;
        }

        public string Delete(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                var get = _drafts.Delete(id);

                return get;
            }
            else
            {
                return "";
            }

        }
        public draftlist getbyid(string id)
        {

            var get = _drafts.getbyid(id);

            return get;


        }
    }
}
