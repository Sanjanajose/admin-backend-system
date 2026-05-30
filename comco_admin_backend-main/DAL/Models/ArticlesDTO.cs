using DAL.Entities;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Models
{
    public class ArticlesDTO
    {


        public class GetAllArticlesRequest
        {
            public int Page { get; set; } = 1;
            public int PageSize { get; set; } = 20;
            public string? Search { get; set; }
            public string? Color { get; set; }
            public string? Material { get; set; }
            public string? Materials { get; set; }
            public string? Geometry { get; set; }
            public decimal? Length { get; set; }
            public decimal? Width { get; set; }
            public decimal? Thickness { get; set; }
            public bool? OnlyAvailable { get; set; } = false;
            public string? Language { get; set; }
            public string? Origin { get; set; }
            public string? Pg { get; set; }
        }

        public class GetAllArticlesResponse
        {
            public int TotalCount { get; set; }
            public int Page { get; set; }
            public int PageSize { get; set; }
            public List<articles> Data { get; set; } = new();
            public List<string>? Articles { get; set; } = new();
        }

        public class GetColorsByMaterialRequest
        {
            public string? Search { get; set; }
            public string? Color { get; set; }
            public string? Material { get; set; }
            public string? Materials { get; set; }
            public string? Geometry { get; set; }
            public decimal? Length { get; set; }
            public decimal? Width { get; set; }
            public decimal? Thickness { get; set; }
        }

        public class ArticleUserContext
        {
            public string Mandant { get; set; } = "ZA";
            public string PriceGroup { get; set; } = "C00S0";
            public string? FirmaNumber { get; set; }
        }

        public class ParsedArticleFilters
        {
            public string? Search { get; set; }
            public string? Color { get; set; }
            public string? Material { get; set; }
            public string? OriginalMaterialInput { get; set; }
            public string? Materials { get; set; }
            public string? Geometry { get; set; }
            public decimal? Length { get; set; }
            public decimal? Width { get; set; }
            public decimal? Thickness { get; set; }
            public bool OnlyAvailable { get; set; }
            public string Language { get; set; } = "DE";
            public bool RequestedRegenerate { get; set; }
            public bool RegenerateOnly { get; set; }
            public string? ColorPrefixFilter { get; set; }
        }

        public class SqlBuildResult
        {
            public string Query { get; set; } = string.Empty;
            public List<SqlParameter> Parameters { get; set; } = new();
        }

        public class MaterialColorFilter
        {
            public string? material { get; set; }
            public string? color { get; set; }
        }

        public class ParsedColorMaterialInput
        {
            public string? Material { get; set; }
            public string? OriginalMaterialInput { get; set; }
            public string? ColorPrefixFilter { get; set; }
        }

        public class MaterialParseResult
        {
            public string? OriginalMaterialInput { get; set; }
            public string? NormalizedMaterialInput { get; set; }
            public string? Material { get; set; }
            public string? SearchPart { get; set; }
            public string? ColorPrefixFilter { get; set; }
            public bool RequestedRegenerate { get; set; }
            public bool RegenerateOnly { get; set; }
        }
    }
}
