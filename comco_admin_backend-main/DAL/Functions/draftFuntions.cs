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
    public class draftFuntions : i_draft
    {
        public  draft Add(draft obj, int userId)
        {
           

            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                 obj.registerationId = userId;
                 context.drafts.Add(obj);
                 context.SaveChanges();
            }

            return obj;

        }



        public async Task<List<draft>> GetAll(int userId)
        {
            List<draft> x = new List<draft>();
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                x = await context.drafts
                    .Where(s => s.registerationId == userId)
                    .OrderByDescending(s => s.id)
                    .ToListAsync();

            }
            return x;
        }

        public async Task<draft> Update(draft obj)
        {
        
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                var get = context.drafts.FirstOrDefault(x => x.id == Convert.ToInt64(obj.id));
              get = obj;
                context.drafts.Update(get);
                await context.SaveChangesAsync();
            }

            return obj;

        }


        public draft getbyid(string id)
        {


            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                var getbyID = context.drafts.FirstOrDefault(x => x.id == Convert.ToInt64(id));

                return getbyID;


            }
        }
        public string Delete(string id)
        {


            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                var getbyID = context.drafts.FirstOrDefault(x => x.id == Convert.ToInt64(id));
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
