using DAL.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Interfaces
{

    public class CompanyWithRegistrationsDto
    {
        public Companies Company { get; set; }
        public List<registeration> Registrations { get; set; }
    }

    public class EmailWithLanguageDto
    {
        public string email { get; set; } = string.Empty;
        public string? language { get; set; }
    }

    public interface i_register
    {
        Task<registeration> Add(regDTO dto);
        Task<List<registeration>> GetAll();

        registeration Delete(string id);

        Companies DeleteCompany(string id);
        Companies getbyid(string id);
        Task<Companies> Update(CompanyUpdateDTO dto);
        string PublishAccount(string value, string id);
        string BlockAccount(string value, string id);

        Task<EmailLog> SendEmail(string email, string[] to, string subject, string value, string id, int userId, bool? withoutCC = false);

        Task<List<registeration>> GetCreatedToday();

        Task<registeration> RegLogin(string email, string password);

        Task<Companies> UpdateCompanyAttributesAsync(int companyId, string? mandant, string? priceGroup, int? addressId, string? lang, int? userId);

        Task<List<registeration>> GetCompanyRegisterations(int companyId, int userId);

        Task<registeration> AddCompanyAddress(regDTO reg);
        Task<registeration> UpdateCompanyAddress(regDTO reg);
        Task<List<CompanyWithRegistrationsDto>> GetAllCompanies();

        Task<string> GetUserType(int id);
        Task<List<EmailWithLanguageDto>> GetAllEmails();
        Task<bool> ResendOtp(int registerationId);
        Task<bool> VerifyOtp(int registerationId, string code);


        Task<bool> RequestResetPassword(string email);
        Task<bool> CheckResetPassword(string code, string email);
        Task<bool> ResetPassword(string code, string email, string password);

    }
}
