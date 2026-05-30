using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DAL.Entities;

namespace DAL.Interfaces
{
    public interface i_draft
    {
         draft Add(draft obj, int userId);
        Task<List<draft>> GetAll(int userId);

        string Delete(string id);
        draft getbyid(string id);
        Task<draft> Update(draft obj);
    }
}
