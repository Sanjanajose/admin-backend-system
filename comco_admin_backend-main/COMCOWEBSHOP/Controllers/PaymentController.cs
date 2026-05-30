using COMCOWEBSHOP.Services;
using DAL.DataContext;
using DAL.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace COMCOWEBSHOP.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentController : AppControllerBase
    {
        private readonly IPaymentService _paymentService;
        private readonly DBContext _dBContext;


        public PaymentController(IPaymentService paymentService, DBContext dBContext)
        {
            _paymentService = paymentService;
            _dBContext = dBContext;
        }

        [HttpPost("CreatePaymentIntent")]
        [Authorize]
        public async Task<IActionResult> CreatePaymentIntent([FromBody] CreatePaymentIntentRequest request)
        {
            try
            {
                var userId = ResolveUserId();
                if (!userId.HasValue) return Unauthorized("User ID not found in token.");

                if (request == null)
                    return BadRequest("Request body is required.");

                if (request.Amount <= 0)
                    return BadRequest("Amount must be greater than 0.");

                if (string.IsNullOrWhiteSpace(request.Currency))
                    return BadRequest("Currency is required.");

                var result = await _paymentService.CreatePaymentIntentAsync(request);

                await _dBContext.PaymentRequests.AddAsync(new PaymentRequests
                {
                    registerationId = userId.Value,
                    Amount = request.Amount,
                    Currency = request.Currency,
                    PaymentIntentId = result.PaymentIntentId,
                    IsPaid = false
                });
                await _dBContext.SaveChangesAsync();


                return Ok(result);
            }
            catch (Stripe.StripeException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

    }
}
