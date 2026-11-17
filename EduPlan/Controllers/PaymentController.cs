using EduPlan.Models;
using EduPlan.Models.Enums;
using EduPlan.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Stripe;

namespace EduPlan.Controllers;

[Authorize]
public class PaymentController : Controller
{
    private readonly IOrderService _orderService;
    private readonly IPaymentService _paymentService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(
        IOrderService orderService,
        IPaymentService paymentService,
        UserManager<ApplicationUser> userManager,
        ILogger<PaymentController> logger)
    {
        _orderService = orderService;
        _paymentService = paymentService;
        _userManager = userManager;
        _logger = logger;
    }

    /*
     * Creează sesiunea Stripe Checkout și redirecționează utilizatorul
     * către pagina Stripe.
     */
    [HttpGet]
    public async Task<IActionResult> Create(int orderId)
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Challenge();
        }

        var order = await _orderService.GetUserOrderByIdAsync(
            orderId,
            userId);

        if (order is null)
        {
            return NotFound();
        }

        if (order.Status != OrderStatus.Pending)
        {
            TempData["ErrorMessage"] =
                "Această comandă nu mai poate fi plătită.";

            return RedirectToAction(
                "Details",
                "Orders",
                new { id = orderId });
        }

        var user = await _userManager.GetUserAsync(User);

        if (user is null)
        {
            return Challenge();
        }

        var successUrl =
            $"{Request.Scheme}://{Request.Host}" +
            $"/Payment/Success?orderId={orderId}" +
            "&session_id={CHECKOUT_SESSION_ID}";

        var cancelUrl =
            $"{Request.Scheme}://{Request.Host}" +
            $"/Payment/Cancel?orderId={orderId}";

        try
        {
            var checkoutUrl =
                await _paymentService.CreateCheckoutSessionAsync(
                    order,
                    user.Email ?? string.Empty,
                    successUrl,
                    cancelUrl);

            if (string.IsNullOrWhiteSpace(checkoutUrl))
            {
                TempData["ErrorMessage"] =
                    "Sesiunea Stripe nu a putut fi creată.";

                return RedirectToAction(
                    "Details",
                    "Orders",
                    new { id = orderId });
            }

            return Redirect(checkoutUrl);
        }
        catch (StripeException exception)
        {
            _logger.LogError(
                exception,
                "Stripe checkout initialization failed for order {OrderId}. " +
                "Stripe code: {StripeCode}.",
                orderId,
                exception.StripeError?.Code ?? "unknown");

            TempData["ErrorMessage"] =
                "Plata nu a putut fi inițializată. " +
                "Verifică cheia Stripe și configurația contului de test.";

            return RedirectToAction(
                "Details",
                "Orders",
                new { id = orderId });
        }
    }

    /*
     * Pagina la care Stripe redirecționează utilizatorul după plată.
     *
     * Important:
     * Nu schimbăm aici statusul comenzii în Paid.
     * Confirmarea reală se face prin webhook.
     */
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Success(
        int orderId,
        string? session_id)
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            var returnUrl =
                $"{Request.Path}{Request.QueryString}";

            return RedirectToPage(
                "/Account/Login",
                new
                {
                    area = "Identity",
                    returnUrl
                });
        }

        var order = await _orderService.GetUserOrderByIdAsync(
            orderId,
            userId);

        if (order is null)
        {
            return NotFound();
        }

        ViewBag.SessionId = session_id;

        return View(order);
    }

    /*
     * Pagina la care Stripe redirecționează utilizatorul
     * dacă anulează plata.
     */
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Cancel(int orderId)
    {
        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(userId))
        {
            var returnUrl =
                $"{Request.Path}{Request.QueryString}";

            return RedirectToPage(
                "/Account/Login",
                new
                {
                    area = "Identity",
                    returnUrl
                });
        }

        var order = await _orderService.GetUserOrderByIdAsync(
            orderId,
            userId);

        if (order is null)
        {
            return NotFound();
        }

        return View(order);
    }

    /*
     * Webhook Stripe.
     *
     * Stripe trimite aici evenimentele de plată.
     * Endpoint-ul nu folosește autentificarea aplicației,
     * deoarece request-ul vine de la Stripe.
     */
    [AllowAnonymous]
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Webhook()
    {
        var webhookSecret =
            HttpContext.RequestServices
                .GetRequiredService<IConfiguration>()
                ["Stripe:WebhookSecret"];

        if (string.IsNullOrWhiteSpace(webhookSecret))
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                "Stripe:WebhookSecret nu este configurat.");
        }

        var json = await new StreamReader(
            HttpContext.Request.Body)
            .ReadToEndAsync();

        var stripeSignature =
            Request.Headers["Stripe-Signature"]
                .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(stripeSignature))
        {
            return BadRequest(
                "Header-ul Stripe-Signature lipsește.");
        }

        Event stripeEvent;

        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                json,
                stripeSignature,
                webhookSecret);
        }
        catch (StripeException)
        {
            return BadRequest(
                "Semnătura webhook-ului Stripe este invalidă.");
        }
        catch (Exception)
        {
            return BadRequest(
                "Webhook-ul Stripe nu a putut fi procesat.");
        }

        switch (stripeEvent.Type)
        {
            case "checkout.session.completed":
            case "checkout.session.async_payment_succeeded":
                {
                    var session =
                        stripeEvent.Data.Object
                        as Stripe.Checkout.Session;

                    if (session is null)
                    {
                        return BadRequest(
                            "Obiectul Checkout Session lipsește.");
                    }

                    var orderId =
                        GetOrderIdFromSession(session);

                    if (orderId is null)
                    {
                        return BadRequest(
                            "ID-ul comenzii nu a fost găsit.");
                    }

                    await _paymentService.MarkAsPaidAsync(
                        orderId.Value,
                        session.Id,
                        session.PaymentIntentId);

                    break;
                }

            case "checkout.session.async_payment_failed":
                {
                    var failedSession =
                        stripeEvent.Data.Object
                        as Stripe.Checkout.Session;

                    if (failedSession is null)
                    {
                        return BadRequest(
                            "Obiectul Checkout Session lipsește.");
                    }

                    var failedOrderId =
                        GetOrderIdFromSession(failedSession);

                    if (failedOrderId is not null)
                    {
                        await _paymentService.MarkAsFailedAsync(
                            failedOrderId.Value);
                    }

                    break;
                }

            default:
                // Ignorăm evenimentele Stripe pe care nu le folosim.
                break;
        }

        return Ok();
    }

    [HttpGet]
    public IActionResult Error()
    {
        return View();
    }

    private static int? GetOrderIdFromSession(
        Stripe.Checkout.Session session)
    {
        if (session.Metadata is not null &&
            session.Metadata.TryGetValue(
                "order_id",
                out var metadataOrderId) &&
            int.TryParse(
                metadataOrderId,
                out var parsedMetadataId))
        {
            return parsedMetadataId;
        }

        if (int.TryParse(
                session.ClientReferenceId,
                out var parsedReferenceId))
        {
            return parsedReferenceId;
        }

        return null;
    }
}