using DAL.Interfaces;
using LOGIC.SettingsLogic;
using System;
using System.Net.Http;
using System.Net.Http.Json;

public sealed class PriceListService : IPriceListService
{
    private readonly HttpClient _http;
    private readonly DownloadDocumentLogic _logic;

    public PriceListService(IHttpClientFactory httpClientFactory, DownloadDocumentLogic logic)
    {
        _http = httpClientFactory.CreateClient("PriceListApi");
        _logic = logic;
    }

    public async Task<DownloadFile> DownloadPriceList(int userId, string lang, PriceListRequest request)
    {
        using var res = await _http.PostAsJsonAsync("download_pricelist/get_pdf_data", request);

        Console.WriteLine(res.RequestMessage?.RequestUri);

        var responseBody = await res.Content.ReadAsStringAsync();

        if (!res.IsSuccessStatusCode)
        {
            throw new Exception(
                $"Price list download failed.\n" +
                $"Status: {(int)res.StatusCode} {res.ReasonPhrase}\n" +
                $"Body: {responseBody}"
            );
        }

        var bytes = await res.Content.ReadAsByteArrayAsync();

        var contentType =
            res.Content.Headers.ContentType?.ToString()
            ?? "application/pdf";

        var fileName =
            res.Content.Headers.ContentDisposition?.FileNameStar ??
            res.Content.Headers.ContentDisposition?.FileName ??
            $"PriceList_{lang}.pdf";

        fileName = fileName.Trim('"');

        return new DownloadFile
        {
            Content = bytes,
            ContentType = contentType,
            FileName = fileName
        };
    }
}
