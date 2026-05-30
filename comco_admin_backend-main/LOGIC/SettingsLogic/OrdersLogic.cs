using DAL.Entities;
using DAL.Functions;
using DAL.Interfaces;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;


namespace LOGIC.SettingsLogic
{
    public class OrdersLogic
    {
        private readonly IOrders _orders;

        public OrdersLogic(IOrders orders)
        {
            _orders = orders;
        }

        public async Task<List<OrderWithShippingDto>> GetRegOrders(int userId)
        {
            List<OrderWithShippingDto> getlist = await _orders.GetRegOrders(userId);
            return getlist;
        }

        public async Task<bool> UpdateOrderStatus(int orderId, string status)
        {
            return await _orders.UpdateOrderStatus(orderId, status);
        }


        public async Task<List<OrderWithShippingDto>> GetAllOrders()
        {
            List<OrderWithShippingDto> getlist = await _orders.GetAllOrders();
            return getlist;
        }

        public async Task<Orders> CreateNewOrder(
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
        )
        {
            Orders newOrder = await _orders.CreateOrder(
                obj, deliveryAdd, userId, orderId, file, detailedShipping, CustomerOrderNo, PaymentTermsCode, DeliveryTermsCode, PaymentTerms, DeliveryTerms, Vat
            );
            return newOrder;
        }

        public async Task<Orders> GetOrderById(int orderId)
        {
            return await _orders.GetOrderById(orderId);
        }





        public async Task<List<ShipmentWithItemsDto>> GetOrderItems(int orderId)
        {
            List<ShipmentWithItemsDto> orderItems = await _orders.GetOrderItems(orderId);
            return orderItems;
        }

        public async Task<bool> SendOrderEmail(int userId, string file, string orderId, string? fromEmail = null, string? userLanguage = null)
        {
            bool isSent = await _orders.SendOrderEmail(userId, file, orderId, fromEmail, userLanguage);
            return isSent;
        }

        public async Task<string> GetAvailableId()
        {
            string availableId = await _orders.GetAvailableId();
            return availableId;
        }

        public async Task<bool> SendRfqEmail(int userId, string articleNumber, string articleName, decimal desiredQuantity, string uom, string? comment, string? language, string? length = null, string? width = null, string? thickness = null, string? geometry = null)
        {
            bool isSent = await _orders.SendRfqEmail(userId, articleNumber, articleName, desiredQuantity, uom, comment, language, length, width, thickness, geometry);
            return isSent;
        }

        public async Task<bool> SendContactEmail(int userId, string name, string email, string? description, string? language, string? pageUrl = null)
        {
            bool isSent = await _orders.SendContactEmail(userId, name, email, description, language, pageUrl);
            return isSent;
        }

        public async Task<int> GetOrderCount(int userId)
        {
            int count = await _orders.GetThisWeekOrders(userId);
            return count;
        }
    }

    
}
