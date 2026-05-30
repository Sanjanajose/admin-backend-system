using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DAL.Entities;
using DAL.Functions;

namespace DAL.Interfaces
{

    public class OrderItemDto
    {
        public string name { get; set; }
        public string articlenumber { get; set; }
        public string pricekg { get; set; }
        public string weight { get; set; }
        public string totalweight { get; set; }
        public string qty { get; set; }
        public string singleprice { get; set; }
        public string totalprice { get; set; }
        public string shipmentdate { get; set; }
        public bool isCutToSize { get; set; }
        public List<Part> parts { get; set; }
        public string? CustomerOrderNo { get; set; }

    }

    public interface IOrders
    {
        Task<List<OrderWithShippingDto>> GetRegOrders(int userId);
        Task<List<OrderWithShippingDto>> GetAllOrders();
        Task<Orders> CreateOrder(
            List<OrderItemDto> obj,
            string deliveryAdd,
            int userId,
            string orderId,
            string file,
            Dictionary<string, decimal> detailedShipping,
            string? CustomerOrderNo,
            string? PaymentTermsCode = null,
            string? DeliveryTermsCode = null,
            string? PaymentTerms = null,
            string? DeliveryTerms = null,
            string? Vat = null
        );
        Task<Orders> UpdateOrder(List<OrderItemDto> obj);
        Task<List<ShipmentWithItemsDto>> GetOrderItems(int id);
        Task<Orders> GetOrderById(int id);


        Task<bool> SendOrderEmail(int userId, string file, string orderId, string? fromEmail = null, string? userLanguage = null);

        Task<string> GetAvailableId();

        Task<bool> UpdateOrderStatus(int orderId, string status);

        Task<bool> SendRfqEmail(int userId, string articleNumber, string articleName, decimal desiredQuantity, string uom, string? comment, string? language, string? length = null, string? width = null, string? thickness = null, string? geometry = null);

        Task<bool> SendContactEmail(int userId, string name, string email, string? description, string? language, string? pageUrl = null);

        Task<int> GetThisWeekOrders(int userId);
    }
}
