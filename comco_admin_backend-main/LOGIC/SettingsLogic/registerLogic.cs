using DAL.Entities;
using DAL.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Win32;
using MimeKit;
using MimeKit.Text;
using Org.BouncyCastle.Asn1.Ocsp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LOGIC.SettingsLogic
{
    public class registerLogic
    {
        private readonly i_register _register;

        public registerLogic(i_register register)
        {
            _register = register;
        }
        public async Task<registeration> Add(regDTO dto)
        {
            try
            {
                var result = await _register.Add(dto);
                if (result != null)
                {
                    //return true;
                    return result;
                }
                else
                {
                    //return false;
                    throw new Exception("Company creation failed");
                }


            }
            catch (Exception error)
            {
                //return false;
                throw new Exception(error.Message);
            }
        }

        public async Task<Companies> Update(CompanyUpdateDTO dto)
        {
            try
            {
                if (dto.id > 0)
                {
                    var get = await _register.Update(dto);
                    if (get != null)
                    {
                        return get;
                    }
                    else
                    {
                        throw new Exception("Company update failed LLL");
                    }
                }
                else
                {
                    throw new Exception("User Id is null or invalid");
                }
            }
            catch (Exception error)
            {
                throw new Exception(error.Message);
            }
        }

        public async Task<List<registeration>> GetAll()
        {
            List<registeration> getlist = await _register.GetAll();
            return getlist;
        }

        public async Task<List<registeration>> GetCreatedToday()
        {
            List<registeration> getlist = await _register.GetCreatedToday();
            return getlist;
        }

        public async Task<Companies> UpdateCompanyAttributesAsync(int companyId, string? mandant, string? priceGroup, int? addressId, string? lang, int? userId)
        {
            return await _register.UpdateCompanyAttributesAsync(companyId, mandant, priceGroup, addressId, lang, userId);
        }

        public registeration Delete(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                try
                {
                    var get = _register.Delete(id);

                    return get;

                }
                catch (Exception error)
                {
                    throw new Exception("Error while deleting company " + error.Message);
                }
            }
            else
            {
                throw new Exception("User Id is null");

            }

        }

        public Companies DeleteCompany(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                try
                {
                    var get = _register.DeleteCompany(id);
                    return get;
                }
                catch (Exception error)
                {
                    throw new Exception("Error while deleting company " + error.Message);
                }
            }
            else
            {
                throw new Exception("User Id is null");
            }
        }

        public Companies getbyid(string id)
        {

            var get = _register.getbyid(id);

            return get;


        }

        public string PublishAccount(string value, string id)
        {

            var get = _register.PublishAccount(value, id);

            return get;


        }

        public string BlockAccount(string value, string id)
        {

            var get = _register.BlockAccount(value, id);

            return get;


        }

        public async Task<EmailLog> SendEmail(string email, string[] to, string subject, string value, string id, int userId)
        {

            try
            {
                return await _register.SendEmail(email, to, subject, value, id, userId);
            }
            catch (Exception dbEx)
            {
                Console.WriteLine($"Warning: Failed to log email to database: {dbEx.Message}");
                throw new Exception("Failed sendimg email");
            }
        }




        public class SendBulkEmailResponse         {
            public int total { get; set; }
            public int sentCount { get; set; }
            public int failedCount { get; set; }
            public List<string> sent { get; set; }
            public List<object> failed { get; set; }
        }

        public async Task<SendBulkEmailResponse> SendBulkEmail(string[] to, string value, string subject, CancellationToken ct, string email, string id, int userId)
        {
            var emails = to;
            var htmlBody = value;

            const string SMTP_HOST = "smtp-mail.outlook.com";
            const int SMTP_PORT = 587;
            const string SMTP_USER = "ecom@comco-epp.com";
            var smtpPass = "EHApwzs072025$";

            var sent = new List<string>();
            var failed = new List<object>();

            using var smtp = new SmtpClient { Timeout = 60_000 };

            async Task EnsureConnectedAsync()
            {
                if (!smtp.IsConnected)
                    await smtp.ConnectAsync(SMTP_HOST, SMTP_PORT, SecureSocketOptions.StartTls, ct);

                if (!smtp.IsAuthenticated)
                    await smtp.AuthenticateAsync(SMTP_USER, smtpPass, ct);
            }

            await EnsureConnectedAsync();

            foreach (var toEmail in emails)
            {
                try
                {
                    ct.ThrowIfCancellationRequested();

                    var message = new MimeMessage();
                    message.From.Add(new MailboxAddress(
                        "PLASTIX FACTORY - SUPPORT",
                        SMTP_USER
                    ));
                    message.To.Add(MailboxAddress.Parse(toEmail));
                    message.Cc.Add(MailboxAddress.Parse(SMTP_USER));
                    message.Subject = subject;

                    var builder = new BodyBuilder
                    {
                        HtmlBody = htmlBody,
                    };

                    message.Body = builder.ToMessageBody();

                    await EnsureConnectedAsync();
                    await smtp.SendAsync(message, ct);

                    sent.Add(toEmail);

                }
                catch (Exception ex)
                {
                    failed.Add(new { email = toEmail, error = ex.Message });

                    try { if (smtp.IsConnected) await smtp.DisconnectAsync(true, ct); } catch { }
                    continue;
                }
            }

            try { if (smtp.IsConnected) await smtp.DisconnectAsync(true, ct); } catch { }

            return new SendBulkEmailResponse
            {
                total = emails.Length,
                sentCount = sent.Count,
                failedCount = failed.Count,
                sent = sent,
                failed = failed
            };
        }
       
        public async Task<List<registeration>> GetCompanyRegisterations(int companyId, int userId)
        {
            List<registeration> getlist = await _register.GetCompanyRegisterations(companyId, userId);
            return getlist;
        }

        public async Task<registeration> AddCompanyAddress(regDTO reg)
        {
            registeration res = await _register.AddCompanyAddress(reg);
            return res;
        }

        public async Task<registeration> UpdateCompanyAddress(regDTO reg)
        {
            registeration res = await _register.UpdateCompanyAddress(reg);
            return res;
        }

        public async Task<List<CompanyWithRegistrationsDto>> GetAllCompanies()
        {
            List<CompanyWithRegistrationsDto> getlist = await _register.GetAllCompanies();
            return getlist;
        }

        public async Task<string> GetUserType(int id)
        {
            string userType = await _register.GetUserType(id);
            return userType;
        }

        public async Task<bool> VerifyOtp(int id, string code)
        {
            bool isValid = await _register.VerifyOtp(id, code);
            return isValid;
        }

        public async Task<bool> ResendOtp(int id)
        {
            bool newCode = await _register.ResendOtp(id);
            return newCode;
        }

        private async Task LogEmailAsync(MimeMessage? message, string status, string? errorMessage)
        {
            var logText = new StringBuilder();

            logText.AppendLine("----- Email Log -----");
            logText.AppendLine($"Timestamp: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
            logText.AppendLine($"Status: {status}");

            if (message != null)
            {
                logText.AppendLine($"From: {string.Join(",", message.From)}");
                logText.AppendLine($"To: {string.Join(",", message.To)}");
                logText.AppendLine($"Subject: {message.Subject}");
                logText.AppendLine($"Body: {message.TextBody ?? message.HtmlBody}");
            }

            if (!string.IsNullOrEmpty(errorMessage))
            {
                logText.AppendLine($"Error: {errorMessage}");
            }

            logText.AppendLine("------------------------\n");

            // Log to file
            var logPath = Path.Combine("\\Logs", "email_log.txt");
            await File.AppendAllTextAsync(logPath, logText.ToString());
        }

        public async Task<registeration> RegLogin(string email, string password)
        {
            var get = await _register.RegLogin(email, password);
            return get;
        }

        public async Task<List<EmailWithLanguageDto>> GetAllEmails()
        {
            var emails = await _register.GetAllEmails();
            return emails;
        }

        public async Task<bool> RequestResetPassword(string email)
        {
            var res = await _register.RequestResetPassword(email);
            return res;
        }

        public async Task<bool> CheckResetPassword(string code, string email)
        {
            var res = await _register.CheckResetPassword(code, email);
            return res;
        }

        public async Task<bool> ResetPassword(string code, string email, string password)
        {
            var res = await _register.ResetPassword(code, email, password);
            return res;
        }
    }
}

