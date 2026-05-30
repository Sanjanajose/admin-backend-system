using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DAL.Entities;
using DAL.Interfaces;

namespace LOGIC.SettingsLogic
{
    public class draftsLogic
    {
      private i_draft _drafts = new DAL.Functions.draftFuntions();
    public string CreateNew(draft obj, int userId)
    {
        try
        {
            if ( Convert.ToInt64(obj.id) > 0)
            {
                var get = _drafts.Update(obj);
                if (get.Id > 0)
                {

                        return "true";

                    }
                    else
                {
                    return "false";
                }

            }
            else
            {
                var result =  _drafts.Add(obj, userId);
                if (result.id > 0)
                {
                    return result.id+"";
                }
                else
                {
                    return "false";
                }

            }

        }
        catch (Exception error)
        {
                return "false";
            }
    }
 
    public async Task<List<draft>> GetAll(int userId)
    {
        List<draft> getlist = await _drafts.GetAll(userId);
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
    public draft getbyid(string id)
    {

        var get = _drafts.getbyid(id);

        return get;


    }
}
}
