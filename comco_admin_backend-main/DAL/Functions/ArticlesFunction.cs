using DAL.DataContext;
using DAL.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using static DAL.Models.ArticlesDTO;
using System.Xml.Linq;
namespace DAL.Functions
{

    public class ArticlesFunctions
    {
        private readonly DBContext _dbContext;
        private readonly IConfiguration _configuration;
        private readonly string filePath;
        public ArticlesFunctions(DBContext dbContext, IConfiguration configuration)
        {
            _dbContext = dbContext;
            _configuration = configuration;
            filePath = _configuration["PricatPath"];
        }

        public async Task<ArticleUserContext> ResolveUserContextAsync(int? userId, string? origin, string? pg)
        {
            var context = new ArticleUserContext
            {
                Mandant = "ZA",
                PriceGroup = "C00S0"
            };

            if (userId == null)
                return context;

            var user = await _dbContext.reg.FindAsync(userId);
            if (user == null || user.usertype != "Company User")
                return context;

            var company = await _dbContext.Companies.FindAsync(user.CompanyId);

            if (company != null)
            {
                if (!string.IsNullOrWhiteSpace(company.Mandant))
                    context.Mandant = company.Mandant;

                context.FirmaNumber = company.firmanumber;
            }

            if (!string.IsNullOrWhiteSpace(user.email)
                && user.email.Contains("@comco-epp.com", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(origin))
            {
                context.Mandant = origin;
            }

            context.PriceGroup = await ResolvePriceGroupAsync(context.FirmaNumber);

            if (!string.IsNullOrWhiteSpace(user.email)
                && user.email.Contains("@comco-epp.com", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(pg))
            {
                context.PriceGroup = pg;
            }

            return context;
        }

        private async Task<string> ResolvePriceGroupAsync(string? firma)
        {
            if (string.IsNullOrWhiteSpace(firma))
                return "C00S0";

            try
            {
                using var conn = new SqlConnection(_configuration.GetConnectionString("ExternalDb"));
                using var cmd = new SqlCommand(
                    "SELECT [CATEGORY] FROM [ANP_PL_CUSTOMERS] WHERE [CUSTOMER] = @customer",
                    conn
                );

                cmd.Parameters.AddWithValue("@customer", firma);
                await conn.OpenAsync();

                var result = await cmd.ExecuteScalarAsync();
                if (result != null && result != DBNull.Value)
                    return result.ToString() + "S0";
            }
            catch
            {
            }

            return "C00S0";
        }

        public ParsedArticleFilters ParseAndNormalizeFilters(GetAllArticlesRequest request)
        {
            var parsedMaterial = ParseMaterialCore(request.Material);

            var result = new ParsedArticleFilters
            {
                Search = request.Search,
                Color = request.Color,
                Material = parsedMaterial.Material,
                OriginalMaterialInput = parsedMaterial.OriginalMaterialInput,
                Geometry = request.Geometry,
                Length = request.Length,
                Width = request.Width,
                Thickness = request.Thickness,
                Materials = request.Materials,
                OnlyAvailable = request.OnlyAvailable ?? false,
                Language = !string.IsNullOrWhiteSpace(request.Language)
                    ? request.Language.ToUpper()
                    : "DE",
                RequestedRegenerate = parsedMaterial.RequestedRegenerate,
                RegenerateOnly = parsedMaterial.RegenerateOnly,
                ColorPrefixFilter = parsedMaterial.ColorPrefixFilter
            };

            if (string.IsNullOrWhiteSpace(result.Search) && !string.IsNullOrWhiteSpace(parsedMaterial.SearchPart))
            {
                result.Search = parsedMaterial.SearchPart;
            }

            if (!string.IsNullOrWhiteSpace(result.ColorPrefixFilter) && !string.IsNullOrWhiteSpace(result.Color))
            {
                if (!result.Color.StartsWith(result.ColorPrefixFilter, StringComparison.OrdinalIgnoreCase))
                    result.Color = $"{result.ColorPrefixFilter}{result.Color}";
            }

            if (!string.IsNullOrWhiteSpace(result.Color)
                && !result.Color.StartsWith("V0-", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(result.Material)
                && result.Material.Contains("FR", StringComparison.OrdinalIgnoreCase)
                && result.Material.Contains("V0", StringComparison.OrdinalIgnoreCase))
            {
                result.Color = $"V0-{result.Color}";
            }

            return result;
        }

        public ParsedArticleFilters ParseAndNormalizeColorFilters(GetColorsByMaterialRequest request)
        {
            var parsedMaterial = ParseMaterialCore(request.Material);

            var result = new ParsedArticleFilters
            {
                Search = request.Search,
                Color = request.Color,
                Material = parsedMaterial.Material,
                OriginalMaterialInput = parsedMaterial.OriginalMaterialInput,
                Geometry = request.Geometry,
                Length = request.Length,
                Width = request.Width,
                Thickness = request.Thickness,
                Materials = request.Materials,
                RequestedRegenerate = parsedMaterial.RequestedRegenerate,
                RegenerateOnly = parsedMaterial.RegenerateOnly,
                ColorPrefixFilter = parsedMaterial.ColorPrefixFilter
            };

            if (string.IsNullOrWhiteSpace(result.Search) && !string.IsNullOrWhiteSpace(parsedMaterial.SearchPart))
            {
                result.Search = parsedMaterial.SearchPart;
            }

            if (!string.IsNullOrWhiteSpace(result.ColorPrefixFilter) && !string.IsNullOrWhiteSpace(result.Color))
            {
                if (!result.Color.StartsWith(result.ColorPrefixFilter, StringComparison.OrdinalIgnoreCase))
                    result.Color = $"{result.ColorPrefixFilter}{result.Color}";
            }

            if (!string.IsNullOrWhiteSpace(result.Color)
                && !result.Color.StartsWith("V0-", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(result.Material)
                && result.Material.Contains("FR", StringComparison.OrdinalIgnoreCase)
                && result.Material.Contains("V0", StringComparison.OrdinalIgnoreCase))
            {
                result.Color = $"V0-{result.Color}";
            }

            return result;
        }

        public SqlBuildResult BuildArticleQuery(
            GetAllArticlesRequest request,
            ParsedArticleFilters filters,
            string mandant,
            string priceGroup)
        {
            var sqlFilters = new List<string>
            {
                "A.ANP_STANDARD_ARTIKEL = 1",
                "P.PLV = @PriceGroup"
            };

            var parameters = new List<SqlParameter>
            {
                new SqlParameter("@PriceGroup", priceGroup),
                new SqlParameter("@Language", filters.Language),
                new SqlParameter("@Material", filters.Material ?? "")
            };

            AddAvailabilityFilter(sqlFilters, filters);
            AddSearchFilter(sqlFilters, parameters, filters);
            AddColorFilter(sqlFilters, parameters, filters);
            AddMaterialFilter(sqlFilters, parameters, filters);
            AddMultiMaterialFilter(sqlFilters, parameters, filters);
            AddGeometryFilter(sqlFilters, parameters, filters);
            AddDimensionFilters(sqlFilters, parameters, filters);

            var whereClause = string.Join(" AND ", sqlFilters);
            var query = BuildMainQuery(whereClause, mandant, request.Page, request.PageSize);

            return new SqlBuildResult
            {
                Query = query,
                Parameters = parameters
            };
        }

        private void AddAvailabilityFilter(List<string> filters, ParsedArticleFilters model)
        {
            if (!model.OnlyAvailable)
                return;

            filters.Add(@"
            (
                (A.MINBESTELLMENGE = 0 AND A.WIEDBESCHZEIT > 0)
            )");
        }

        private void AddSearchFilter(List<string> filters, List<SqlParameter> parameters, ParsedArticleFilters model)
        {
            if (string.IsNullOrWhiteSpace(model.Search))
                return;

            filters.Add(
                "(A.TEXT LIKE '%' + @Search + '%' " +
                "OR A.NAME LIKE '%' + @Search + '%' " +
                "OR CAST(A.ARTIKEL AS NVARCHAR(50)) LIKE '%' + @Search + '%')"
            );

            parameters.Add(new SqlParameter("@Search", model.Search));
        }

        private void AddColorFilter(List<string> filters, List<SqlParameter> parameters, ParsedArticleFilters model)
        {
            if (!string.IsNullOrWhiteSpace(model.Color))
            {
                var normalizedColor = NormalizeColorName(model.Color) ?? model.Color;

                bool isPetMaterial =
                    !string.IsNullOrWhiteSpace(model.Material)
                    && model.Material.Equals("PET", StringComparison.OrdinalIgnoreCase);

                bool isPolyimideNMaterial =
                    !string.IsNullOrWhiteSpace(model.Material)
                    && model.Material.Equals("POLYIMIDE-N", StringComparison.OrdinalIgnoreCase);

                if (isPetMaterial)
                {
                    filters.Add(@"
                    (
                        (CHARINDEX('PET-', UPPER(A.NAME)) > 0 
                         AND LTRIM(RTRIM(UPPER(SUBSTRING(A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4, 
                             CASE 
                                 WHEN CHARINDEX('_', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) > 0
                                     THEN CHARINDEX('_', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) - CHARINDEX('PET-', UPPER(A.NAME)) - 4
                                 WHEN CHARINDEX(' ', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) > 0
                                     THEN CHARINDEX(' ', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) - CHARINDEX('PET-', UPPER(A.NAME)) - 4
                                 ELSE 50
                             END)))) = UPPER(@Color))
                        OR
                        (CHARINDEX('-PET ', UPPER(A.TEXT)) > 0 
                         AND LTRIM(RTRIM(UPPER(SUBSTRING(A.TEXT, 
                             CHARINDEX('-PET ', UPPER(A.TEXT)) + 5,
                             CASE 
                                 WHEN CHARINDEX(' ', A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) > CHARINDEX('-PET ', UPPER(A.TEXT)) + 5
                                     THEN CHARINDEX(' ', A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) - CHARINDEX('-PET ', UPPER(A.TEXT)) - 5
                                 WHEN CHARINDEX(NCHAR(216), A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) > CHARINDEX('-PET ', UPPER(A.TEXT)) + 5
                                     THEN CHARINDEX(NCHAR(216), A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) - CHARINDEX('-PET ', UPPER(A.TEXT)) - 5
                                 ELSE 20
                             END)))) = UPPER(@Color))
                    )");
                }
                else if (isPolyimideNMaterial)
                {
                    filters.Add(@"
                    (
                        CASE
                            WHEN UPPER(A.ANP_MATERIAL) LIKE 'POLYIMIDE-N-%'
                                THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.ANP_MATERIAL, LEN('POLYIMIDE-N-') + 1, LEN(A.ANP_MATERIAL)))))
                            ELSE ''
                        END
                    ) = UPPER(@Color)");
                }
                else
                {
                    bool isPa6cOlGroup =
                        !string.IsNullOrWhiteSpace(model.Material)
                        && model.Material.Equals("PAC6", StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                        && model.OriginalMaterialInput.Contains("OL", StringComparison.OrdinalIgnoreCase);

                    bool isOlSchwarzSelection =
                        normalizedColor.Equals("OL-SCHWARZ", StringComparison.OrdinalIgnoreCase);

                    if (isPa6cOlGroup && isOlSchwarzSelection)
                    {
                        filters.Add(@"
                        (
                            SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) = @Color
                            OR SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) IN ('MOS2-SCHWARZ', 'MO-SCHWARZ')
                        )");
                    }
                    else
                    {
                        filters.Add("SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) = @Color");
                    }
                }

                parameters.Add(new SqlParameter("@Color", normalizedColor));
            }
            else if (!string.IsNullOrWhiteSpace(model.ColorPrefixFilter))
            {
                bool isPa6cOlGroupForPrefixOnly =
                    !string.IsNullOrWhiteSpace(model.Material)
                    && model.Material.Equals("PAC6", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                    && model.OriginalMaterialInput.Contains("OL", StringComparison.OrdinalIgnoreCase);

                bool isPolyimideNMaterial =
                    !string.IsNullOrWhiteSpace(model.Material)
                    && model.Material.Equals("POLYIMIDE-N", StringComparison.OrdinalIgnoreCase);

                if (isPolyimideNMaterial)
                {
                    filters.Add(@"
                    (
                        CASE
                            WHEN UPPER(A.ANP_MATERIAL) LIKE 'POLYIMIDE-N-%'
                                THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.ANP_MATERIAL, LEN('POLYIMIDE-N-') + 1, LEN(A.ANP_MATERIAL)))))
                            ELSE ''
                        END
                    ) LIKE @ColorPrefixFilter + '%'");
                }
                else if (isPa6cOlGroupForPrefixOnly)
                {
                    filters.Add(@"
                    (
                        (
                            CASE 
                            WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                                THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                            ELSE ''
                            END
                        ) LIKE @ColorPrefixFilter + '%'
                        OR (
                            CASE 
                            WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                                THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                            ELSE ''
                            END
                        ) IN ('MOS2-SCHWARZ', 'MO-SCHWARZ')
                    )");
                }
                else
                {
                    filters.Add(@"
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                        ELSE ''
                        END
                    ) LIKE @ColorPrefixFilter + '%'");
                }

                parameters.Add(new SqlParameter("@ColorPrefixFilter", model.ColorPrefixFilter));
            }
        }
        private void AddMaterialFilter(List<string> filters, List<SqlParameter> parameters, ParsedArticleFilters model)
        {
            if (string.IsNullOrWhiteSpace(model.Material))
                return;

            bool isPETMaterial = model.Material.Equals("PET", StringComparison.OrdinalIgnoreCase);
            bool isPEEKHPV = model.Material.Equals("PEEK-HPV", StringComparison.OrdinalIgnoreCase);
            bool isBasePA66 = model.Material.Equals("PAX66", StringComparison.OrdinalIgnoreCase);

            bool isBasePEEK =
                model.Material.Equals("PEEK", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(model.ColorPrefixFilter)
                && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                && model.OriginalMaterialInput.Trim().Equals("PEEK", StringComparison.OrdinalIgnoreCase);

            bool isPEEKCF30 =
                model.Material.Equals("PEEK", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                && model.OriginalMaterialInput.Contains("CF30", StringComparison.OrdinalIgnoreCase);

            bool isPEEKGF30 =
                model.Material.Equals("PEEK", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                && model.OriginalMaterialInput.Contains("GF30", StringComparison.OrdinalIgnoreCase);

            bool isPA66GF30 =
                model.Material.Equals("PAX66", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                && model.OriginalMaterialInput.Contains("GF", StringComparison.OrdinalIgnoreCase);

            bool isBasePPSU =
                model.Material.Equals("PPSU", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(model.ColorPrefixFilter)
                && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                && model.OriginalMaterialInput.Trim().Equals("PPSU", StringComparison.OrdinalIgnoreCase);
            bool isPPSUMG =
                model.Material.Equals("PPSU", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                && model.OriginalMaterialInput.Contains("MG", StringComparison.OrdinalIgnoreCase);

            bool isBasePE10 =
                model.Material.Equals("PE1000", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(model.ColorPrefixFilter)
                && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                && model.OriginalMaterialInput.Trim().Equals("PE1000", StringComparison.OrdinalIgnoreCase);
            bool isBasePE5 =
                model.Material.Equals("PE500", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(model.ColorPrefixFilter)
                && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                && model.OriginalMaterialInput.Trim().Equals("PE500", StringComparison.OrdinalIgnoreCase);
            bool isPE10REG =
                model.Material.Equals("PE1000", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                && model.OriginalMaterialInput.Contains("REG", StringComparison.OrdinalIgnoreCase);
            bool isPE5REG =
                model.Material.Equals("PE500", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(model.OriginalMaterialInput)
                && model.OriginalMaterialInput.Contains("REG", StringComparison.OrdinalIgnoreCase);

            if (isPETMaterial)
            {
                filters.Add(@"
            (
                (CHARINDEX('PET-', UPPER(A.NAME)) > 0 AND LTRIM(RTRIM(UPPER(SUBSTRING(A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4, 
                    CASE 
                        WHEN CHARINDEX('_', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) > 0
                            THEN CHARINDEX('_', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) - CHARINDEX('PET-', UPPER(A.NAME)) - 4
                        WHEN CHARINDEX(' ', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) > 0
                            THEN CHARINDEX(' ', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) - CHARINDEX('PET-', UPPER(A.NAME)) - 4
                        ELSE 50
                    END)))) <> '')
                OR
                (CHARINDEX('-PET ', UPPER(A.TEXT)) > 0 AND LTRIM(RTRIM(UPPER(SUBSTRING(A.TEXT, 
                    CHARINDEX('-PET ', UPPER(A.TEXT)) + 5,
                    CASE 
                        WHEN CHARINDEX(' ', A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) > CHARINDEX('-PET ', UPPER(A.TEXT)) + 5
                            THEN CHARINDEX(' ', A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) - CHARINDEX('-PET ', UPPER(A.TEXT)) - 5
                        WHEN CHARINDEX(NCHAR(216), A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) > CHARINDEX('-PET ', UPPER(A.TEXT)) + 5
                            THEN CHARINDEX(NCHAR(216), A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) - CHARINDEX('-PET ', UPPER(A.TEXT)) - 5
                        ELSE 20
                    END)))) <> '')
            )");
            }
            else if (isPEEKHPV)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PEEK'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'HPV%'
            )");
            }
            else if (isBasePEEK)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PEEK'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'HPV%'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'CF30%'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'GF30%'
            )");
            }
            else if (isPEEKCF30)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PEEK'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'CF30%'
            )");
            }
            else if (isPEEKGF30)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PEEK'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'GF30%'
            )");
            }
            else if (isPA66GF30)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PAX66'
                AND (
                    A.ANP_MATERIAL LIKE '%GF30%'
                    OR A.NAME LIKE '%GF30%'
                )
            )");
            }
            else if (isBasePPSU)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PPSU'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'MG%'
            )");
            }
            else if (isPPSUMG)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PPSU'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'MG%'
            )");
            }
            else if (isBasePE10)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PE1000'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'REG%'
            )");
            }
            else if (isBasePA66)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PAX66'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'GF30%'
            )");
            }
            else if (isBasePE5)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PE500'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'REG%'
            )");
            }
            else if (isPE10REG)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PE1000'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'REG%'
            )");
            }
            else if (isPE5REG)
            {
                filters.Add(@"
            (
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                    END
                ) = 'PE500'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'REG%'
            )");

            }
            else
            {
                bool hasDash = model.Material.Contains('-') || model.Material.Contains(' ');
                string? materialLike = hasDash ? model.Material.Replace(" ", "-") : null;
                string? materialNoSpace = model.Material.Replace(" ", "");
                string? materialPlain = model.Material.Replace("-", "").Replace(" ", "");
                string? materialUnderscore = model.Material.Replace(" ", "_");
                string? materialDashToUnderscore = model.Material.Replace("-", "_").Replace(" ", "_");

                string materialCondition = hasDash
                    ? @"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = @Material
                    OR A.ANP_MATERIAL = @Material
                    OR A.ANP_MATERIAL LIKE @Material + '-%'
                    OR (@MaterialLike IS NOT NULL AND (A.ANP_MATERIAL = @MaterialLike OR A.ANP_MATERIAL LIKE @MaterialLike + '-%'))
                    OR (@MaterialNoSpace IS NOT NULL AND (A.ANP_MATERIAL = @MaterialNoSpace OR A.ANP_MATERIAL LIKE @MaterialNoSpace + '-%'))
                    OR (@MaterialPlain IS NOT NULL AND (A.ANP_MATERIAL = @MaterialPlain OR A.ANP_MATERIAL LIKE @MaterialPlain + '-%'))
                    OR (@MaterialUnderscore IS NOT NULL AND (A.ANP_MATERIAL = @MaterialUnderscore OR A.ANP_MATERIAL LIKE @MaterialUnderscore + '-%'))
                    OR (@MaterialDashToUnderscore IS NOT NULL AND (A.ANP_MATERIAL = @MaterialDashToUnderscore OR A.ANP_MATERIAL LIKE @MaterialDashToUnderscore + '-%'))
                )"
                    : @"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = @Material
                )";

                filters.Add(materialCondition);
                parameters.Add(new SqlParameter("@MaterialLike", (object?)materialLike ?? DBNull.Value));
                parameters.Add(new SqlParameter("@MaterialNoSpace", (object?)materialNoSpace ?? DBNull.Value));
                parameters.Add(new SqlParameter("@MaterialPlain", (object?)materialPlain ?? DBNull.Value));
                parameters.Add(new SqlParameter("@MaterialUnderscore", (object?)materialUnderscore ?? DBNull.Value));
                parameters.Add(new SqlParameter("@MaterialDashToUnderscore", (object?)materialDashToUnderscore ?? DBNull.Value));
            }

            if (!string.IsNullOrWhiteSpace(model.Material)
                && model.RegenerateOnly
                && string.IsNullOrWhiteSpace(model.ColorPrefixFilter))
            {
                if (model.Material.Equals("PE1000", StringComparison.OrdinalIgnoreCase)
                    || model.Material.Equals("PE500", StringComparison.OrdinalIgnoreCase))
                {
                    filters.Add(@"
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                    ELSE ''
                    END
                ) LIKE 'REG-%'");
                }
            }

            bool isPurePA6CForArticles =
                string.Equals(model.Material, "PAC6", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(model.ColorPrefixFilter);

            if (isPurePA6CForArticles)
            {
                filters.Add(@"
            (
                CASE 
                WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                    THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                ELSE ''
                END
            ) NOT LIKE 'OL-%'
            AND (
                CASE 
                WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                    THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                ELSE ''
                END
            ) NOT LIKE 'POW-%'
            AND (
                CASE 
                WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                    THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                ELSE ''
                END
            ) NOT LIKE 'WAX-%'
            AND (
                CASE 
                WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                    THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                ELSE ''
                END
            ) NOT LIKE 'MOS2-%'");
            }
        }

        private void AddMultiMaterialFilter(List<string> filters, List<SqlParameter> parameters, ParsedArticleFilters model)
        {
            if (string.IsNullOrWhiteSpace(model.Materials))
                return;

            List<MaterialColorFilter>? materialFilterList = null;
            try
            {
                materialFilterList = JsonSerializer.Deserialize<List<MaterialColorFilter>>(model.Materials);
            }
            catch
            {
            }

            if (materialFilterList == null || materialFilterList.Count == 0)
                return;

            var pairConditions = new List<string>();
            int index = 0;

            foreach (var mc in materialFilterList)
            {
                if (string.IsNullOrWhiteSpace(mc.material))
                    continue;

                var matParam = $"@Mat_{index}";
                var colParam = $"@Col_{index}";

                var materialExpr = @"
            (
                CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                    ELSE A.ANP_MATERIAL
                END
            )";

                var colorExpr = @"
            (
                CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                    ELSE ''
                END
            )";

                var baseMaterialCondition = $@"
            (
                {materialExpr} = {matParam}
            )";

                if (string.IsNullOrWhiteSpace(mc.color) || mc.color == "*")
                {
                    pairConditions.Add($@"
                (
                    {baseMaterialCondition}
                )");

                    parameters.Add(new SqlParameter(matParam, mc.material));
                }
                else
                {
                    pairConditions.Add($@"
                (
                    {baseMaterialCondition}
                    AND {colorExpr} = {colParam}
                )");

                    parameters.Add(new SqlParameter(matParam, mc.material));
                    parameters.Add(new SqlParameter(colParam, mc.color));
                }

                index++;
            }

            if (pairConditions.Count > 0)
            {
                filters.Add("(" + string.Join(" OR ", pairConditions) + ")");
            }
        }

        private void AddGeometryFilter(List<string> filters, List<SqlParameter> parameters, ParsedArticleFilters model)
        {
            if (string.IsNullOrWhiteSpace(model.Geometry))
                return;

            filters.Add("A.NAME LIKE '%' + @Geometry + '%'");
            parameters.Add(new SqlParameter("@Geometry", model.Geometry));
        }

        private void AddDimensionFilters(List<string> filters, List<SqlParameter> parameters, ParsedArticleFilters model)
        {
            if (model.Length.HasValue)
            {
                filters.Add("TRY_CONVERT(decimal(18,3), A.ANP_LAENGE) = @Length");
                parameters.Add(new SqlParameter("@Length", model.Length.Value));
            }

            if (model.Width.HasValue)
            {
                filters.Add("TRY_CONVERT(decimal(18,3), A.ANP_BREITE) = @Width");
                parameters.Add(new SqlParameter("@Width", model.Width.Value));
            }

            if (model.Thickness.HasValue)
            {
                filters.Add("TRY_CONVERT(decimal(18,3), A.ANP_DICKE) = @Thickness");
                parameters.Add(new SqlParameter("@Thickness", model.Thickness.Value));
            }
        }

        private string BuildMainQuery(string whereClause, string mandant, int page, int pageSize)
        {
            int offset = (page - 1) * pageSize;

            return $@"
            ;WITH FilteredArticles AS (
                SELECT DISTINCT
                    A.ARTIKEL AS 'Artikel Number',
                    A.WIEDBESCHZEIT AS 'Lead Time',
                    CASE 
                        WHEN UPPER(A.NAME) LIKE '%PET%' OR (UPPER(A.ANP_MATERIAL) LIKE 'PET%' OR @Material = 'PET')
                            THEN COALESCE(L.TEXT, A.TEXT, A.EKTEXT)
                        ELSE COALESCE(L.TEXT, A.EKTEXT, A.TEXT)
                    END AS 'text',
                    A.MINBESTELLMENGE AS MOQ,
                    COALESCE(L.NAME, A.NAME) AS NAME,
                    SUBSTRING(A.NAME, 1, CHARINDEX('_', A.NAME) - 1) AS Type,
                    CASE
                        WHEN CHARINDEX('PET-', UPPER(A.NAME)) > 0
                            THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4, 
                                CASE 
                                    WHEN CHARINDEX('_', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) > 0
                                        THEN CHARINDEX('_', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) - CHARINDEX('PET-', UPPER(A.NAME)) - 4
                                    WHEN CHARINDEX(' ', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) > 0
                                        THEN CHARINDEX(' ', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) - CHARINDEX('PET-', UPPER(A.NAME)) - 4
                                    ELSE 50
                                END))))

                        WHEN CHARINDEX('-PET ', UPPER(A.TEXT)) > 0
                            THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.TEXT, 
                                CHARINDEX('-PET ', UPPER(A.TEXT)) + 5,
                                CASE 
                                    WHEN CHARINDEX(' ', A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) > CHARINDEX('-PET ', UPPER(A.TEXT)) + 5
                                        THEN CHARINDEX(' ', A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) - CHARINDEX('-PET ', UPPER(A.TEXT)) - 5
                                    WHEN CHARINDEX(NCHAR(216), A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) > CHARINDEX('-PET ', UPPER(A.TEXT)) + 5
                                        THEN CHARINDEX(NCHAR(216), A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) - CHARINDEX('-PET ', UPPER(A.TEXT)) - 5
                                    ELSE 20
                                END))))

                        WHEN CHARINDEX('POLYIMIDE-N-', UPPER(A.ANP_MATERIAL)) > 0
                            THEN LTRIM(RTRIM(UPPER(SUBSTRING(
                                A.ANP_MATERIAL,
                                CHARINDEX('POLYIMIDE-N-', UPPER(A.ANP_MATERIAL)) + LEN('POLYIMIDE-N-'),
                                LEN(A.ANP_MATERIAL)
                            ))))

                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            AND CHARINDEX('PET-', UPPER(A.NAME)) = 0 
                            AND CHARINDEX('-PET ', UPPER(A.TEXT)) = 0
                            THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL) + 1, LEN(A.ANP_MATERIAL)))))

                        WHEN CHARINDEX(' ', A.ANP_MATERIAL) > 0 
                            AND CHARINDEX('PET-', UPPER(A.NAME)) = 0 
                            AND CHARINDEX('-PET ', UPPER(A.TEXT)) = 0
                            THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.ANP_MATERIAL, CHARINDEX(' ', A.ANP_MATERIAL) + 1, LEN(A.ANP_MATERIAL)))))

                        ELSE ''
                    END AS 'Colour',
                    A.ANP_MATERIAL AS Tags,
                    TRY_CONVERT(decimal(18,3), A.ANP_LAENGE) AS 'Length',
                    TRY_CONVERT(decimal(18,3), A.ANP_BREITE) AS 'Width',
                    TRY_CONVERT(decimal(18,3), A.ANP_DICKE) AS 'Thickness',
                    A.ARTIKEL AS 'Variant SKU',
                    A.GEWICHT AS 'Variant Weight',
                    dbo.anp_udf_istbestandMandant('{mandant}', A.ARTIKEL) AS 'CEPP Current Stock On Hand',
                    dbo.anp_udf_istbestandMandant('GER', A.ARTIKEL) AS 'CNY Current Stock On Hand',
                    dbo.udf_istbestandStandortTest('{mandant}', NULL, A.ARTIKEL) AS 'CEPP Actual Stock Available',
                    dbo.udf_istbestandStandortTest('GER', NULL, A.ARTIKEL) AS 'CNY Actual Stock Available',
                    'kg' AS 'Variant Weight Unit',
                    A.ZOLLTARIFNR AS 'Customs Code',
                    P.[PLV] AS 'Customer Price Group',
                    P.[ANP_ECOM_PRICE] AS 'Price',
                    SC.pricing_type as 'Pricing Type',
                    ROW_NUMBER() OVER (PARTITION BY A.ARTIKEL ORDER BY P.ANP_ECOM_PRICE DESC) AS rn
                FROM ARTIKEL A
                LEFT JOIN PLVPOS P ON A.ARTIKEL = P.ARTIKEL
                LEFT JOIN ARTIKELLNG L ON A.ARTIKEL = L.ARTIKEL AND L.SPRACHE = @Language
                LEFT JOIN ANP_PL_SALES_CODES SC ON SC.bp_sale_code = P.PREISGRUPPE
                WHERE {whereClause}
            )
            SELECT *, COUNT(*) OVER() AS TotalCount
            FROM FilteredArticles
            WHERE rn = 1
            ORDER BY [Thickness] ASC
            OFFSET {offset} ROWS FETCH NEXT {pageSize} ROWS ONLY;";
        }

        public async Task<(List<articles> Data, int TotalCount)> ExecuteArticleQueryAsync(
            string query,
            List<SqlParameter> parameters
        )
        {
            var connectionString = _configuration.GetConnectionString("ExternalDb");
            var articles = new List<articles>();
            int totalCount = 0;

            using var conn = new SqlConnection(connectionString);
            using var cmd = new SqlCommand(query, conn);

            if (parameters.Any())
                cmd.Parameters.AddRange(parameters.ToArray());

            await conn.OpenAsync();

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (totalCount == 0 && reader["TotalCount"] != DBNull.Value)
                    totalCount = Convert.ToInt32(reader["TotalCount"]);

                articles.Add(MapArticle(reader));
            }

            return (articles, totalCount);
        }

        private articles MapArticle(SqlDataReader reader)
        {
            decimal parsedPrice = 0;
            decimal.TryParse(reader["Price"]?.ToString(), out parsedPrice);

            string price = (reader["Pricing Type"]?.ToString() == "KG") ? RoundPrice(parsedPrice) : (reader["Price"]?.ToString() ?? "0");

            return new articles
            {
                id = Guid.NewGuid().ToString(),
                Name = reader["NAME"]?.ToString(),
                LeadTime = reader["Lead Time"]?.ToString(),
                Articlenumber = reader["Artikel Number"]?.ToString(),
                Colour = NormalizeColorName(reader["Colour"]?.ToString()),
                Moq = reader["MOQ"]?.ToString(),
                Tags = reader["Tags"]?.ToString(),
                Length = reader["Length"]?.ToString(),
                Width = reader["Width"]?.ToString(),
                Thickness = reader["Thickness"]?.ToString(),
                VariantSku = reader["Variant SKU"]?.ToString(),
                VariantWeight = reader["Variant Weight"]?.ToString(),
                CeppCurrentStock = reader["CEPP Current Stock On Hand"]?.ToString(),
                CnyCurrentStock = reader["CNY Current Stock On Hand"]?.ToString(),
                CeppActualStock = reader["CEPP Actual Stock Available"]?.ToString(),
                CnyActualStock = reader["CNY Actual Stock Available"]?.ToString(),
                VariantWeightUnit = reader["Variant Weight Unit"]?.ToString(),
                CustomsCode = reader["Customs Code"]?.ToString(),
                Price = price,
                Text = Regex.Replace(
                            WebUtility.HtmlDecode(
                                Regex.Replace(reader["text"]?.ToString() ?? string.Empty, "<[^>]+?>", " ")
                            ),
                            @"\s+",
                            " "
                       ).Trim()
            };
        }

        public async Task ApplyPa6cOlStockMatchAsync(
            List<articles> articlesList,
            ParsedArticleFilters filters
        )
        {

            var connectionString = _configuration.GetConnectionString("ExternalDb");
            bool isPa6cOlForStockMatch =
                !string.IsNullOrWhiteSpace(filters.Material)
                && filters.Material.Equals("PAC6", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(filters.ColorPrefixFilter)
                && filters.ColorPrefixFilter.Equals("OL-", StringComparison.OrdinalIgnoreCase);

            if (!isPa6cOlForStockMatch || articlesList.Count == 0)
                return;

            var olSchwarzArticles = articlesList
                .Where(a => !string.IsNullOrWhiteSpace(a.Colour)
                            && a.Colour.Equals("OL-SCHWARZ", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (!olSchwarzArticles.Any())
                return;

            var pac6SchwarzStockQuery = @"
            SELECT 
                TRY_CONVERT(decimal(18,3), A.ANP_LAENGE) AS 'Length',
                TRY_CONVERT(decimal(18,3), A.ANP_BREITE) AS 'Width',
                TRY_CONVERT(decimal(18,3), A.ANP_DICKE) AS 'Thickness',
                dbo.anp_udf_istbestandMandant('ZA', A.ARTIKEL) AS 'CEPP Current Stock On Hand',
                dbo.anp_udf_istbestandMandant('GER', A.ARTIKEL) AS 'CNY Current Stock On Hand',
                dbo.udf_istbestandStandortTest('ZA', NULL, A.ARTIKEL) AS 'CEPP Actual Stock Available',
                dbo.udf_istbestandStandortTest('GER', NULL, A.ARTIKEL) AS 'CNY Actual Stock Available'
            FROM ARTIKEL A
            WHERE A.ANP_STANDARD_ARTIKEL = 1
                AND A.ANP_MATERIAL LIKE 'PAC6-%'
                AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) = 'SCHWARZ'";

            var pac6SchwarzStock =
                new List<(decimal Length, decimal Width, decimal Thickness, string CeppCurrent, string CnyCurrent, string CeppActual, string CnyActual)>();

            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(pac6SchwarzStockQuery, conn))
            {
                await conn.OpenAsync();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    if (reader["Length"] != DBNull.Value
                        && reader["Width"] != DBNull.Value
                        && reader["Thickness"] != DBNull.Value
                        && decimal.TryParse(reader["Length"]?.ToString(), out decimal schwarzLength)
                        && decimal.TryParse(reader["Width"]?.ToString(), out decimal schwarzWidth)
                        && decimal.TryParse(reader["Thickness"]?.ToString(), out decimal schwarzThickness))
                    {
                        pac6SchwarzStock.Add((
                            schwarzLength,
                            schwarzWidth,
                            schwarzThickness,
                            reader["CEPP Current Stock On Hand"]?.ToString() ?? "0",
                            reader["CNY Current Stock On Hand"]?.ToString() ?? "0",
                            reader["CEPP Actual Stock Available"]?.ToString() ?? "0",
                            reader["CNY Actual Stock Available"]?.ToString() ?? "0"
                        ));
                    }
                }
            }

            foreach (var olArticle in olSchwarzArticles)
            {
                if (!string.IsNullOrWhiteSpace(olArticle.Length)
                    && !string.IsNullOrWhiteSpace(olArticle.Width)
                    && !string.IsNullOrWhiteSpace(olArticle.Thickness)
                    && decimal.TryParse(olArticle.Length, out decimal olLength)
                    && decimal.TryParse(olArticle.Width, out decimal olWidth)
                    && decimal.TryParse(olArticle.Thickness, out decimal olThickness))
                {
                    var matchingStockEntry = pac6SchwarzStock.FirstOrDefault(s =>
                        Math.Abs(s.Length - olLength) < 0.001m
                        && Math.Abs(s.Width - olWidth) < 0.001m
                        && Math.Abs(s.Thickness - olThickness) < 0.001m
                    );

                    if (matchingStockEntry != default)
                    {
                        olArticle.CeppCurrentStock = matchingStockEntry.CeppCurrent;
                        olArticle.CnyCurrentStock = matchingStockEntry.CnyCurrent;
                        olArticle.CeppActualStock = matchingStockEntry.CeppActual;
                        olArticle.CnyActualStock = matchingStockEntry.CnyActual;
                    }
                }
            }
        }

        public void PostFilterArticles(List<articles> articlesList, ParsedArticleFilters filters)
        {
            bool isPurePa6c =
                string.Equals(filters.Material, "PAC6", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(filters.ColorPrefixFilter);

            if (isPurePa6c && articlesList.Count > 0)
            {
                articlesList.RemoveAll(a =>
                    !string.IsNullOrWhiteSpace(a.Colour) &&
                    (
                        a.Colour.StartsWith("OL-", StringComparison.OrdinalIgnoreCase) ||
                        a.Colour.StartsWith("POW-", StringComparison.OrdinalIgnoreCase) ||
                        a.Colour.StartsWith("WAX-", StringComparison.OrdinalIgnoreCase) ||
                        a.Colour.StartsWith("MOS2-", StringComparison.OrdinalIgnoreCase)
                    )
                );
            }
        }

        private string? NormalizeColorName(string? color)
        {
            if (string.IsNullOrWhiteSpace(color))
                return color;

            return color.Trim().ToUpperInvariant();
        }

        private string RoundPrice(decimal price)
        {
            decimal rounded = Math.Ceiling(price / 0.05m) * 0.05m;
            return rounded.ToString("0.00");
        }

        public ParsedColorMaterialInput ParseColorMaterialInput(string? material)
        {
            var parsedMaterial = ParseMaterialCore(material);

            return new ParsedColorMaterialInput
            {
                Material = parsedMaterial.Material,
                OriginalMaterialInput = parsedMaterial.OriginalMaterialInput,
                ColorPrefixFilter = parsedMaterial.ColorPrefixFilter
            };
        }
        public SqlBuildResult BuildColorsByMaterialQuery(ParsedArticleFilters input, string mandant)
        {
            var filters = new List<string>
            {
                "A.ANP_STANDARD_ARTIKEL = 1",
                $@"(
                    NOT EXISTS (
                        SELECT 1 FROM artikeldispo ADAll
                        WHERE ADAll.artikel = A.ARTIKEL
                    )
                    OR EXISTS (
                        SELECT 1 FROM artikeldispo ADMandant
                        WHERE ADMandant.artikel = A.ARTIKEL
                        AND ADMandant.MANDANT = '{mandant}'
                    )
                )"
            };

            var parameters = new List<SqlParameter>();

            AddSearchFilter(filters, parameters, input);

            if (!string.IsNullOrWhiteSpace(input.Color))
                AddColorFilter(filters, parameters, input);

            AddMaterialFilterForColors(filters, parameters, input);
            AddMultiMaterialFilter(filters, parameters, input);
            AddGeometryFilter(filters, parameters, input);
            AddDimensionFilters(filters, parameters, input);
            AddColorPrefixFilterForColors(filters, parameters, input);
            AddPurePa6cExclusionForColors(filters, input);
            AddPa6FrV0FilterForColors(filters, input);

            string whereClause = string.Join(" AND ", filters);

            bool isPetMaterial = !string.IsNullOrWhiteSpace(input.Material)
                && input.Material.Equals("PET", StringComparison.OrdinalIgnoreCase);
            bool isPolyimideNMaterial = !string.IsNullOrWhiteSpace(input.Material)
                && input.Material.Equals("POLYIMIDE-N", StringComparison.OrdinalIgnoreCase);

            string colorExtractionCase =
                isPetMaterial
                ? @"
                    CASE 
                    WHEN CHARINDEX('PET-', UPPER(A.NAME)) > 0
                        THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4, 
                            CASE 
                                WHEN CHARINDEX('_', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) > 0
                                    THEN CHARINDEX('_', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) - CHARINDEX('PET-', UPPER(A.NAME)) - 4
                                WHEN CHARINDEX(' ', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) > 0
                                    THEN CHARINDEX(' ', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) - CHARINDEX('PET-', UPPER(A.NAME)) - 4
                                ELSE 50
                            END))))
                    WHEN CHARINDEX('-PET ', UPPER(A.TEXT)) > 0
                        THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.TEXT, 
                            CHARINDEX('-PET ', UPPER(A.TEXT)) + 5,
                            CASE 
                                WHEN CHARINDEX(' ', A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) > CHARINDEX('-PET ', UPPER(A.TEXT)) + 5
                                    THEN CHARINDEX(' ', A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) - CHARINDEX('-PET ', UPPER(A.TEXT)) - 5
                                WHEN CHARINDEX(NCHAR(216), A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) > CHARINDEX('-PET ', UPPER(A.TEXT)) + 5
                                    THEN CHARINDEX(NCHAR(216), A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) - CHARINDEX('-PET ', UPPER(A.TEXT)) - 5
                                ELSE 20
                            END))))
                    ELSE ''
                    END"
                : isPolyimideNMaterial
                    ? @"
                        CASE
                        WHEN UPPER(A.ANP_MATERIAL) LIKE 'POLYIMIDE-N-%'
                            THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.ANP_MATERIAL, LEN('POLYIMIDE-N-') + 1, LEN(A.ANP_MATERIAL)))))
                        WHEN UPPER(A.ANP_MATERIAL) = 'POLYIMIDE-N'
                            THEN ''
                        WHEN CHARINDEX(' ', A.ANP_MATERIAL) > 0
                            THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.ANP_MATERIAL, CHARINDEX(' ', A.ANP_MATERIAL) + 1, LEN(A.ANP_MATERIAL)))))
                        ELSE ''
                        END"
                    : @"
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL) + 1, LEN(A.ANP_MATERIAL)))))
                        WHEN CHARINDEX(' ', A.ANP_MATERIAL) > 0 
                            THEN LTRIM(RTRIM(UPPER(SUBSTRING(A.ANP_MATERIAL, CHARINDEX(' ', A.ANP_MATERIAL) + 1, LEN(A.ANP_MATERIAL)))))
                        ELSE ''
                        END";

            string colorWhereCondition =
                isPetMaterial
                    ? @"(CHARINDEX('PET-', UPPER(A.NAME)) > 0 OR CHARINDEX('-PET ', UPPER(A.TEXT)) > 0)"
                    : isPolyimideNMaterial
                        ? @"(UPPER(A.ANP_MATERIAL) LIKE 'POLYIMIDE-N-%' OR CHARINDEX(' ', A.ANP_MATERIAL) > 0)"
                        : @"(CHARINDEX('-', A.ANP_MATERIAL) > 0 OR CHARINDEX(' ', A.ANP_MATERIAL) > 0)";

            string query = $@"
                SELECT DISTINCT
                    LTRIM(RTRIM({colorExtractionCase})) AS Color
                FROM ARTIKEL A
                WHERE {whereClause}
                AND {colorWhereCondition}
                AND LTRIM(RTRIM({colorExtractionCase})) <> ''
                ORDER BY Color";

            return new SqlBuildResult
            {
                Query = query,
                Parameters = parameters
            };
        }
        private void AddMaterialFilterForColors(
           List<string> filters,
           List<SqlParameter> parameters,
           ParsedArticleFilters input)
        {
            if (string.IsNullOrWhiteSpace(input.Material))
                return;

            var material = input.Material;
            var originalMaterialInput = input.OriginalMaterialInput;
            var colorPrefixFilter = input.ColorPrefixFilter;

            bool isPET = material.Equals("PET", StringComparison.OrdinalIgnoreCase);
            bool isPEEKHPV = material.Equals("PEEK-HPV", StringComparison.OrdinalIgnoreCase);
            bool isBasePA66 = material.Equals("PAX66", StringComparison.OrdinalIgnoreCase);
            bool isBasePEEK = material.Equals("PEEK", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(colorPrefixFilter)
                && !string.IsNullOrWhiteSpace(originalMaterialInput)
                && originalMaterialInput.Trim().Equals("PEEK", StringComparison.OrdinalIgnoreCase);
            bool isPEEKCF30 = material.Equals("PEEK", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(originalMaterialInput)
                && originalMaterialInput.Contains("CF30", StringComparison.OrdinalIgnoreCase);
            bool isPEEKGF30 = material.Equals("PEEK", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(originalMaterialInput)
                && originalMaterialInput.Contains("GF30", StringComparison.OrdinalIgnoreCase);
            bool isPA66GF30 = material.Equals("PAX66", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(originalMaterialInput)
                && originalMaterialInput.Contains("GF", StringComparison.OrdinalIgnoreCase);
            bool isBasePPSU = material.Equals("PPSU", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(colorPrefixFilter)
                && !string.IsNullOrWhiteSpace(originalMaterialInput)
                && originalMaterialInput.Trim().Equals("PPSU", StringComparison.OrdinalIgnoreCase);
            bool isPPSUMG =
                material.Equals("PEEK", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(originalMaterialInput)
                && originalMaterialInput.Contains("MG", StringComparison.OrdinalIgnoreCase);
            bool isBasePE10 = material.Equals("PE1000", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(colorPrefixFilter)
                && !string.IsNullOrWhiteSpace(originalMaterialInput)
                && originalMaterialInput.Trim().Equals("PE1000", StringComparison.OrdinalIgnoreCase);
            bool isBasePE5 = material.Equals("PE500", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(colorPrefixFilter)
                && !string.IsNullOrWhiteSpace(originalMaterialInput)
                && originalMaterialInput.Trim().Equals("PE500", StringComparison.OrdinalIgnoreCase);
            bool isPE10REG = material.Equals("PE1000", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(originalMaterialInput)
                && originalMaterialInput.Contains("REG", StringComparison.OrdinalIgnoreCase);
            bool isPE5REG = material.Equals("PE500", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(originalMaterialInput)
                && originalMaterialInput.Contains("REG", StringComparison.OrdinalIgnoreCase);

            if (isPET)
            {
                filters.Add(@"
                (
                    (CHARINDEX('PET-', UPPER(A.NAME)) > 0 AND LTRIM(RTRIM(UPPER(SUBSTRING(A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4, 
                        CASE 
                            WHEN CHARINDEX('_', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) > 0
                                THEN CHARINDEX('_', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) - CHARINDEX('PET-', UPPER(A.NAME)) - 4
                            WHEN CHARINDEX(' ', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) > 0
                                THEN CHARINDEX(' ', A.NAME, CHARINDEX('PET-', UPPER(A.NAME)) + 4) - CHARINDEX('PET-', UPPER(A.NAME)) - 4
                            ELSE 50
                        END)))) <> '')
                    OR
                    (CHARINDEX('-PET ', UPPER(A.TEXT)) > 0 AND LTRIM(RTRIM(UPPER(SUBSTRING(A.TEXT, 
                        CHARINDEX('-PET ', UPPER(A.TEXT)) + 5,
                        CASE 
                            WHEN CHARINDEX(' ', A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) > CHARINDEX('-PET ', UPPER(A.TEXT)) + 5
                                THEN CHARINDEX(' ', A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) - CHARINDEX('-PET ', UPPER(A.TEXT)) - 5
                            WHEN CHARINDEX(NCHAR(216), A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) > CHARINDEX('-PET ', UPPER(A.TEXT)) + 5
                                THEN CHARINDEX(NCHAR(216), A.TEXT, CHARINDEX('-PET ', UPPER(A.TEXT)) + 5) - CHARINDEX('-PET ', UPPER(A.TEXT)) - 5
                            ELSE 20
                        END)))) <> '')
                )");
            }
            else if (isPEEKHPV)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PEEK'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'HPV%'
                )");
            }
            else if (isBasePEEK)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PEEK'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'HPV%'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'CF30%'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'GF30%'
                )");
            }
            else if (isPEEKCF30)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PEEK'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'CF30%'
                )");
            }
            else if (isPEEKGF30)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PEEK'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'GF30%'
                )");
            }
            else if (isBasePPSU)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PAX66'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'GF30%'
                )");
            }
            else if (isPA66GF30)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PAX66'
                    AND (
                        A.ANP_MATERIAL LIKE '%GF30%'
                        OR A.NAME LIKE '%GF30%'
                    )
                )");
            }
            else if (isBasePPSU)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PPSU'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'MG%'
                )");
            }
            else if (isPPSUMG)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PPSU'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'MG%'
                )");
            }
            else if (isBasePE10)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PE1000'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'REG%'
                )");
            }
            else if (isBasePE5)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PE500'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) NOT LIKE 'REG%'
                )");
            }
            else if (isPE10REG)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PE1000'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'REG%'
                )");
            }
            else if (isPE5REG)
            {
                filters.Add(@"
                (
                    (
                        CASE 
                        WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                            THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                        ELSE A.ANP_MATERIAL
                        END
                    ) = 'PE500'
                    AND SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL)) LIKE 'REG%'
                )");
            }
            else
            {
                bool hasDash = material.Contains('-') || material.Contains(' ');
                string? materialLike = hasDash ? material.Replace(" ", "-") : null;
                string? materialNoSpace = material.Replace(" ", "");
                string? materialPlain = material.Replace("-", "").Replace(" ", "");
                string? materialUnderscore = material.Replace(" ", "_");
                string? materialDashToUnderscore = material.Replace("-", "_").Replace(" ", "_");

                string materialCondition = hasDash
                    ? @"
                    (
                        (
                            CASE 
                            WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                                THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                            ELSE A.ANP_MATERIAL
                            END
                        ) = @Material
                        OR A.ANP_MATERIAL = @Material
                        OR A.ANP_MATERIAL LIKE @Material + '-%'
                        OR (@MaterialLike IS NOT NULL AND (A.ANP_MATERIAL = @MaterialLike OR A.ANP_MATERIAL LIKE @MaterialLike + '-%'))
                        OR (@MaterialNoSpace IS NOT NULL AND (A.ANP_MATERIAL = @MaterialNoSpace OR A.ANP_MATERIAL LIKE @MaterialNoSpace + '-%'))
                        OR (@MaterialPlain IS NOT NULL AND (A.ANP_MATERIAL = @MaterialPlain OR A.ANP_MATERIAL LIKE @MaterialPlain + '-%'))
                        OR (@MaterialUnderscore IS NOT NULL AND (A.ANP_MATERIAL = @MaterialUnderscore OR A.ANP_MATERIAL LIKE @MaterialUnderscore + '-%'))
                        OR (@MaterialDashToUnderscore IS NOT NULL AND (A.ANP_MATERIAL = @MaterialDashToUnderscore OR A.ANP_MATERIAL LIKE @MaterialDashToUnderscore + '-%'))
                    )"
                    : @"
                    (
                        (
                            CASE 
                            WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                                THEN SUBSTRING(A.ANP_MATERIAL, 1, CHARINDEX('-', A.ANP_MATERIAL)-1)
                            ELSE A.ANP_MATERIAL
                            END
                        ) = @Material
                        OR A.ANP_MATERIAL = @Material
                        OR A.ANP_MATERIAL LIKE @Material + '-%'
                    )";

                filters.Add(materialCondition);
                parameters.Add(new SqlParameter("@Material", material));
                parameters.Add(new SqlParameter("@MaterialLike", (object?)materialLike ?? DBNull.Value));
                parameters.Add(new SqlParameter("@MaterialNoSpace", (object?)materialNoSpace ?? DBNull.Value));
                parameters.Add(new SqlParameter("@MaterialPlain", (object?)materialPlain ?? DBNull.Value));
                parameters.Add(new SqlParameter("@MaterialUnderscore", (object?)materialUnderscore ?? DBNull.Value));
                parameters.Add(new SqlParameter("@MaterialDashToUnderscore", (object?)materialDashToUnderscore ?? DBNull.Value));
            }
        }

        private void AddColorPrefixFilterForColors(
            List<string> filters,
            List<SqlParameter> parameters,
            ParsedArticleFilters input)
        {
            if (string.IsNullOrWhiteSpace(input.ColorPrefixFilter))
                return;

            filters.Add(@"
            (
                CASE 
                WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                    THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                ELSE ''
                END
            ) LIKE @ColorPrefixFilter + '%'");

            parameters.Add(new SqlParameter("@ColorPrefixFilter", input.ColorPrefixFilter));
        }

        private void AddPurePa6cExclusionForColors(List<string> filters, ParsedArticleFilters input)
        {
            bool isPurePA6C = !string.IsNullOrWhiteSpace(input.Material)
                && input.Material.Equals("PAC6", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(input.ColorPrefixFilter)
                && !string.IsNullOrWhiteSpace(input.OriginalMaterialInput)
                && input.OriginalMaterialInput.Trim().Equals("PA6C", StringComparison.OrdinalIgnoreCase);

            if (!isPurePA6C)
                return;

            filters.Add(@"
            (
                CASE 
                WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                    THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                ELSE ''
                END
            ) NOT LIKE 'OL-%'
            AND (
                CASE 
                WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                    THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                ELSE ''
                END
            ) NOT LIKE 'POW-%'
            AND (
                CASE 
                WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                    THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                ELSE ''
                END
            ) NOT LIKE 'WAX-%'");
        }

        private void AddPa6FrV0FilterForColors(List<string> filters, ParsedArticleFilters input)
        {
            if (string.IsNullOrWhiteSpace(input.Material))
                return;

            if (input.Material.Contains("FR", StringComparison.OrdinalIgnoreCase)
                && input.Material.Contains("V0", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(input.ColorPrefixFilter))
            {
                filters.Add(@"
                (
                    CASE 
                    WHEN CHARINDEX('-', A.ANP_MATERIAL) > 0 
                        THEN SUBSTRING(A.ANP_MATERIAL, CHARINDEX('-', A.ANP_MATERIAL)+1, LEN(A.ANP_MATERIAL))
                    ELSE ''
                    END
                ) LIKE 'V0-%'");
            }
        }

        private Dictionary<string, string> GetMaterialCodeMapping()
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "PA6C", "PAC6" },
                { "PA6C OL", "PAC6" },
                { "PA6C Mod. / Powerglide", "PAC6" },
                { "PA6C Mod / Powerglide", "PAC6" },
                { "PA6C Mod.", "PAC6" },
                { "PA6C Mod", "PAC6" },
                { "PA6C Powerglide", "PAC6" },
                { "PA6C Wax", "PAC6" },

                { "PA6.6", "PA66" },
                { "PA6_6", "PA66" },
                { "PA6 6", "PA66" },
                { "PA66", "PA66" },

                { "PA66GF30", "PA66-GF30" },
                { "PA66_GF30", "PA66-GF30" },
                { "PA66 GF30", "PA66-GF30" },
                { "PA66-GF30", "PA66-GF30" },

                { "PA6 FR-V0", "PA6 FR-V0" },
                { "PA6 FR", "PA6 FR-V0" },
                { "PA6_FR", "PA6 FR-V0" },
                { "PA6_FR-V0", "PA6 FR-V0" },

                { "PE 1000", "PE1000" },
                { "PE_1000", "PE1000" },
                { "PE1000", "PE1000" },
                { "PE 500", "PE500" },
                { "PE_500", "PE500" },
                { "PE500", "PE500" },

                { "PE1000-REG", "PE1000" },
                { "PE 1000 REG", "PE1000" },
                { "PE1000 REG", "PE1000" },
                { "PE1000 Regenerate", "PE1000" },
                { "PE_1000_Regenerate", "PE1000" },
                { "PE 1000 Regenerate", "PE1000" },

                { "PE500-REG", "PE500" },
                { "PE 500 REG", "PE500" },
                { "PE500 REG", "PE500" },
                { "PE500 Regenerate", "PE500" },
                { "PE_500_Regenerate", "PE500" },
                { "PE 500 Regenerate", "PE500" },

                { "PET", "PET" },
                { "PET ", "PET" },
                { "PET_", "PET" },

                { "PEEK", "PEEK" },
                { "PEEK-HPV", "PEEK-HPV" },
                { "PEEK_HPV", "PEEK-HPV" },
                { "PEEK HPV", "PEEK-HPV" },

                { "PEEK CF30", "PEEK" },
                { "PEEK_CF30", "PEEK" },
                { "PEEK GF30", "PEEK" },
                { "PEEK_GF30", "PEEK" },
            };
        }

        public async Task<List<string>> ExecuteColorsQueryAsync(
           string query,
           List<SqlParameter> parameters)
        {
            var connectionString = _configuration.GetConnectionString("ExternalDb");
            var colors = new List<string>();

            using var conn = new SqlConnection(connectionString);
            using var cmd = new SqlCommand(query, conn);

            if (parameters.Count > 0)
                cmd.Parameters.AddRange(parameters.ToArray());

            await conn.OpenAsync();

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var color = reader["Color"]?.ToString();
                if (!string.IsNullOrWhiteSpace(color))
                    colors.Add(color);
            }

            return colors;
        }

        public List<string> PostProcessColorsByMaterial(
           List<string> colors,
           ParsedArticleFilters input)
        {
            var colorNormalization = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "NATURAL", "NATUR" },
                { "NATURE", "NATUR" },
                { "NATURALE", "NATUR" },
            };

            var uniqueColors = colors
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c =>
                {
                    var v = c.Trim().ToUpperInvariant();
                    return colorNormalization.TryGetValue(v, out var mapped) ? mapped : v;
                })
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c)
                .ToList();

            bool isPurePA6C =
                !string.IsNullOrWhiteSpace(input.Material)
                && input.Material.Equals("PAC6", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(input.ColorPrefixFilter);

            bool isBasePEEK =
                !string.IsNullOrWhiteSpace(input.Material)
                && input.Material.Equals("PEEK", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(input.ColorPrefixFilter)
                && !string.IsNullOrWhiteSpace(input.OriginalMaterialInput)
                && input.OriginalMaterialInput.Trim().Equals("PEEK", StringComparison.OrdinalIgnoreCase);

            bool isPEEKCF30 =
                !string.IsNullOrWhiteSpace(input.Material)
                && input.Material.Equals("PEEK", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(input.OriginalMaterialInput)
                && input.OriginalMaterialInput.Contains("CF30", StringComparison.OrdinalIgnoreCase);

            bool isPEEKGF30 =
                !string.IsNullOrWhiteSpace(input.Material)
                && input.Material.Equals("PEEK", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(input.OriginalMaterialInput)
                && input.OriginalMaterialInput.Contains("GF30", StringComparison.OrdinalIgnoreCase);

            if (isPurePA6C)
            {
                uniqueColors = uniqueColors
                    .Where(c =>
                        !c.StartsWith("OL-", StringComparison.OrdinalIgnoreCase) &&
                        !c.StartsWith("POW-", StringComparison.OrdinalIgnoreCase) &&
                        !c.StartsWith("WAX-", StringComparison.OrdinalIgnoreCase) &&
                        !c.StartsWith("MOS2-", StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var allowedColorsByMaterial = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["PAC6"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "NATUR", "SCHWARZ", "BLAU", "GELB", "GRÜN", "ROT",
                    "OL-SCHWARZ", "OL-GELB", "POW-GRÜN", "WAX-GRAU", "WAX-ROT", "MOS2-ANTHRAZIT"
                },
                ["PEEK"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "NATUR", "SCHWARZ", "CF30-SCHWARZ", "GF30-NATUR"
                },
                ["PEEK-HPV"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "HPV-SCHWARZ"
                },
                ["PAX66"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "NATUR", "GF30-SCHWARZ", "SCHWARZ"
                },
                ["PE1000"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "NATUR", "GRÜN", "REG-GRÜN", "REG-SCHWARZ", "SCHWARZ"
                },
                ["PE500"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "BLAU", "GELB", "GRAU", "GRÜN", "NATUR", "REG-GRÜN", "REG-KONFETTI",
                    "REG-SCHWARZ", "REG-SCHWARZ-BUNT", "ROT", "ROTBRAUN", "SCHWARZ"
                },
                ["PET"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "NATUR", "BLAU"
                },
            };

            if (allowedColorsByMaterial.TryGetValue(input.Material ?? "", out var allowed))
            {
                if (isPurePA6C)
                {
                    allowed = new HashSet<string>(
                        allowed.Where(c => !c.StartsWith("OL-", StringComparison.OrdinalIgnoreCase)
                                        && !c.StartsWith("POW-", StringComparison.OrdinalIgnoreCase)
                                        && !c.StartsWith("WAX-", StringComparison.OrdinalIgnoreCase)
                                        && !c.StartsWith("MOS2-", StringComparison.OrdinalIgnoreCase)),
                        StringComparer.OrdinalIgnoreCase
                    );
                }

                if (isBasePEEK)
                {
                    allowed = new HashSet<string>(
                        allowed.Where(c => !c.StartsWith("CF30-", StringComparison.OrdinalIgnoreCase)
                                        && !c.StartsWith("GF30-", StringComparison.OrdinalIgnoreCase)),
                        StringComparer.OrdinalIgnoreCase
                    );
                }
                else if (isPEEKCF30)
                {
                    allowed = new HashSet<string>(
                        allowed.Where(c => c.StartsWith("CF30-", StringComparison.OrdinalIgnoreCase)),
                        StringComparer.OrdinalIgnoreCase
                    );
                }
                else if (isPEEKGF30)
                {
                    allowed = new HashSet<string>(
                        allowed.Where(c => c.StartsWith("GF30-", StringComparison.OrdinalIgnoreCase)),
                        StringComparer.OrdinalIgnoreCase
                    );
                }


                bool isPA66GF30ForColors =
                    string.Equals(input.OriginalMaterialInput, "PAX66_GF", StringComparison.OrdinalIgnoreCase);


                bool isBasePA66ForColors =
                    string.Equals(input.Material, "PAX66", StringComparison.OrdinalIgnoreCase);
              

                if (isPA66GF30ForColors)
                {
                    allowed = new HashSet<string>(
                        allowed.Where(c => c.StartsWith("GF30-", StringComparison.OrdinalIgnoreCase)
                                        || c.Equals("GF30-SCHWARZ", StringComparison.OrdinalIgnoreCase)),
                        StringComparer.OrdinalIgnoreCase
                    );
                }
                else if (isBasePA66ForColors)
                {
                    allowed = new HashSet<string>(
                        allowed.Where(c => !c.StartsWith("GF30-", StringComparison.OrdinalIgnoreCase)),
                        StringComparer.OrdinalIgnoreCase
                    );
                }

                Console.WriteLine($"JIMMY Material: {input.Material}, Allowed Colors: {string.Join(", ", allowed)}");

                uniqueColors = uniqueColors
                    .Where(c => allowed.Contains(c))
                    .ToList();
            }

            if (isPurePA6C)
            {
                uniqueColors = uniqueColors
                    .Where(c =>
                        !c.StartsWith("OL-", StringComparison.OrdinalIgnoreCase) &&
                        !c.StartsWith("POW-", StringComparison.OrdinalIgnoreCase) &&
                        !c.StartsWith("WAX-", StringComparison.OrdinalIgnoreCase) &&
                        !c.StartsWith("MOS2-", StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            return uniqueColors;
        }

        private MaterialParseResult ParseMaterialCore(string? material)
        {
            var result = new MaterialParseResult
            {
                OriginalMaterialInput = material,
                NormalizedMaterialInput = material,
                Material = material
            };

            if (string.IsNullOrWhiteSpace(material))
                return result;

            var materialCodeMapping = GetMaterialCodeMapping();

            result.NormalizedMaterialInput = material.Replace("_", " ");
            result.Material = result.NormalizedMaterialInput;

            if (!string.IsNullOrWhiteSpace(result.OriginalMaterialInput)
                && result.OriginalMaterialInput.Contains("Regenerate", StringComparison.OrdinalIgnoreCase))
            {
                result.RequestedRegenerate = true;
            }

            // Special handling: POLYIMIDE-N-<colour> => Material = POLYIMIDE-N, SearchPart = <colour>
            const string polyimideBase = "POLYIMIDE-N";
            const string polyimidePrefix = "POLYIMIDE-N-";
            if (!string.IsNullOrWhiteSpace(result.Material) &&
                result.Material.Contains(polyimideBase, StringComparison.OrdinalIgnoreCase))
            {
                result.Material = polyimideBase;

                var remainder = result.NormalizedMaterialInput;

                var index = remainder.IndexOf(polyimideBase, StringComparison.OrdinalIgnoreCase);
                if (index >= 0)
                {
                    remainder = remainder.Substring(index + polyimideBase.Length).Trim();

                    if (!string.IsNullOrWhiteSpace(remainder))
                    {
                        result.SearchPart = remainder.TrimStart('-', ' ').Trim();
                    }
                }

                return result;
            }

            if (materialCodeMapping.ContainsKey(result.Material))
            {
                if (result.Material.Contains("Regenerate", StringComparison.OrdinalIgnoreCase)
                    || result.Material.Contains("REG", StringComparison.OrdinalIgnoreCase))
                {
                    result.RegenerateOnly = true;
                    result.RequestedRegenerate = true;
                    result.ColorPrefixFilter = "REG-";
                }

                result.Material = materialCodeMapping[result.Material];

                if (result.Material.Equals("PAC6", StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(result.OriginalMaterialInput))
                {
                    if (result.OriginalMaterialInput.Contains("Powerglide", StringComparison.OrdinalIgnoreCase)
                        || result.OriginalMaterialInput.Contains("Mod", StringComparison.OrdinalIgnoreCase))
                    {
                        result.ColorPrefixFilter = "POW-";
                    }
                    else if (result.OriginalMaterialInput.Contains("Wax", StringComparison.OrdinalIgnoreCase))
                    {
                        result.ColorPrefixFilter = "WAX-";
                    }
                    else if (result.OriginalMaterialInput.Contains("OL", StringComparison.OrdinalIgnoreCase))
                    {
                        result.ColorPrefixFilter = "OL-";
                    }
                }

                return result;
            }

            if (result.Material.Contains(' '))
            {
                var parts = result.Material.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    var materialPart = parts[0].Trim();
                    var searchPart = parts[1].Trim();

                    result.SearchPart = searchPart;

                    if (materialCodeMapping.ContainsKey(materialPart))
                    {
                        result.Material = materialCodeMapping[materialPart];

                        if (materialPart.Equals("PA6C", StringComparison.OrdinalIgnoreCase))
                        {
                            if (searchPart.Equals("OL", StringComparison.OrdinalIgnoreCase))
                            {
                                result.ColorPrefixFilter = "OL-";
                            }
                            else if (searchPart.Contains("Powerglide", StringComparison.OrdinalIgnoreCase)
                                     || searchPart.Contains("Mod", StringComparison.OrdinalIgnoreCase))
                            {
                                result.ColorPrefixFilter = "POW-";
                            }
                            else if (searchPart.Contains("Wax", StringComparison.OrdinalIgnoreCase))
                            {
                                result.ColorPrefixFilter = "WAX-";
                            }
                        }
                        else if (searchPart.Contains("Regenerate", StringComparison.OrdinalIgnoreCase)
                                 || searchPart.Contains("REG", StringComparison.OrdinalIgnoreCase))
                        {
                            result.RegenerateOnly = true;
                            result.RequestedRegenerate = true;
                            result.ColorPrefixFilter = "REG-";
                        }
                    }
                    else
                    {
                        result.Material = materialPart;
                    }
                }
            }

            return result;
        }
        public async Task<List<articles>> ApplyOnlyAvailableFilterAsync(
            List<articles> articles,
            bool onlyAvailable,
            string mandant
        )
        {
            if (!onlyAvailable || articles == null || articles.Count == 0)
                return articles;

            var movementByArtikel = await GetMovementByArtikelAsync(articles, mandant);
            var spLookup = BuildSpLookup(filePath);

            return articles
                .Where(a =>
                {
                    var key = a.Articlenumber ?? string.Empty;
                    var mv = movementByArtikel.TryGetValue(key, out var m) ? m : new List<articleqtz>();
                    var sp = spLookup.TryGetValue(key, out var s) ? s : new List<sp_article>();

                    return CheckIfAvailable(mv, sp);
                })
                .ToList();
        }

        private bool CheckIfAvailable(List<articleqtz> movements, List<sp_article> spArticles)
        {
            bool hasPositiveMovementStock = movements.Any(m =>
                decimal.TryParse(m.stock, out var stockVal) && stockVal > 0);

            //var lastMovement = movements.LastOrDefault();

            //bool hasPositiveMovementStock = lastMovement != null &&
            //    decimal.TryParse(lastMovement.stock, out var stockVal) &&
            //    stockVal > 0;

            if (hasPositiveMovementStock)
                return true;

            bool hasPositiveSpQuantity = spArticles.Any(s =>
                decimal.TryParse(s.sp_quantity, out var qty) && qty > 0);

            if (hasPositiveSpQuantity)
                return true;

            bool hasPositiveFutureSpQuantity = spArticles.Any(s =>
                decimal.TryParse(s.sp_quantity_future, out var qtyFuture) && qtyFuture > 0);

            return hasPositiveFutureSpQuantity;
        }

        private Dictionary<string, List<sp_article>> BuildSpLookup(string filePath)
        {
            var doc = XDocument.Load(filePath);
            XNamespace ns = "http://www.intentia.com/MBM";

            return doc.Descendants(ns + "g033")
                .Select(g => new
                {
                    Artikel = (string?)g.Element(ns + "PIA")?.Element(ns + "cmp02")?.Element(ns + "e01_7140"),
                    Item = new sp_article
                    {
                        sp_quantity = g.Elements(ns + "QTY")
                            .Where(q => (string?)q.Element(ns + "cmp01")?.Element(ns + "e01_6063") == "17")
                            .Select(q => (string?)q.Element(ns + "cmp01")?.Element(ns + "e02_6060"))
                            .FirstOrDefault(),

                        sp_quantity_future = g.Elements(ns + "QTY")
                            .Where(q => (string?)q.Element(ns + "cmp01")?.Element(ns + "e01_6063") == "53")
                            .Select(q => (string?)q.Element(ns + "cmp01")?.Element(ns + "e02_6060"))
                            .FirstOrDefault(),

                        sp_price = (string?)g.Element(ns + "g037")?.Element(ns + "PRI")?.Element(ns + "cmp01")?.Element(ns + "e02_5118"),

                        sp_date = FormatDate(
                            (string?)g.Element(ns + "g045")?.Element(ns + "DTM")?.Element(ns + "cmp01")?.Element(ns + "e02_2380")
                        ),
                    }
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.Artikel))
                .GroupBy(x => x.Artikel!, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(x => x.Item).ToList(),
                    StringComparer.OrdinalIgnoreCase
                );
        }

        private async Task<Dictionary<string, List<articleqtz>>> GetMovementByArtikelAsync(
            List<articles> articles,
            string mandant
        )
        {
            var result = new Dictionary<string, List<articleqtz>>(StringComparer.OrdinalIgnoreCase);

            var artikelNumbers = articles
                .Select(a => a.Articlenumber)
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (artikelNumbers.Count == 0)
                return result;

            var connectionString = _configuration.GetConnectionString("ExternalDb");
            var inParams = string.Join(",", artikelNumbers.Select((_, i) => $"@a{i}"));

            var q = $@"
            WITH InputArticles AS (
                SELECT 
                    a.ARTIKEL AS original_artikel,
                    a.NAME,
                    a.ANP_LAENGE,
                    a.ANP_BREITE,
                    a.ANP_DICKE
                FROM ARTIKEL a
                WHERE a.ARTIKEL IN ({inParams})
            ),
            MappedArticles AS (
                SELECT
                    ia.original_artikel,
                    COALESCE(mapped.ARTIKEL, ia.original_artikel) AS lookup_artikel
                FROM InputArticles ia
                OUTER APPLY (
                    SELECT TOP (1) a2.ARTIKEL
                    FROM ARTIKEL a2
                    WHERE ia.NAME LIKE '%PAC6-OL-SCHWARZ%'
                      AND a2.NAME LIKE '%PAC6-SCHWARZ%'
                      AND TRY_CONVERT(decimal(18,3), a2.ANP_LAENGE) = TRY_CONVERT(decimal(18,3), ia.ANP_LAENGE)
                      AND TRY_CONVERT(decimal(18,3), a2.ANP_BREITE) = TRY_CONVERT(decimal(18,3), ia.ANP_BREITE)
                      AND TRY_CONVERT(decimal(18,3), a2.ANP_DICKE) = TRY_CONVERT(decimal(18,3), ia.ANP_DICKE)
                    ORDER BY a2.ARTIKEL
                ) mapped
            ),
            StockMovements AS (
                SELECT
                    m.original_artikel AS artikel,
                    ad.menge AS qty,
                    ad.termin AS [date],
                    ad.id,
                    'IN' AS movement_type
                FROM artikeldispo ad
                JOIN MappedArticles m ON ad.artikel = m.lookup_artikel
                WHERE ad.mandant = @Mandant
                  AND ad.art IN ('ZB','ZV','ZU')

                UNION ALL

                SELECT
                    m.original_artikel AS artikel,
                    -ad.menge AS qty,
                    ad.termin AS [date],
                    ad.id,
                    'OUT' AS movement_type
                FROM artikeldispo ad
                JOIN MappedArticles m ON ad.artikel = m.lookup_artikel
                WHERE ad.mandant = @Mandant
                  AND ad.art IN ('RK','RS')
            ),
            BaseStock AS (
                SELECT
                    m.original_artikel AS artikel,
                    m.lookup_artikel,
                    dbo.anp_udf_istbestandMandant(@Mandant, m.lookup_artikel) AS base_stock
                FROM MappedArticles m
            ),
            RunningStock AS (
                SELECT
                    sm.artikel,
                    sm.[date],
                    sm.qty,
                    sm.movement_type,
                    sm.id,
                    SUM(sm.qty) OVER (
                        PARTITION BY sm.artikel
                        ORDER BY sm.[date] ASC, sm.id ASC
                        ROWS UNBOUNDED PRECEDING
                    ) + bs.base_stock AS stock_after_movement
                FROM StockMovements sm
                JOIN BaseStock bs ON bs.artikel = sm.artikel
            ),
            FallbackRows AS (
                SELECT
                    bs.artikel,
                    CAST(GETDATE() AS date) AS [date],
                    CAST(0 AS decimal(18,3)) AS qty,
                    'OUT' AS movement_type,
                    bs.base_stock AS stock_after_movement,
                    2147483647 AS id
                FROM BaseStock bs
                WHERE bs.base_stock > 0
                  AND NOT EXISTS (
                      SELECT 1
                      FROM StockMovements sm
                      WHERE sm.artikel = bs.artikel
                  )
            ),
            FinalRows AS (
                SELECT
                    artikel,
                    [date],
                    qty,
                    movement_type,
                    stock_after_movement,
                    id
                FROM RunningStock

                UNION ALL

                SELECT
                    artikel,
                    [date],
                    qty,
                    movement_type,
                    stock_after_movement,
                    id
                FROM FallbackRows
            )
            SELECT
                artikel,
                [date],
                qty,
                movement_type,
                stock_after_movement AS stock
            FROM FinalRows
            ORDER BY artikel ASC, [date] ASC, id ASC;";

            using var conn = new SqlConnection(connectionString);
            using var cmd = new SqlCommand(q, conn);
            cmd.Parameters.AddWithValue("@Mandant", mandant);
            cmd.CommandTimeout = 120;

            for (int i = 0; i < artikelNumbers.Count; i++)
                cmd.Parameters.AddWithValue($"@a{i}", artikelNumbers[i]!);

            await conn.OpenAsync();
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var artikel = reader["artikel"]?.ToString() ?? string.Empty;

                if (!result.TryGetValue(artikel, out var list))
                {
                    list = new List<articleqtz>();
                    result[artikel] = list;
                }

                list.Add(new articleqtz
                {
                    artikel = artikel,
                    date = reader["date"] == DBNull.Value
                        ? null
                        : Convert.ToDateTime(reader["date"]).ToString("yyyy-MM-dd"),
                    qty = reader["qty"]?.ToString(),
                    movement_type = reader["movement_type"]?.ToString(),
                    stock = reader["stock"]?.ToString()
                });
            }

            return result;
        }

        private string? FormatDate(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            if (DateTime.TryParseExact(
                    value,
                    new[] { "yyyyMMdd", "yyyy-MM-dd", "dd.MM.yyyy" },
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None,
                    out var dt))
            {
                return dt.ToString("yyyy-MM-dd");
            }

            return value;
        }
    }
}
