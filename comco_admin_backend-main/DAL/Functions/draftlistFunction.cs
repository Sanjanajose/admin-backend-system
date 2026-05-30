using DAL.DataContext;
using DAL.Entities;
using DAL.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Functions
{
    public class draftlistFunction : i_draftlist
    {
        public async Task<draftlist> Add(draftlist obj)
        {
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                await context.draftl.AddAsync(obj);
                await context.SaveChangesAsync();
            }

            return obj;
        }



        public async Task<List<draftlist>> GetAll(string id)
        {
            List<draftlist> x = new List<draftlist>();
            var normalizedId = (id ?? string.Empty).Trim();
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                x = await context.draftl
                    .Where(s => (s.draftid ?? string.Empty).Trim() == normalizedId)
                    .ToListAsync();
            }

            return x;
        }

        public async Task<draftlist> Update(draftlist obj)
        {
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                var get = context.draftl.FirstOrDefault(x => x.id == Convert.ToInt64(obj.id));
                get = obj;
                context.draftl.Update(get);
                await context.SaveChangesAsync();
            }

            return obj;
        }


        public draftlist getbyid(string id)
        {
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                var getbyID = context.draftl.FirstOrDefault(x => x.id == Convert.ToInt64(id));

                return getbyID;
            }
        }
        public string Delete(string id)
        {
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                var getbyID = context.draftl.FirstOrDefault(x => x.id == Convert.ToInt64(id));
                if (getbyID != null)
                {
                    context.Remove(getbyID);
                    context.SaveChanges();

                    return "true";
                }
                else
                {
                    return "false";
                }
            }
        }
    }
}
