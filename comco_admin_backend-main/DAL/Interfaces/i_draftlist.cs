using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DAL.Entities;

namespace DAL.Interfaces
{
    public  interface i_draftlist
    {
        Task<draftlist> Add(draftlist obj);
        Task<List<draftlist>> GetAll(string id);

        string Delete(string id);
        draftlist getbyid(string id);
        Task<draftlist> Update(draftlist obj);
    }
}
