using DAL.DataContext;
using DAL.Entities;
using DAL.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MimeKit;
using MimeKit.Text;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.Json;
using System.Threading.Tasks;
using static System.Net.WebRequestMethods;

namespace DAL.Functions
{
    public class registerFunction : i_register
    {
        private readonly AppConfiguration _configuration;
        private readonly IPasswordService _passwordService;
        private readonly int adminId;
        public registerFunction(IPasswordService passwordService)
        {
            using var context = new DBContext(DBContext.ops.dboptions);
            var config = new AppConfiguration();

            adminId = context.adminusers
                    .Where(a => a.name == "ecom@comco-epp.com")
                    .Select(a => a.id)
                    .FirstOrDefault();
            _configuration = config;
            _passwordService = passwordService;

        }

        private readonly List<string> blockedDomains = new List<string>
        {
            // other comps
            "roechling.com",
            "gehr.de",
            "licharz.com",
            "ensingerplastics.com",
            "faigle.com",
            "zellmaterials.com",
            "centroplast.de",
            "mcgc.com",
            "bieglo.com",
            "castor-plastic.com",
            "orbilan.de",
            "manifatturacattaneo.it",
            "omniaplastica.it",

            // dummy domains
            "mailinator.com",
            "yopmail.com",
            "guerrillamail.com",
            "10minutemail.com",
            "tempmail.com",
            "temp-mail.org",
            "trashmail.com",
            "fakeinbox.com",
            "throwawaymail.com",
            "getnada.com",
            "dispostable.com",
            "maildrop.cc",
            "moakt.com",
            "emailondeck.com",
            "sharklasers.com",
            "spamgourmet.com",
            "mintemail.com",
            "incognitomail.com",
            "tempr.email",
            "mailinator.net",
            "mailinator.org",
            "yopmail.net",
            "yopmail.org",
            "guerrillamail.net",
            "guerrillamail.org",
            "tempmail.net",
            "tempmail.org",
            "pmdeal.com",
            "dealja.com",
            "promail1.com",
            "mail-temp.com",
            "tempinbox.com",
            "inboxkitten.com",
            "mailnesia.com"
        };

        public async Task<registeration> Add(regDTO dto)
        {
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                // Enforce unique email (case-insensitive)
                var normalizedEmail = dto.email.Trim().ToLowerInvariant();

                var emailParts = normalizedEmail.Split('@');
                if (emailParts.Length != 2)
                {
                    throw new Exception("Invalid email format");
                }

                var domain = emailParts[1];

                if (blockedDomains.Any(d => domain == d || domain.EndsWith("." + d)))
                {
                    throw new Exception("BLOCKED_DOMAIN");
                }


                bool emailExists = await context.reg
                    .AnyAsync(r => r.email.ToLower() == normalizedEmail);

                if (emailExists)
                    throw new Exception("A company with this email already exists.");

                bool isCompany = dto.usertype == "Company User";

                registeration newUser = new registeration
                {
                    purchasevolume = dto.purchasevolume,
                    productrequired = dto.productrequired,
                    materialpurchased = dto.materialpurchased,
                    orderrate = dto.orderrate,
                    frameworksagreement = dto.frameworksagreement,
                    industries = dto.industries,
                    keymanager = dto.keymanager,
                    country = dto.country,
                    vatno = dto.vatno,
                    firmanumber = dto.firmanumber,
                    companyname = dto.companyname,
                    companyaddress = dto.companyaddress,
                    postalcode = dto.postalcode,
                    Mandant = string.IsNullOrWhiteSpace(dto.Mandant) ? null : dto.Mandant.Trim().ToUpperInvariant(),
                    PriceGroup = string.IsNullOrWhiteSpace(dto.PriceGroup) ? null : dto.PriceGroup.Trim().ToUpperInvariant(),
                    firstname = dto.firstname,
                    lastname = dto.lastname,
                    contact = dto.contact,
                    alterantecontactno = dto.alterantecontactno,
                    email = normalizedEmail,
                    password = _passwordService.Hash(dto.password),
                    ispublished = false, // Assuming default value is false
                    isdisabled = true,
                    usertype = dto.usertype,
                    EmailStatusJson = "{}",
                    CreatedOn = DateTime.UtcNow,
                    LastUpdatedOn = DateTime.UtcNow,
                    vatverified = dto.vatverified,
                    FreeOfShipping = dto.FreeOfShipping,
                    CreatedBy = dto.userid,
                    Language = isCompany ? null : dto.Language
                };

                Companies newCompany = new Companies
                {
                    purchasevolume = dto.purchasevolume,
                    productrequired = dto.productrequired,
                    materialpurchased = dto.materialpurchased,
                    orderrate = dto.orderrate,
                    frameworksagreement = dto.frameworksagreement,
                    industries = dto.industries,
                    keymanager = dto.keymanager,
                    country = dto.country,
                    vatno = dto.vatno,
                    firmanumber = dto.firmanumber,
                    companyname = dto.companyname,
                    companyaddress = dto.companyaddress,
                    postalcode = dto.postalcode,
                    Mandant = string.IsNullOrWhiteSpace(dto.Mandant) ? null : dto.Mandant.Trim().ToUpperInvariant(),
                    PriceGroup = string.IsNullOrWhiteSpace(dto.PriceGroup) ? null : dto.PriceGroup.Trim().ToUpperInvariant(),
                    CreatedOn = DateTime.UtcNow,
                    LastUpdatedOn = DateTime.UtcNow,
                    vatverified = dto.vatverified,
                    CreatedBy = dto.userid,
                    Language = dto.Language
                };

                await using var tx = await context.Database.BeginTransactionAsync();
                try
                {
                    context.reg.Add(newUser);
                    await context.SaveChangesAsync();

                    if (isCompany)
                    {
                        newCompany.MainAddress = newUser.id;
                        context.Companies.Add(newCompany);
                        await context.SaveChangesAsync();

                        newUser.CompanyId = newCompany.id;
                        await context.SaveChangesAsync();
                    }

                    await tx.CommitAsync();
                }
                catch
                {
                    await tx.RollbackAsync();
                    throw new Exception("An error while adding a reg");
                }


                if (!isCompany)
                {
                    var (_, otp) = await GenerateOtpForUser(newUser.id);

                    var subject = newUser.Language == "de" ? $"Willkommen bei PLASTIX FACTORY - Ihr OTP lautet {otp}" : $"Welcome to PLASTIX FACTORY - Your OTP is {otp}";

                    SendEmail(emailType: "New Individual User - OTP Verification email",
                        to: new[] { newUser.email },
                        subject: subject,
                        value: GenerateOTPEmail(newUser, otp),
                        id: newUser.id.ToString(),
                        userId: adminId
                    );
                }
                else
                {

                    var subject = newUser.Language == "de" ? "Willkommen bei PLASTIX FACTORY" : "Welcome to PLASTIX FACTORY";
                    SendEmail(emailType: "New Company Account - Welcome E-Mail",
                        to: new[] { newUser.email },
                        subject,
                        value: GenerateRegisteredEmail(newUser),
                        id: newUser.id.ToString(),
                        userId: adminId
                    );

                    var notificationSubject = $"New registered account: {newUser.firstname} {newUser.lastname} - {newUser.email}";
                    SendEmail(emailType: "New User Notification",
                        to: new[] { "info@comco-epp.com" },
                        subject: notificationSubject,
                        value: GenerateNewUserNotificationEmail(newUser),
                        id: newUser.id.ToString(),
                        userId: adminId,
                        withoutCC: true
                    );
                }

                return newUser;
            }
        }


        public async Task<List<registeration>> GetAll()
        {
            using var context = new DBContext(DBContext.ops.dboptions);

            var regs = await context.reg
                .Where(r => r.usertype == "Individual User")
                .OrderByDescending(s => s.id)
                .Include(r => r.CreatedByUser)
                .Include(r => r.UpdatedByUser)
                .ToListAsync();

            var firmas = regs
                .Select(r => r.firmanumber)
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .Distinct()
                .ToList();

            var map = await GetRegPriceListGroupsBatch(firmas);

            foreach (var r in regs)
            {
                if (r.firmanumber != null && map.TryGetValue(r.firmanumber, out var pg))
                    r.PriceGroup = pg;
                else
                    r.PriceGroup = "Not Set";
            }

            return regs;
        }

        private async Task<Dictionary<string, string>> GetRegPriceListGroupsBatch(List<string> customers)
        {
            if (customers == null || customers.Count == 0)
                return new Dictionary<string, string>();

            const int chunkSize = 1000;

            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var connectionString = _configuration.externalconnectionstring;
            using var conn = new SqlConnection(connectionString);
            await conn.OpenAsync();

            for (int i = 0; i < customers.Count; i += chunkSize)
            {
                var chunk = customers.Skip(i).Take(chunkSize).ToList();

                var paramNames = chunk.Select((_, idx) => $"@c{idx}").ToArray();
                var sql = $@" SELECT [CUSTOMER], [CATEGORY] FROM [ANP_PL_CUSTOMERS] WHERE [CUSTOMER] IN ({string.Join(",", paramNames)})";

                using var cmd = new SqlCommand(sql, conn);

                for (int p = 0; p < chunk.Count; p++)
                    cmd.Parameters.Add(paramNames[p], SqlDbType.NVarChar).Value = chunk[p];

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var customer = reader["CUSTOMER"]?.ToString();
                    var category = reader["CATEGORY"]?.ToString();

                    if (!string.IsNullOrWhiteSpace(customer))
                        result[customer] = string.IsNullOrWhiteSpace(category) ? "Not Set" : category;
                }
                reader.Close();
            }

            return result;
        }


        public async Task<List<registeration>> GetCreatedToday()
        {
            List<registeration> categories = new List<registeration>();
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                var today = DateTime.Today;
                var tomorrow = today.AddDays(1);
                categories = await context.reg
                    .Where(r => r.CreatedOn >= today && r.CreatedOn < tomorrow)
                    .OrderByDescending(s => s.id)
                    .ToListAsync();

            }
            return categories;
        }

        public async Task<Companies> Update(CompanyUpdateDTO dto)
        {
            using var context = new DBContext(DBContext.ops.dboptions);

            var company = await context.Companies
                .FirstOrDefaultAsync(x => x.id == dto.id);

            if (company == null)
                throw new Exception("Company not found");

            company.purchasevolume = dto.purchasevolume;
            company.productrequired = dto.productrequired;
            company.materialpurchased = dto.materialpurchased;
            company.orderrate = dto.orderrate;
            company.frameworksagreement = dto.frameworksagreement;
            company.industries = dto.industries;
            company.keymanager = dto.keymanager;
            company.country = dto.country;
            company.vatno = dto.vatno;
            company.firmanumber = dto.firmanumber;
            company.companyname = dto.companyname;
            company.companyaddress = dto.companyaddress;
            company.postalcode = dto.postalcode;
            company.vatverified = dto.vatverified;
            company.LastUpdatedOn = DateTime.UtcNow;
            company.UpdatedBy = dto.UpdatedBy;
            company.Language = dto.Language;
            company.Mandant = dto.Mandant;

            await context.SaveChangesAsync();

            return company;
        }

        public async Task<Companies> UpdateCompanyAttributesAsync(
            int companyId,
            string? mandant,
            string? priceGroup,
            int? addressId,
            string? lang,
            int? userId
        )
        {
            Console.WriteLine($"Lang is: {lang}");
            using var context = new DBContext(DBContext.ops.dboptions);
            var company = await context.Companies.FirstOrDefaultAsync(x => x.id == companyId);
            if (company == null)
            {
                throw new Exception("Company not found");
            }

            if (!string.IsNullOrWhiteSpace(mandant))
            {
                company.Mandant = mandant.Trim().ToUpperInvariant();
            }

            if (!string.IsNullOrWhiteSpace(priceGroup))
            {
                company.PriceGroup = priceGroup.Trim().ToUpperInvariant();
            }

            if (addressId != null)
            {
                company.MainAddress = addressId;
            }

            if (!string.IsNullOrWhiteSpace(lang))
            {
                company.Language = lang;
            }

            if (userId != null)
            {
                company.UpdatedBy = userId;
            }

            company.LastUpdatedOn = DateTime.UtcNow;

            context.Companies.Update(company);
            await context.SaveChangesAsync();
            return company;
        }


        public Companies getbyid(string id)
        {


            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                var getbyID = context.Companies.FirstOrDefault(x => x.id == Convert.ToInt64(id));

                return getbyID;

            }
        }
        public registeration Delete(string id)
        {
            try
            {
                using var context = new DBContext(DBContext.ops.dboptions);

                var regId = Convert.ToInt64(id);

                var getbyID = context.reg.FirstOrDefault(x => x.id == regId);
                if (getbyID == null)
                    throw new Exception("No address found");

                var otpCodes = context.OTPCodes.Where(o => o.registerationId == regId);
                context.OTPCodes.RemoveRange(otpCodes);

                var paymentRequests = context.PaymentRequests.Where(p => p.registerationId == regId);
                context.PaymentRequests.RemoveRange(paymentRequests);

                context.reg.Remove(getbyID);
                context.SaveChanges();

                return getbyID;
            }
            catch (Exception ex)
            {
                throw new Exception(
                    $"Delete failed: {ex.Message} | Inner: {ex.InnerException?.Message}",
                    ex
                );
            }
        }

        public Companies DeleteCompany(string id)
        {
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                long companyId = Convert.ToInt64(id);

                var company = context.Companies.FirstOrDefault(x => x.id == companyId);
                if (company == null)
                    throw new Exception("No company found");

                // Break the circular reference first
                if (company.MainAddress != null)
                {
                    company.MainAddress = null;
                    context.SaveChanges();
                }

                var addresses = context.reg
                    .Where(r => r.CompanyId == company.id)
                    .ToList();

                if (addresses.Any())
                {
                    context.reg.RemoveRange(addresses);
                }

                context.Companies.Remove(company);
                context.SaveChanges();

                return company;
            }
        }

        public string PublishAccount(string value, string id)
        {

            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                try
                {
                    var get = context.reg.FirstOrDefault(x => x.id == Convert.ToInt64(id));
                    if (value == "no")
                    {
                        get.ispublished = false;
                    }
                    else
                    {
                        get.ispublished = true;
                    }

                    get.LastUpdatedOn = DateTime.UtcNow;


                    context.reg.Update(get);

                    var res = context.SaveChanges();
                    var check = res;

                }
                catch (Exception e)
                {

                }

            }

            return "true";

        }

        public string BlockAccount(string value, string id)
        {
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                try
                {
                    var get = context.reg.FirstOrDefault(x => x.id == Convert.ToInt64(id));

                    if (get!.isdisabled)
                    {
                        get.isdisabled = false;

                        var lang = "en";
                        lang = get.Language;
                        if (get.CompanyId != null) lang = get.Company?.Language;

                        var subject = lang == "de"
                            ? "PLASTIX FACTORY - Ihr Konto wurde erfolgreich verifiziert!"
                            : "PLASTIX FACTORY - Your account has been successfully verified!";


                        SendEmail(emailType: "Account Verified",
                            to: new[] { get.email },
                            subject: subject,
                            value: GeneratePublishedEmail(get),
                            id: get.id.ToString(),
                            userId: adminId
                        );
                    }
                    else
                    {
                        get.isdisabled = true;
                    }

                    get.LastUpdatedOn = DateTime.UtcNow;

                    context.reg.Update(get);

                    var res = context.SaveChanges();
                    var check = res;

                }
                catch (Exception e)
                {
                    throw new Exception("Error while updating account status");
                }

            }

            return "true";

        }

        public async Task<EmailLog> SendEmail(
            string emailType,
            string[] to,
            string subject,
            string value,
            string id,
            int userId,
            bool? withoutCC = false
        )
        {

            try
            {
                var emailObj = new MimeMessage();
                emailObj.From.Add(new MailboxAddress(
                    "PLASTIX FACTORY - SUPPORT",
                    "ecom@comco-epp.com"
                ));
                // Add all valid recipients
                foreach (var recipient in to.Distinct())
                {
                    if (MailboxAddress.TryParse(recipient, out var address))
                    {
                        emailObj.To.Add(address);
                    }
                }

                if (emailObj.To.Count == 0)
                {
                    throw new Exception("No valid email recipients found");
                }

                if (withoutCC != true) emailObj.Cc.Add(MailboxAddress.Parse("ecom@comco-epp.com"));

                emailObj.Subject = string.IsNullOrEmpty(subject) ? "No Subject" : subject;
                emailObj.Body = new TextPart(TextFormat.Html) { Text = value };

                using var smtp = new SmtpClient();
                await smtp.ConnectAsync("smtp-mail.outlook.com", 587, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync("ecom@comco-epp.com", "EHApwzs072025$"); // Replace with secure config/secret manager in production
                await smtp.SendAsync(emailObj);
                await smtp.DisconnectAsync(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                throw new Exception("Error while sending email: " + ex.Message);
            }


            await using var context = new DBContext(DBContext.ops.dboptions);

            var emailLog = new EmailLog
            {
                ToEmail = string.Join("; ", to),
                Subject = subject,
                Body = value,
                SentOn = DateTime.UtcNow,
                Status = "Pending",
                AdminUsersId = userId
            };

            try
            {
                // 1️⃣ Log initial attempt
                context.EmailLogs.Add(emailLog);
                await context.SaveChangesAsync();

                // 2️⃣ Update company email status
                if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(emailType))
                {
                    var company = await context.reg
                        .FirstOrDefaultAsync(c => c.id == Convert.ToInt32(id));

                    if (company != null)
                    {
                        Dictionary<string, bool> emailStatus =
                            string.IsNullOrWhiteSpace(company.EmailStatusJson)
                                ? new Dictionary<string, bool>()
                                : JsonSerializer.Deserialize<Dictionary<string, bool>>(company.EmailStatusJson)
                                  ?? new Dictionary<string, bool>();

                        emailStatus[emailType] = true;

                        company.EmailStatusJson = JsonSerializer.Serialize(emailStatus);
                        context.reg.Update(company);
                    }
                }

                // 3️⃣ Mark as sent
                emailLog.Status = "Sent";
                emailLog.SentOn = DateTime.UtcNow;

                context.EmailLogs.Update(emailLog);

                await context.SaveChangesAsync();

                return emailLog;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                emailLog.Status = "Failed";
                emailLog.ErrorMessage = ex.Message;
                emailLog.SentOn = DateTime.UtcNow;

                context.EmailLogs.Update(emailLog);
                await context.SaveChangesAsync();

                throw new Exception("Error while sending email: " + ex.Message);
            }
        }

        public async Task<registeration> RegLogin(string email, string password)
        {
            using var context = new DBContext(DBContext.ops.dboptions);

            var normalizedEmail = email.Trim().ToLowerInvariant();

            var user = await context.reg
                    .Include(u => u.Company)
                    .FirstOrDefaultAsync(u => u.email == normalizedEmail);

            if (user == null)
            {
                throw new Exception("User not found");
            }

            if (user.isdisabled)
            {
                if (user.usertype == "Individual User")
                {
                    try
                    {
                        await ResendOtp(user.id);
                        return user;
                    }
                    catch (Exception ex)
                    {
                        throw new Exception("Your account is disabled, please contact support for assistance");
                    }
                }

                throw new Exception("Your account is disabled");
            }

            if (!_passwordService.Verify(user.password, password))
                throw new Exception("Invalid credentials");

            if (user != null)
                return user;

            throw new Exception("Invalid credentials");
        }

        public async Task<List<registeration>> GetCompanyRegisterations(int companyId, int userId)
        {
            using var context = new DBContext(DBContext.ops.dboptions);

            var company = await context.Companies
                .FirstOrDefaultAsync(c => c.id == companyId);

            if (company != null && (company.MainAddress != userId))
            {
                throw new Exception("This registeration is not the company's main address");
            }

            var users = await context.reg
                .Where(r => r.CompanyId == companyId)
                .OrderBy(s => s.id)
                .ToListAsync();
            return users;
        }

        public async Task<registeration> AddCompanyAddress(regDTO reg)
        {
            using var context = new DBContext(DBContext.ops.dboptions);
            var company = await context.Companies
                .FirstOrDefaultAsync(c => c.id == reg.companyid);
            if (company == null)
                throw new Exception("Company not found");

            var mainAddress = await context.reg
                .FirstOrDefaultAsync(r => r.id == company.MainAddress);
            if (mainAddress == null)
                throw new Exception("Company main address not found");

            var normalizedEmail = reg.email.Trim().ToLowerInvariant();

            var emailParts = normalizedEmail.Split('@');
            if (emailParts.Length != 2)
            {
                throw new Exception("Invalid email format");
            }

            var domain = emailParts[1];

            if (blockedDomains.Any(d => domain == d || domain.EndsWith("." + d)))
            {
                throw new Exception("An error while registering new company");
            }

            var address = await context.reg
                .FirstOrDefaultAsync(r => r.email.ToLower() == normalizedEmail);
            if (address != null)
                throw new Exception("An address with this email already exists for the company");

            try
            {
                registeration newAddress = new registeration
                {
                    companyname = company.companyname,
                    companyaddress = company.companyaddress,
                    postalcode = company.postalcode,
                    country = company.country,
                    vatno = company.vatno,
                    firmanumber = company.firmanumber,
                    frameworksagreement = company.frameworksagreement,
                    industries = company.industries,
                    Mandant = company.Mandant,
                    PriceGroup = company.PriceGroup,
                    keymanager = company.keymanager,
                    materialpurchased = company.materialpurchased,
                    productrequired = company.productrequired,
                    purchasevolume = company.purchasevolume,
                    orderrate = company.orderrate,
                    firstname = reg.firstname,
                    lastname = reg.lastname,
                    contact = reg.contact,
                    alterantecontactno = reg.alterantecontactno,
                    email = normalizedEmail,
                    password = _passwordService.Hash(reg.password),
                    usertype = reg.usertype,
                    ispublished = false, // Assuming default value is false
                    isdisabled = mainAddress.isdisabled,
                    EmailStatusJson = "{}",
                    CreatedOn = DateTime.UtcNow,
                    LastUpdatedOn = DateTime.UtcNow,
                    vatverified = company.vatverified,
                    FreeOfShipping = reg.FreeOfShipping,
                    CompanyId = reg.companyid,
                    Language = company.Language
                };
                context.reg.Add(newAddress);
                await context.SaveChangesAsync();

                return newAddress;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                throw new Exception("Error while adding company address: " + ex.Message);
            }
        }

        public async Task<registeration> UpdateCompanyAddress(regDTO reg)
        {
            using var context = new DBContext(DBContext.ops.dboptions);

            Console.WriteLine($"{reg.usertype}");

            bool isCompanyUser = reg.usertype == "Company User";

            var company = await context.Companies
                .FirstOrDefaultAsync(c => c.id == reg.companyid);
            var existingAddress = await context.reg
                .FirstOrDefaultAsync(r => r.id == reg.id && r.CompanyId == reg.companyid);

            if (isCompanyUser)
            {
                if (company == null) throw new Exception("Company not found");
                if (existingAddress == null) throw new Exception("Company address not found");
            }

            var normalizedEmail = reg.email.Trim().ToLowerInvariant();
            var emailParts = normalizedEmail.Split('@');
            if (emailParts.Length != 2)
            {
                throw new Exception("Invalid email format");
            }
            var domain = emailParts[1];
            if (blockedDomains.Any(d => domain == d || domain.EndsWith("." + d)))
            {
                throw new Exception("An error while regestering new company");
            }

            var emailExists = await context.reg.AnyAsync(r => r.email.ToLower() == normalizedEmail
                   && r.id != reg.id);
            if (emailExists)
            {
                throw new Exception("Email already exists for another address");
            }

            try
            {
                if (isCompanyUser)
                {
                    existingAddress.companyname = company.companyname;
                    existingAddress.companyaddress = company.companyaddress;
                    existingAddress.postalcode = company.postalcode;
                    existingAddress.country = company.country;
                    existingAddress.vatno = company.vatno;
                    existingAddress.firmanumber = company.firmanumber;
                    existingAddress.frameworksagreement = company.frameworksagreement;
                    existingAddress.industries = company.industries;
                    existingAddress.Mandant = company.Mandant;
                    existingAddress.PriceGroup = company.PriceGroup;
                    existingAddress.keymanager = company.keymanager;
                    existingAddress.materialpurchased = company.materialpurchased;
                    existingAddress.productrequired = company.productrequired;
                    existingAddress.purchasevolume = company.purchasevolume;
                    existingAddress.orderrate = company.orderrate;
                    existingAddress.vatverified = company.vatverified;
                }
                else
                {
                    existingAddress.companyname = reg.companyname;
                    existingAddress.companyaddress = reg.companyaddress;
                    existingAddress.postalcode = reg.postalcode;
                    existingAddress.country = reg.country;
                    existingAddress.vatno = reg.vatno;
                    existingAddress.firmanumber = reg.firmanumber;
                    existingAddress.frameworksagreement = reg.frameworksagreement;
                    existingAddress.industries = reg.industries;
                    existingAddress.Mandant = reg.Mandant;
                    existingAddress.PriceGroup = reg.PriceGroup;
                    existingAddress.keymanager = reg.keymanager;
                    existingAddress.materialpurchased = reg.materialpurchased;
                    existingAddress.productrequired = reg.productrequired;
                    existingAddress.purchasevolume = reg.purchasevolume;
                    existingAddress.orderrate = reg.orderrate;
                    existingAddress.Language = reg.Language;
                    existingAddress.vatverified = reg.vatverified;
                }

                existingAddress.firstname = reg.firstname;
                existingAddress.lastname = reg.lastname;
                existingAddress.contact = reg.contact;
                existingAddress.alterantecontactno = reg.alterantecontactno;
                existingAddress.email = normalizedEmail;
                existingAddress.usertype = reg.usertype;
                existingAddress.FreeOfShipping = reg.FreeOfShipping;
                existingAddress.CompanyId = reg.companyid;
                existingAddress.LastUpdatedOn = DateTime.UtcNow;

                if (!string.IsNullOrWhiteSpace(reg.password))
                {
                    existingAddress.password = _passwordService.Hash(reg.password);
                }

                await context.SaveChangesAsync();

                return existingAddress;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                throw new Exception("Error while updating company address: " + ex.Message);
            }
        }

        public async Task<List<CompanyWithRegistrationsDto>> GetAllCompanies()
        {
            using var context = new DBContext(DBContext.ops.dboptions);
            var companies = await context.Companies
            .OrderByDescending(c => c.id)
            .Select(c => new CompanyWithRegistrationsDto
            {
                Company = c,
                Registrations = context.reg
                    .Where(r => r.CompanyId == c.id)
                    .ToList()

            })
            .ToListAsync();

            var firmas = companies
                .Select(r => r.Company.firmanumber)
                .Where(f => !string.IsNullOrWhiteSpace(f))
                .Distinct()
                .ToList();

            var map = await GetRegPriceListGroupsBatch(firmas);

            foreach (var r in companies)
            {
                if (r.Company.firmanumber != null && map.TryGetValue(r.Company.firmanumber, out var pg))
                    r.Company.PriceGroup = pg;
                else
                    r.Company.firmanumber = "Not Set";
            }

            return companies;
        }


        public async Task<List<EmailWithLanguageDto>> GetAllEmails()
        {
            using var context = new DBContext(DBContext.ops.dboptions);

            var emails = await context.reg
                .Where(r =>
                    !r.isdisabled &&
                    !string.IsNullOrWhiteSpace(r.email) &&
                    !r.email.ToLower().EndsWith("@comco-epp.com") &&
                    !r.email.ToLower().EndsWith("@comco-nylon.com"))
                .Select(r => new EmailWithLanguageDto
                {
                    email = r.email,
                    language = r.CompanyId != null ? r.Company.Language : r.Language
                })
                .ToListAsync();

            return emails;
        }

        public async Task<string> GetUserType(int id)
        {
            using var context = new DBContext(DBContext.ops.dboptions);
            var user = await context.reg
                .FirstOrDefaultAsync(r => r.id == id);

            return user == null ? throw new Exception("User not found") : user.usertype;
        }

        public async Task<bool> VerifyOtp(int registerationId, string code)
        {
            using var context = new DBContext(DBContext.ops.dboptions);
            var otpEntry = await context.OTPCodes
                .FirstOrDefaultAsync(o => o.registerationId == registerationId && o.code == code);
            if (otpEntry == null)
                return false;
            if (otpEntry.createdAt.AddMinutes(10) < DateTime.UtcNow)
            {
                context.OTPCodes.Remove(otpEntry);
                await context.SaveChangesAsync();
                return false;
            }

            context.OTPCodes.Remove(otpEntry);

            registeration user = await context.reg.FindAsync(registerationId);
            if (user == null)
                throw new Exception("User not found");

            user.isdisabled = false;


            var notificationSubject = $"New registered account: {user.firstname} {user.lastname} - {user.email}";
            SendEmail(emailType: "New User Notification",
                to: new[] { "info@comco-epp.com" },
                subject: notificationSubject,
                value: GenerateNewUserNotificationEmail(user),
                id: user.id.ToString(),
                userId: adminId,
                withoutCC: true
            );

            await context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ResendOtp(int registerationId)
        {
            try
            {
                var (user, otp) = await GenerateOtpForUser(registerationId);
                var subject = user.Language == "de" ? $"PLASTIX FACTORY - Ihr OTP lautet {otp}" : $"PLASTIX FACTORY - Your OTP is {otp}";
                SendEmail(emailType: "Resend OTP email",
                    to: new[] { user.email },
                    subject: subject,
                    value: GenerateOTPEmail(user, otp, true),
                    id: user.id.ToString(),
                    userId: adminId
                );

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                throw new Exception("Error while resending OTP: " + ex.Message);
            }
        }

        public async Task<bool> RequestResetPassword(string email)
        {
            try
            {
                using var context = new DBContext(DBContext.ops.dboptions);

                var normalizedEmail = email?.Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(normalizedEmail))
                    throw new Exception("Email is required");

                var user = await context.reg.FirstOrDefaultAsync(r => r.email.ToLower() == normalizedEmail);

                if (user == null) return true;

                var code = GenerateResetPasswordCode();

                context.ResetPassword.RemoveRange(
                    context.ResetPassword.Where(r => r.registerationId == user.id)
                );

                await context.ResetPassword.AddAsync(new ResetPassword
                {
                    code = code,
                    registerationId = user.id,
                    createdAt = DateTime.UtcNow
                });
                await context.SaveChangesAsync();

                var subject = user.Language == "de"
                    ? "PLASTIX FACTORY - Passwort zurücksetzen"
                    : "PLASTIX FACTORY - Reset your password";

                SendEmail(emailType: "Reset Password",
                    to: new[] { user.email },
                    subject: subject,
                    value: GenerateResetPasswordEmail(user, code),
                    id: user.id.ToString(),
                    userId: adminId
                );

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                throw new Exception("Error while requesting password reset: " + ex.Message);
            }
        }

        public async Task<bool> CheckResetPassword(string code, string email)
        {
            try
            {
                using var context = new DBContext(DBContext.ops.dboptions);

                var normalizedEmail = email?.Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(normalizedEmail) || string.IsNullOrEmpty(code))
                    return false;

                var cutoff = DateTime.UtcNow.AddMinutes(-30);
                return await context.ResetPassword.AnyAsync(r =>
                    r.code == code
                    && r.createdAt >= cutoff
                    && r.Registeration != null
                    && r.Registeration.email.ToLower() == normalizedEmail);
            }
            catch (Exception e)
            {
                throw new Exception(e.Message);
            }
        }

        public async Task<bool> ResetPassword(string code, string email, string password)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
                    throw new Exception("Password must be at least 8 characters.");

                using var context = new DBContext(DBContext.ops.dboptions);

                var normalizedEmail = email?.Trim().ToLowerInvariant();
                if (string.IsNullOrEmpty(normalizedEmail) || string.IsNullOrEmpty(code))
                    return false;

                var cutoff = DateTime.UtcNow.AddMinutes(-30);
                var resetEntry = await context.ResetPassword
                    .Include(r => r.Registeration)
                    .FirstOrDefaultAsync(r =>
                        r.code == code
                        && r.createdAt >= cutoff
                        && r.Registeration != null
                        && r.Registeration.email.ToLower() == normalizedEmail);

                if (resetEntry == null || resetEntry.Registeration == null)
                    return false;

                var user = resetEntry.Registeration;

                user.password = _passwordService.Hash(password);
                user.LastUpdatedOn = DateTime.UtcNow;

                context.ResetPassword.RemoveRange(
                    context.ResetPassword.Where(r => r.registerationId == user.id)
                );

                await context.SaveChangesAsync();
                return true;
            }
            catch (Exception e)
            {
                throw new Exception(e.Message);
            }
        }


        public async Task<(registeration user, string otp)> GenerateOtpForUser(int registerationId)
        {
            using var context = new DBContext(DBContext.ops.dboptions);

            var user = await context.reg.FirstOrDefaultAsync(r => r.id == registerationId);
            if (user == null)
                throw new Exception("User not found");

            string otp = GenerateOtp();

            context.OTPCodes.RemoveRange(
                context.OTPCodes.Where(o => o.registerationId == registerationId)
            );

            await context.OTPCodes.AddAsync(new OTPCodes
            {
                registerationId = registerationId,
                code = otp,
                createdAt = DateTime.UtcNow
            });
            await context.SaveChangesAsync();

            return (user, otp);
        }

        private static string GenerateOtp(int length = 6)
        {
            Random _random = new();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

            return new string(Enumerable.Repeat(chars, length)
                .Select(s => s[_random.Next(s.Length)])
                .ToArray());
        }

        private static string GenerateResetPasswordCode()
        {
            Random _random = new();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

            return new string(Enumerable.Repeat(chars, 24)
                .Select(s => s[_random.Next(s.Length)])
                .ToArray());
        }

        private static string GenerateOTPEmail(registeration user, string otp, bool isResend = false)
        {
            var templateLanguage = string.Equals(user.Language?.Trim(), "de", StringComparison.OrdinalIgnoreCase)
                ? "de"
                : "en";
            var otpVerificationImageUrl = $"https://api.plastixfactory.com/Images/EmailTemplates/OTPVerification/{templateLanguage}.jpg";
            var welcomeMessage = isResend ? "" : (templateLanguage == "de" ? "<br><br>Willkommen bei PLASTIX FACTORY!&nbsp;🎉" : "<br><br>Welcome to PLASTIX FACTORY!&nbsp;🎉");
            var greeting = templateLanguage == "de" ? "Hallo" : "Hello";
            var otpInstruction = templateLanguage == "de"
                ? "Um Ihre Aktion abzuschließen, geben Sie bitte diesen Einmal-Code (OTP) ein:"
                : "To complete your action, please enter this One-Time Password (OTP):";
            var validityMessage = templateLanguage == "de"
                ? "Dieser Code ist 10 Minuten gültig. Geben Sie ihn nicht weiter."
                : "This code is valid for 10 minutes. Don’t share it with anyone.";

            return $@"
            <!DOCTYPE html>
            <html lang=""{templateLanguage}"">
                <head>
                    <meta charset=""UTF-8"" />
                    <title>PLASTIX FACTORY</title>
                    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />

                    <!--[if mso]>
                    <style type=""text/css"">
                      .outlook-text16 {{ font-size:18px !important; }}
                      .outlook-text18 {{ font-size:20px !important; }}
                      .outlook-text14 {{ font-size:16px !important; }}
                      .outlook-text13 {{ font-size:15px !important; }}
                      .outlook-text11 {{ font-size:13px !important; }}
                    </style>
                    <![endif]-->
                </head>

                <body style=""margin:0;padding:0;font-family:Arial,sans-serif;background-color:#f4f7fa;color:#333333;"">

                    <table width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#f4f7fa;"">
                        <tr>
                            <td align=""center"">

                                <table width=""360"" cellpadding=""0"" cellspacing=""0""
                                    style=""background:#ffffff;border-radius:12px;box-shadow:0 4px 16px rgba(0,0,0,0.05);overflow:hidden;"">

                                    <tr>
                                        <td style=""padding: 0; margin: 0; line-height: 0; font-size: 0;"">
                                            <img alt=""Plastix Factory"" 
                                                 src=""{otpVerificationImageUrl}"" 
                                                 width=""590"" 
                                                 height=""371""
                                                 style=""display: block; width: 590px; height: 371px; border: 0; outline: none; text-decoration: none; -ms-interpolation-mode: bicubic;"" />
                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text16""
                                            style=""padding: 40px 30px; word-break: break-word; word-wrap: break-word; font-family: Arial, sans-serif; font-size: 16px; line-height: 24px;"">
                                            <table style=""margin-bottom:45px;"">
                                                <tr height=""10px"">
                                                    <td>{greeting} {user.firstname}!{welcomeMessage}<br><br></td>
                                                </tr>
                                                <tr>
                                                    <td>
                                                        <p class=""outlook-text16""
                                                            style=""font-size: 16px; line-height: 1.6; margin: 0; word-break: break-word; word-wrap: break-word;"">
                                                            {otpInstruction} 🔐
                                                        </p>
                                                    </td>
                                                </tr>
                                            </table>

                                            <div style=""text-align: center; padding-bottom: 40px;"">
                                                <table role=""presentation"" border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%""
                                                    style=""border-collapse: collapse;"">
                                                    <tr>
                                                        <td align=""center"">
                                                            <table role=""presentation"" border=""0"" cellpadding=""0"" cellspacing=""0""
                                                                style=""border-collapse: collapse; margin: auto;"">
                                                                <tr>
                                                                    <td align=""center"" style=""border-radius: 6px;"">
                                                                        <div
                                                                            style=""text-align: center; margin: 30px 20px; font-size: 40px; font-weight: bold; color: #1972b8;"">
                                                                            {otp}
                                                                        </div>
                                                                    </td>
                                                                </tr>
                                                            </table>
                                                        </td>
                                                    </tr>
                                                </table>
                                            </div>

                                            <p class=""outlook-text14""
                                                style=""font-size: 14px; color: #888888; text-align: center; margin-top: 40px;"">
                                                {validityMessage}
                                            </p>
                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text13"" style=""background-color: #f0f4f8; padding: 30px 20px; text-align: center; font-size: 13px; color: #4a4a4a; border-top: 1px solid #d9e2ec;"">
                                            <p class=""outlook-text"" style=""margin: 0 0 10px 0; font-weight: bold; font-size: 14px;"">🌍 Global Offices:</p>
                                            <p style=""margin: 4px 0 14px 0; line-height: 1.5;"">COMCO EPP Austria – COMCO Nylon Germany – COMCO EPP Middle East FZCO – COMCO EPP East Asia & PI Division</p>
                                            <p class=""outlook-text13"" style=""margin: 0 0 10px 0; font-weight: bold; font-size: 13px;"">🌐 Explore more about our global presence:</p>
                                            <p style=""margin: 10px 0;"">
                                                <a href=""https://www.plastixfactory.com"" style=""color: #1972b8; text-decoration: none;"">www.plastixfactory.com</a>
                                            </p>
                                            <p class=""outlook-text11"" style=""margin-top: 20px; font-size: 11px; color: #999;"">© {DateTime.Now.Year} PLASTIX FACTORY. All rights reserved.</p>
                                        </td>
                                    </tr>
                                </table>

                            </td>
                        </tr>
                    </table>

                </body>
            </html>";

        }

        private static string GenerateResetPasswordEmail(registeration user, string code)
        {
            string lang = user.Language ?? "en";
            if (user.CompanyId != null) lang = user.Company?.Language ?? "en";

            var templateLanguage = string.Equals(lang.Trim(), "de", StringComparison.OrdinalIgnoreCase)
                ? "de"
                : "en";

            var resetUrl = $"https://plastixfactory.com/reset-password?code={code}&email={user.email}";

            var intro = templateLanguage == "de"
                ? "Wir haben eine Anfrage zum Zurücksetzen Ihres <b>PLASTIX FACTORY</b>-Passworts erhalten."
                : "We received a request to reset your <b>PLASTIX FACTORY</b> account password.";
            var body = templateLanguage == "de"
                ? "Klicken Sie bitte unten, um Ihr Passwort zurücksetzen."
                : "Please click below to reset your password.";
            var btn = templateLanguage == "de" ? "Passwort zurücksetzen" : "Reset Password";

            var validityMessage = templateLanguage == "de"
                ? "Dieser Link ist 30 Minuten gültig. Wenn Sie diese Anfrage nicht gestellt haben, ignorieren Sie diese E-Mail bitte."
                : "This link is valid for 30 minutes. If you didn't request this, please ignore this email.";

            return $@"
            <!DOCTYPE html>
            <html lang=""{templateLanguage}"">
                <head>
                    <meta charset=""UTF-8"" />
                    <title>PLASTIX FACTORY</title>
                    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />

                    <!--[if mso]>
                    <style type=""text/css"">
                      .outlook-text16 {{ font-size:18px !important; }}
                      .outlook-text18 {{ font-size:20px !important; }}
                      .outlook-text14 {{ font-size:16px !important; }}
                      .outlook-text13 {{ font-size:15px !important; }}
                      .outlook-text11 {{ font-size:13px !important; }}
                    </style>
                    <![endif]-->
                </head>

                <body style=""margin:0;padding:0;font-family:Arial,sans-serif;background-color:#f4f7fa;color:#333333;"">

                    <table width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#f4f7fa;"">
                        <tr>
                            <td align=""center"">

                                <table width=""360"" cellpadding=""0"" cellspacing=""0""
                                    style=""background:#ffffff;border-radius:12px;box-shadow:0 4px 16px rgba(0,0,0,0.05);overflow:hidden;"">

                                    <tr>
                                        <td style=""padding: 0; margin: 0; line-height: 0; font-size: 0;"">
                                            <img alt=""Plastix Factory"" 
                                                 src=""https://admin.plastixfactory.com/assets/images/onboarding-bg.jpg"" 
                                                 width=""590"" 
                                                 height=""371""
                                                 style=""display: block; width: 590px; height: 371px; border: 0; outline: none; text-decoration: none; -ms-interpolation-mode: bicubic;"" />
                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text16""
                                            style=""padding: 40px 30px; word-break: break-word; word-wrap: break-word; font-family: Arial, sans-serif; font-size: 16px; line-height: 24px;"">
                                            <table style=""margin-bottom:30px;"">
                                                <tr height=""10px"">
                                                    <td>{intro} 🔐<br><br></td>
                                                </tr>
                                                <tr>
                                                    <td>
                                                        <p class=""outlook-text16""
                                                            style=""font-size: 16px; line-height: 1.6; margin: 0; word-break: break-word; word-wrap: break-word;"">
                                                            {body} 
                                                        </p>
                                                    </td>
                                                </tr>
                                            </table>

                                            <div style=""text-align: center; padding-bottom: 30px;"">
                                                <table role=""presentation"" border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%""
                                                    style=""border-collapse: collapse;"">
                                                    <tr>
                                                        <td align=""center"">
                                                            <table role=""presentation"" border=""0"" cellpadding=""0"" cellspacing=""0""
                                                                style=""border-collapse: collapse; margin: auto;"">
                                                                <tr>
                                                                    <td bgcolor=""#2760b1"" align=""center"" style=""border-radius: 6px;"">
                                                                        <a href=""{resetUrl}"" target=""_blank"" style=""display: inline-block; font-size: 16px; font-family: Arial, sans-serif; color: #ffffff; text-decoration: none; padding: 12px 24px; border-radius: 6px; border: 1px solid #2760b1; font-weight: bold;"">
                                                                            {btn}
                                                                        </a>
                                                                    </td>
                                                                </tr>
                                                            </table>
                                                        </td>
                                                    </tr>
                                                </table>
                                            </div>

                                            <p class=""outlook-text14""
                                                style=""font-size: 14px; color: #888888; text-align: center; margin-top: 20px;"">
                                                {validityMessage}
                                            </p>
                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text13"" style=""background-color: #f0f4f8; padding: 30px 20px; text-align: center; font-size: 13px; color: #4a4a4a; border-top: 1px solid #d9e2ec;"">
                                            <p class=""outlook-text"" style=""margin: 0 0 10px 0; font-weight: bold; font-size: 14px;"">🌍 Global Offices:</p>
                                            <p style=""margin: 4px 0 14px 0; line-height: 1.5;"">COMCO EPP Austria – COMCO Nylon Germany – COMCO EPP Middle East FZCO – COMCO EPP East Asia & PI Division</p>
                                            <p class=""outlook-text13"" style=""margin: 0 0 10px 0; font-weight: bold; font-size: 13px;"">🌐 Explore more about our global presence:</p>
                                            <p style=""margin: 10px 0;"">
                                                <a href=""https://www.plastixfactory.com"" style=""color: #1972b8; text-decoration: none;"">www.plastixfactory.com</a>
                                            </p>
                                            <p class=""outlook-text11"" style=""margin-top: 20px; font-size: 11px; color: #999;"">© {DateTime.Now.Year} PLASTIX FACTORY. All rights reserved.</p>
                                        </td>
                                    </tr>
                                </table>

                            </td>
                        </tr>
                    </table>

                </body>
            </html>";
        }

        private static string GetCountryWithFlag(string? countryCode)
        {
            if (string.IsNullOrWhiteSpace(countryCode))
                return "-";

            var code = countryCode.Trim().ToUpperInvariant();

            var countries = new Dictionary<string, string>
            {
                { "AD", "Andorra" },
                { "AT", "Austria" },
                { "BA", "Bosnia and Herzegovina" },
                { "BE", "Belgium" },
                { "BG", "Bulgaria" },
                { "CH", "Switzerland" },
                { "CZ", "Czech Republic" },
                { "DE", "Germany" },
                { "DK", "Denmark" },
                { "EE", "Estonia" },
                { "ES", "Spain" },
                { "FI", "Finland" },
                { "FR", "France" },
                { "GB", "United Kingdom" },
                { "GR", "Greece" },
                { "HR", "Croatia" },
                { "HU", "Hungary" },
                { "IE", "Ireland" },
                { "IT", "Italy" },
                { "LT", "Lithuania" },
                { "LU", "Luxembourg" },
                { "LV", "Latvia" },
                { "MK", "North Macedonia" },
                { "NL", "Netherlands" },
                { "NO", "Norway" },
                { "PL", "Poland" },
                { "PT", "Portugal" },
                { "RO", "Romania" },
                { "RS", "Serbia" },
                { "SE", "Sweden" },
                { "SI", "Slovenia" },
                { "SK", "Slovakia" },
                { "UA", "Ukraine" }
            };

            if (!countries.TryGetValue(code, out var countryName))
                return System.Net.WebUtility.HtmlEncode(code);

            var lowerCode = code.ToLowerInvariant();

            return $@"
                <span style=""display:inline-flex;align-items:center;gap:6px;"">
                    <img src=""https://flagcdn.com/{lowerCode}.svg""
                         width=""24""
                         alt=""{System.Net.WebUtility.HtmlEncode(countryName)}""
                         style=""vertical-align:middle;border:0;"" />
                    <span style=""margin-left: 6px;"">{System.Net.WebUtility.HtmlEncode(countryName)}</span>
                </span>";
        }

        private static string GeneratePublishedEmail(registeration user)
        {
            string lang = user.Language ?? "en";
            if (user.CompanyId != null) lang = user.Company?.Language ?? "en";

            var templateLanguage = string.Equals(lang.Trim(), "de", StringComparison.OrdinalIgnoreCase)
               ? "de"
               : "en";

            var welcome = templateLanguage == "de"
                ? "Vielen Dank für Ihre Registrierung bei <b>PLASTIX FACTORY!</b> 👋"
                : "Thank you for registering with <b>PLASTIX FACTORY!</b> 👋";

            var body = templateLanguage == "de"
                ? "Ihr Konto wurde erfolgreich verifiziert. Sie können sich jetzt einloggen und unsere Produkte entdecken."
                : "Your account has been successfully verified. You can now log in and begin exploring our engineering plastics.";

            var btn = templateLanguage == "de"
                ? "Jetzt einloggen"
                : "Login Now";

            return $@"
            <!DOCTYPE html>
            <html lang=""{templateLanguage}"">
                <head>
                    <meta charset=""UTF-8"" />
                    <title>PLASTIX FACTORY</title>
                    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />

                    <!--[if mso]>
                    <style type=""text/css"">
                      .outlook-text16 {{ font-size:18px !important; }}
                      .outlook-text18 {{ font-size:20px !important; }}
                      .outlook-text14 {{ font-size:16px !important; }}
                      .outlook-text13 {{ font-size:15px !important; }}
                      .outlook-text11 {{ font-size:13px !important; }}
                    </style>
                    <![endif]-->
                </head>

                <body style=""margin:0;padding:0;font-family:Arial,sans-serif;background-color:#f4f7fa;color:#333333;"">

                    <table width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#f4f7fa;"">
                        <tr>
                            <td align=""center"">

                                <table width=""360"" cellpadding=""0"" cellspacing=""0""
                                    style=""background:#ffffff;border-radius:12px;box-shadow:0 4px 16px rgba(0,0,0,0.05);overflow:hidden;"">

                                    <tr>
                                        <td style=""padding: 0; margin: 0; line-height: 0; font-size: 0;"">
                                            <img alt=""Plastix Factory"" 
                                                 src=""https://admin.plastixfactory.com/assets/images/onboarding-bg.jpg"" 
                                                 width=""590"" 
                                                 height=""371""
                                                 style=""display: block; width: 590px; height: 371px; border: 0; outline: none; text-decoration: none; -ms-interpolation-mode: bicubic;"" />
                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text16""
                                            style=""padding: 40px 30px; word-break: break-word; word-wrap: break-word; font-family: Arial, sans-serif; font-size: 16px; line-height: 24px;"">
                                            <table style=""margin-bottom:45px;"">
                                                <tr height=""10px"">
                                                    <td>{welcome}<br><br></td>
                                                </tr>
                                                <tr>
                                                    <td>
                                                        <p class=""outlook-text16""
                                                            style=""font-size: 16px; line-height: 1.6; margin: 0; word-break: break-word; word-wrap: break-word;"">
                                                            {body}
                                                        </p>
                                                    </td>
                                                </tr>
                                            </table>

                                            <div style=""text-align: center; padding-bottom: 40px;"">
                                                <table role=""presentation"" border=""0"" cellpadding=""0"" cellspacing=""0"" width=""100%""
                                                    style=""border-collapse: collapse;"">
                                                    <tr>
                                                        <td align=""center"">
                                                            <table role=""presentation"" border=""0"" cellpadding=""0"" cellspacing=""0""
                                                                style=""border-collapse: collapse; margin: auto;"">
                                                                <tr>
                                                                    <td bgcolor=""#2760b1"" align=""center"" style=""border-radius: 6px;"">
                                                                        <a href=""https://plastixfactory.com/login"" target=""_blank"" style=""display: inline-block; font-size: 16px; font-family: Arial, sans-serif; color: #ffffff; text-decoration: none; padding: 12px 24px; border-radius: 6px; border: 1px solid #2760b1; font-weight: bold;"">
                                                                            {btn}
                                                                        </a>
                                                                    </td>
                                                                </tr>
                                                            </table>
                                                        </td>
                                                    </tr>
                                                </table>
                                            </div>
                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text13"" style=""background-color: #f0f4f8; padding: 30px 20px; text-align: center; font-size: 13px; color: #4a4a4a; border-top: 1px solid #d9e2ec;"">
                                            <p class=""outlook-text"" style=""margin: 0 0 10px 0; font-weight: bold; font-size: 14px;"">🌍 Global Offices:</p>
                                            <p style=""margin: 4px 0 14px 0; line-height: 1.5;"">COMCO EPP Austria – COMCO Nylon Germany – COMCO EPP Middle East FZCO – COMCO EPP East Asia & PI Division</p>
                                            <p class=""outlook-text13"" style=""margin: 0 0 10px 0; font-weight: bold; font-size: 13px;"">🌐 Explore more about our global presence:</p>
                                            <p style=""margin: 10px 0;"">
                                                <a href=""https://www.plastixfactory.com"" style=""color: #1972b8; text-decoration: none;"">www.plastixfactory.com</a>
                                            </p>
                                            <p class=""outlook-text11"" style=""margin-top: 20px; font-size: 11px; color: #999;"">© {DateTime.Now.Year} PLASTIX FACTORY. All rights reserved.</p>
                                        </td>
                                    </tr>
                                </table>

                            </td>
                        </tr>
                    </table>

                </body>
            </html>";
        }

        private static string GenerateRegisteredEmail(registeration user)
        {
            string lang = user.Language ?? "en";
            if (user.CompanyId != null) lang = user.Company?.Language ?? "en";

            var templateLanguage = string.Equals(lang.Trim(), "de", StringComparison.OrdinalIgnoreCase)
               ? "de"
               : "en";

            var welcome = templateLanguage == "de"
                ? "Vielen Dank für Ihre Registrierung bei <b>PLASTIX FACTORY!</b> 👋"
                : "Thank you for registering with <b>PLASTIX FACTORY!</b> 👋";

            var body = templateLanguage == "de"
                ? "Ihre Anmeldung wurde erfolgreich übermittelt und wird derzeit von unserem Team geprüft."
                : "Your application has been successfully submitted and is currently under review by our team.";

            var body2 = templateLanguage == "de"
                ? "Nach erfolgreicher Prüfung erhalten Sie Ihren persönlichen Kontozugang."
                : "Once approved, you will receive your personal account access.";

            var body3 = templateLanguage == "de"
                ? "Bitte beachten Sie, dass dieser Prozess bis zu 24 Stunden dauern kann und ausschließlich während unserer Geschäftszeiten (Montag bis Freitag) erfolgt."
                : "Please note that this process may take up to 24 hours and is handled during our business hours (Monday to Friday) only.";

            var body4 = templateLanguage == "de"
                ? "Vielen Dank für Ihr Verständnis."
                : "Thank you for your understanding.";

            return $@"
            <!DOCTYPE html>
            <html lang=""{templateLanguage}"">
                <head>
                    <meta charset=""UTF-8"" />
                    <title>PLASTIX FACTORY</title>
                    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />

                    <!--[if mso]>
                    <style type=""text/css"">
                      .outlook-text16 {{ font-size:18px !important; }}
                      .outlook-text18 {{ font-size:20px !important; }}
                      .outlook-text14 {{ font-size:16px !important; }}
                      .outlook-text13 {{ font-size:15px !important; }}
                      .outlook-text11 {{ font-size:13px !important; }}
                    </style>
                    <![endif]-->
                </head>

                <body style=""margin:0;padding:0;font-family:Arial,sans-serif;background-color:#f4f7fa;color:#333333;"">

                    <table width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#f4f7fa;"">
                        <tr>
                            <td align=""center"">

                                <table width=""360"" cellpadding=""0"" cellspacing=""0""
                                    style=""background:#ffffff;border-radius:12px;box-shadow:0 4px 16px rgba(0,0,0,0.05);overflow:hidden;"">

                                    <tr>
                                        <td style=""padding: 0; margin: 0; line-height: 0; font-size: 0;"">
                                            <img alt=""Plastix Factory"" 
                                                 src=""https://admin.plastixfactory.com/assets/images/onboarding-bg.jpg"" 
                                                 width=""590"" 
                                                 height=""371""
                                                 style=""display: block; width: 590px; height: 371px; border: 0; outline: none; text-decoration: none; -ms-interpolation-mode: bicubic;"" />
                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text16""
                                            style=""padding: 40px 30px; word-break: break-word; word-wrap: break-word; font-family: Arial, sans-serif; font-size: 16px; line-height: 24px;"">
                                            <table style=""margin-bottom:45px;"">
                                                <tr height=""10px"">
                                                    <td>{welcome}<br><br></td>
                                                </tr>
                                                <tr>
                                                    <td>
                                                        <p class=""outlook-text16""
                                                            style=""font-size: 16px; line-height: 1.6; margin: 0; word-break: break-word; word-wrap: break-word;"">
                                                            {body}
                                                        </p>
                                                    </td>
                                                </tr>
                                                <tr>
                                                    <td>
                                                        <p class=""outlook-text16""
                                                            style=""font-size: 16px; line-height: 1.6; margin: 0; word-break: break-word; word-wrap: break-word;"">
                                                            {body2}
                                                        </p>
                                                    </td>
                                                </tr>
                                                <tr>
                                                    <td>
                                                        <p class=""outlook-text16""
                                                            style=""font-size: 16px; line-height: 1.6; margin: 0; word-break: break-word; word-wrap: break-word;"">
                                                            {body3}
                                                        </p>
                                                    </td>
                                                </tr>
                                                <tr height=""10px"">
                                                    <td></td>
                                                </tr>
                                                <tr>
                                                    <td>
                                                        <p class=""outlook-text16""
                                                            style=""font-size: 16px; line-height: 1.6; margin: 0; word-break: break-word; word-wrap: break-word;"">
                                                            {body4}
                                                        </p>
                                                    </td>
                                                </tr>
                                            </table>

                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text13"" style=""background-color: #f0f4f8; padding: 30px 20px; text-align: center; font-size: 13px; color: #4a4a4a; border-top: 1px solid #d9e2ec;"">
                                            <p class=""outlook-text"" style=""margin: 0 0 10px 0; font-weight: bold; font-size: 14px;"">🌍 Global Offices:</p>
                                            <p style=""margin: 4px 0 14px 0; line-height: 1.5;"">COMCO EPP Austria – COMCO Nylon Germany – COMCO EPP Middle East FZCO – COMCO EPP East Asia & PI Division</p>
                                            <p class=""outlook-text13"" style=""margin: 0 0 10px 0; font-weight: bold; font-size: 13px;"">🌐 Explore more about our global presence:</p>
                                            <p style=""margin: 10px 0;"">
                                                <a href=""https://www.plastixfactory.com"" style=""color: #1972b8; text-decoration: none;"">www.plastixfactory.com</a>
                                            </p>
                                            <p class=""outlook-text11"" style=""margin-top: 20px; font-size: 11px; color: #999;"">© {DateTime.Now.Year} PLASTIX FACTORY. All rights reserved.</p>
                                        </td>
                                    </tr>
                                </table>

                            </td>
                        </tr>
                    </table>

                </body>
            </html>";
        }

        private static string GenerateNewUserNotificationEmail(registeration user)
        {
            static string Safe(string? value)
            {
                return string.IsNullOrWhiteSpace(value)
                    ? "-"
                    : System.Net.WebUtility.HtmlEncode(value);
            }

            var fullName = Safe($"{user.firstname} {user.lastname}".Trim());

            var email = Safe(user.email);
            var phone = Safe(user.contact);
            var alternatePhone = Safe(user.alterantecontactno);

            var isCompanyAccount =
                user.CompanyId != null;

            var accountTypeLabel = isCompanyAccount ? "Company Account" : "Individual Account";

            var introMessage = isCompanyAccount
            ? @"A new user registration has been submitted and is waiting for review.
                Please check the registration details below and proceed with the approval process if applicable."
            : @"A new individual user has registered on PLASTIX FACTORY.
                Please find the user details below for your records.";

            var companyName = Safe(!string.IsNullOrWhiteSpace(user.Company?.companyname)
                ? user.Company.companyname
                : user.companyname);

            var firmanumber = Safe(!string.IsNullOrWhiteSpace(user.Company?.firmanumber)
                ? user.Company.firmanumber
                : user.firmanumber);

            var vatNo = Safe(!string.IsNullOrWhiteSpace(user.Company?.vatno)
                ? user.Company.vatno
                : user.vatno);

            var countryCode = !string.IsNullOrWhiteSpace(user.Company?.country)
                ? user.Company.country
                : user.country;

            var country = GetCountryWithFlag(countryCode);

            var companyAddress = Safe(!string.IsNullOrWhiteSpace(user.Company?.companyaddress)
                ? user.Company.companyaddress
                : user.companyaddress);

            var postalCode = Safe(!string.IsNullOrWhiteSpace(user.Company?.postalcode)
                ? user.Company.postalcode
                : user.postalcode);

            var registeredAt = user.CreatedOn.HasValue
                ? user.CreatedOn.Value.ToString("dd.MM.yyyy HH:mm")
                : DateTime.Now.ToString("dd.MM.yyyy HH:mm");

            var accountDetailsSection = isCompanyAccount
                ? $@"
                    <tr>
                        <td colspan=""2"" style=""padding:14px 16px;background-color:#eaf3fb;font-weight:bold;color:#1972b8;"">
                            Company Details
                        </td>
                    </tr>

                    <tr>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">Company Name</td>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{companyName}</td>
                    </tr>

                    <tr>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">VAT Number</td>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{vatNo}</td>
                    </tr>

                    <tr>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">Country</td>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{country}</td>
                    </tr>

                    <tr>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">Company Address</td>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{companyAddress}</td>
                    </tr>

                    <tr>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">Postal Code</td>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{postalCode}</td>
                    </tr>"
                : $@"
                    <tr>
                        <td colspan=""2"" style=""padding:14px 16px;background-color:#eaf3fb;font-weight:bold;color:#1972b8;"">
                            Account Details
                        </td>
                    </tr>

                    <tr>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">Country</td>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{country}</td>
                    </tr>

                    <tr>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">Address</td>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{companyAddress}</td>
                    </tr>

                    <tr>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">Postal Code</td>
                        <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{postalCode}</td>
                    </tr>";

            return $@"
            <!DOCTYPE html>
            <html lang=""en"">
                <head>
                    <meta charset=""UTF-8"" />
                    <title>New User Registration - PLASTIX FACTORY</title>
                    <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"" />

                    <!--[if mso]>
                    <style type=""text/css"">
                      .outlook-text16 {{ font-size:18px !important; }}
                      .outlook-text18 {{ font-size:20px !important; }}
                      .outlook-text14 {{ font-size:16px !important; }}
                      .outlook-text13 {{ font-size:15px !important; }}
                      .outlook-text11 {{ font-size:13px !important; }}
                    </style>
                    <![endif]-->
                </head>

                <body style=""margin:0;padding:0;font-family:Arial,sans-serif;background-color:#f4f7fa;color:#333333;"">

                    <table width=""100%"" cellpadding=""0"" cellspacing=""0"" style=""background-color:#f4f7fa;"">
                        <tr>
                            <td align=""center"">

                                <table width=""560"" cellpadding=""0"" cellspacing=""0""
                                    style=""background:#ffffff;border-radius:12px;box-shadow:0 4px 16px rgba(0,0,0,0.05);overflow:hidden;"">

                                    <tr>
                                        <td style=""padding: 0; margin: 0; line-height: 0; font-size: 0;"">
                                            <img alt=""Plastix Factory"" 
                                                 src=""https://admin.plastixfactory.com/assets/images/onboarding-bg.jpg"" 
                                                 width=""590"" 
                                                 height=""371""
                                                 style=""display: block; width: 590px; height: 371px; border: 0; outline: none; text-decoration: none; -ms-interpolation-mode: bicubic;"" />
                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text16""
                                            style=""padding:40px 30px;word-break:break-word;word-wrap:break-word;font-family:Arial,sans-serif;font-size:16px;line-height:24px;"">

                                            <p style=""font-size:16px;line-height:1.6;margin:0 0 24px 0;"">
                                                {introMessage}
                                            </p>

                                            <table width=""100%"" cellpadding=""0"" cellspacing=""0""
                                                style=""border-collapse:collapse;background-color:#f8fbfd;border:1px solid #d9e2ec;border-radius:8px;overflow:hidden;"">

                                                <tr>
                                                    <td colspan=""2"" style=""padding:14px 16px;background-color:#eaf3fb;font-weight:bold;color:#1972b8;"">
                                                        User Details
                                                    </td>
                                                </tr>

                                                <tr>
                                                    <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;width:38%;"">Name</td>
                                                    <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{fullName}</td>
                                                </tr>

                                                <tr>
                                                    <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">Email</td>
                                                    <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">
                                                        <a href=""mailto:{email}"" style=""color:#1972b8;text-decoration:none;"">{email}</a>
                                                    </td>
                                                </tr>

                                                <tr>
                                                    <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">Contact Number</td>
                                                    <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{phone}</td>
                                                </tr>

                                                <tr>
                                                    <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">Alternate Contact</td>
                                                    <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{alternatePhone}</td>
                                                </tr>

                                                <tr>
                                                    <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;font-weight:bold;"">Account Type</td>
                                                    <td style=""padding:12px 16px;border-bottom:1px solid #d9e2ec;"">{accountTypeLabel}</td>
                                                </tr>

                                                </tr>

                                                {accountDetailsSection}

                                                <tr>
                                                    <td colspan=""2"" style=""padding:14px 16px;background-color:#eaf3fb;font-weight:bold;color:#1972b8;"">
                                                        Internal Details
                                                    </td>
                                                </tr>

                                                <tr>
                                                    <td style=""padding:12px 16px;font-weight:bold;"">Registered At</td>
                                                    <td style=""padding:12px 16px;"">{registeredAt}</td>
                                                </tr>

                                            </table>

                                            <p style=""font-size:14px;line-height:1.6;margin:24px 0 0 0;color:#555555;"">
                                                This is an automated notification from the PLASTIX FACTORY registration system.
                                            </p>

                                        </td>
                                    </tr>

                                    <tr>
                                        <td class=""outlook-text13"" style=""background-color:#f0f4f8;padding:30px 20px;text-align:center;font-size:13px;color:#4a4a4a;border-top:1px solid #d9e2ec;"">
                                            <p style=""margin:10px 0;"">
                                                <a href=""https://www.plastixfactory.com"" style=""color:#1972b8;text-decoration:none;"">
                                                    www.plastixfactory.com
                                                </a>
                                            </p>

                                            <p class=""outlook-text11"" style=""margin-top:20px;font-size:11px;color:#999;"">
                                                © {DateTime.Now.Year} PLASTIX FACTORY. All rights reserved.
                                            </p>
                                        </td>
                                    </tr>
                                </table>

                            </td>
                        </tr>
                    </table>

                </body>
            </html>";
        }


    }
}
