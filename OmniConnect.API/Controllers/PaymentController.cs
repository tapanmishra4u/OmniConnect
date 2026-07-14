using Microsoft.AspNetCore.Mvc;
using OmniConnect.Infrastructure.Data;
using Stripe;
using Stripe.Checkout;
using System;
using System.Threading.Tasks;

namespace OmniConnect.API.Controllers
{
    [ApiController]
    [Route("api/payments")]
    public class PaymentController : ControllerBase
    {
        private readonly OmniConnectContext _context;
        private readonly IConfiguration _configuration;

        public PaymentController(OmniConnectContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
            StripeConfiguration.ApiKey = _configuration["Stripe:SecretKey"];
        }

        [HttpPost("create-checkout")]
        public async Task<IActionResult> CreateCheckoutSession([FromBody] CreateCheckoutRequest request)
        {
            var tenantId = (Guid)HttpContext.Items["TenantId"]!;

            var options = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                LineItems = new List<SessionLineItemOptions>
                {
                    new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            Currency = "usd",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = $"{request.Credits} Credits",
                                Description = "OmniConnect message credits"
                            },
                            UnitAmount = request.Amount * 100, // Convert to cents
                        },
                        Quantity = 1,
                    },
                },
                Mode = "payment",
                SuccessUrl = $"{_configuration["App:WebUrl"]}/billing/success?session_id={{CHECKOUT_SESSION_ID}}",
                CancelUrl = $"{_configuration["App:WebUrl"]}/billing/cancel",
                Metadata = new Dictionary<string, string>
                {
                    { "tenant_id", tenantId.ToString() },
                    { "credits", request.Credits.ToString() }
                }
            };

            var service = new SessionService();
            var session = await service.CreateAsync(options);

            return Ok(new { checkoutUrl = session.Url });
        }

        [HttpPost("webhook")]
        public async Task<IActionResult> StripeWebhook()
        {
            var json = await new StreamReader(HttpContext.Request.Body).ReadToEndAsync();
            var webhookSecret = _configuration["Stripe:WebhookSecret"];

            try
            {
                var stripeEvent = EventUtility.ConstructEvent(
                    json,
                    Request.Headers["Stripe-Signature"],
                    webhookSecret
                );

                if (stripeEvent.Type == Events.CheckoutSessionCompleted)
                {
                    var session = stripeEvent.Data.Object as Session;
                    var tenantId = Guid.Parse(session!.Metadata["tenant_id"]);
                    var credits = int.Parse(session.Metadata["credits"]);

                    var tenant = await _context.Tenants.FindAsync(tenantId);
                    if (tenant != null)
                    {
                        tenant.Credits += credits;

                        var transaction = new Core.Entities.Transaction
                        {
                            TenantId = tenantId,
                            Amount = credits,
                            Type = Core.Enums.TransactionType.Credit,
                            Description = $"Purchased {credits} credits via Stripe"
                        };

                        _context.Transactions.Add(transaction);
                        await _context.SaveChangesAsync();
                    }
                }

                return Ok();
            }
            catch (StripeException)
            {
                return BadRequest();
            }
        }

        [HttpGet("history")]
        public async Task<IActionResult> GetPaymentHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            var tenantId = (Guid)HttpContext.Items["TenantId"]!;

            var transactions = await _context.Transactions
                .Where(t => t.TenantId == tenantId && t.Type == Core.Enums.TransactionType.Credit)
                .OrderByDescending(t => t.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new
                {
                    t.Id,
                    t.Amount,
                    t.Description,
                    t.CreatedAt
                })
                .ToListAsync();

            return Ok(transactions);
        }
    }

    public class CreateCheckoutRequest
    {
        public int Credits { get; set; }
        public long Amount { get; set; } // Amount in dollars
    }
}
