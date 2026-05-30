using DAL.DataContext;
using DAL.Entities;
using DAL.Functions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static DAL.Models.ArticlesDTO;

namespace LOGIC.SettingsLogic
{

    public class ArticlesLogic
    {
        private readonly ArticlesFunctions _articlesFunctions;
        private readonly IConfiguration _configuration;


        public ArticlesLogic(ArticlesFunctions articlesFunctions, IConfiguration configuration)
        {
            _articlesFunctions = articlesFunctions;
            _configuration = configuration;
        }

        public async Task<GetAllArticlesResponse> GetAllArticlesAsync(GetAllArticlesRequest request, int? userId, bool? asList = false)
        {
            var userContext = await _articlesFunctions.ResolveUserContextAsync(userId, request.Origin, request.Pg);
            var parsedFilters = _articlesFunctions.ParseAndNormalizeFilters(request);

            var sqlBuildResult = _articlesFunctions.BuildArticleQuery(
                request,
                parsedFilters,
                userContext.Mandant,
                userContext.PriceGroup
            );

            var articlesResult = await _articlesFunctions.ExecuteArticleQueryAsync(
                sqlBuildResult.Query,
                sqlBuildResult.Parameters
            );

            articlesResult.Data = await _articlesFunctions.ApplyOnlyAvailableFilterAsync(
                articlesResult.Data,
                parsedFilters.OnlyAvailable,
                userContext.Mandant
            );

            //articlesResult.TotalCount = articlesResult.Data.Count;

            await _articlesFunctions.ApplyPa6cOlStockMatchAsync(
                articlesResult.Data,
                parsedFilters
            );

            _articlesFunctions.PostFilterArticles(articlesResult.Data, parsedFilters);

            GetAllArticlesResponse res = new()
            {
                TotalCount = articlesResult.TotalCount,
                Page = request.Page,
                PageSize = request.PageSize,
                Data = articlesResult.Data
            };

            if (asList == true)
                res.Articles = articlesResult.Data.Select(a => a.Articlenumber).OrderBy(x => x).ToList();

            return res;
        }

        public async Task<object> GetColorsByMaterialAsync(GetColorsByMaterialRequest request, int? userId)
        {
            var userContext = await _articlesFunctions.ResolveUserContextAsync(userId, null, null);

            var parsed = _articlesFunctions.ParseAndNormalizeColorFilters(request);

            var sqlBuildResult = _articlesFunctions.BuildColorsByMaterialQuery(
                parsed,
                userContext.Mandant
            );

            var colors = await _articlesFunctions.ExecuteColorsQueryAsync(
                sqlBuildResult.Query,
                sqlBuildResult.Parameters
            );

            var finalColors = _articlesFunctions.PostProcessColorsByMaterial(
                colors,
                parsed
            );

            return new
            {
                material = parsed.OriginalMaterialInput ?? parsed.Material,
                colors = finalColors
            };
        }

        public async Task<List<string>> GetArtikelNumbersRawAsync()
        {
            var result = new List<string>();

            var connectionString = _configuration.GetConnectionString("ExternalDb");
            const string query = @"
                SELECT ARTIKEL
                FROM dbo.ARTIKEL
                WHERE ANP_STANDARD_ARTIKEL = 1
                ORDER BY ARTIKEL;";

            await using var conn = new SqlConnection(connectionString);
            await using var cmd = new SqlCommand(query, conn);

            await conn.OpenAsync();

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(reader["ARTIKEL"]?.ToString() ?? "");
            }

            return result;
        }

        public class MissingArtikelResult
        {
            public string SqlCommand { get; set; } = "";
            public List<string> MissingInEcom { get; set; }
            public int Num { get; set; }
        }

        public async Task<MissingArtikelResult> GetMissingInEcomAsync()
        {
            var applusArtikels = await GetArtikelNumbersRawAsync();

            var request = new GetAllArticlesRequest
            {
                Page = 1,
                PageSize = 8000,
                OnlyAvailable = false
            };
            var ecomResponse = await GetAllArticlesAsync(request, null, true);
            var ecomArtikels = ecomResponse.Articles ?? new List<string>();

            var ecomSet = new HashSet<string>(ecomArtikels);

            var missing = applusArtikels
                .Distinct()
                .Where(a => !ecomSet.Contains(a))
                .ToList();

            var formatted = $"('{string.Join("','", missing)}')";
            var sqlCommand = $"SELECT TOP (99999) [ARTIKEL],[NAME],[ANP_MATERIAL],[ANP_DICKE],[ANP_LAENGE],[ANP_BREITE],[GEWICHT],[DISPO_LAGER],[DISPO_AUFTRAG],[ARTIKELSTATUS],[WIEDBESCHZEIT] FROM [APplusProd7].[dbo].[ARTIKEL] WHERE [ARTIKEL] in {formatted}";

            return new MissingArtikelResult
            {
                SqlCommand = sqlCommand,
                MissingInEcom = missing,
                Num = missing.Count
            };
        }

    }
}
