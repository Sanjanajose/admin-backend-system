
using DAL.Interfaces;

public class DownloadFile
{
    public byte[] Content { get; set; }
    public string FileName { get; set; }
    public string ContentType { get; set; }
}
public interface IPriceListService
{
    Task<DownloadFile> DownloadPriceList(int userId, string lang, PriceListRequest request);
}
