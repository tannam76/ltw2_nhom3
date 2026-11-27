using CourseManagement.Data;
using CourseManagement.DTOs.Commerce;
using CourseManagement.Extensions;
using CourseManagement.Models;
using CourseManagement.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CourseManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentsController(AppDbContext db, IPaymentService paymentService) : ControllerBase
{
    [Authorize]
    [HttpGet("my")]
    public async Task<ActionResult<IEnumerable<PaymentDto>>> GetMyPayments(CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        var payments = await db.Payments
            .AsNoTracking()
            .Include(p => p.Order)
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PaymentDto
            {
                Id = p.Id,
                OrderId = p.OrderId,
                OrderCode = p.Order.OrderCode,
                TransactionCode = p.TransactionCode,
                Provider = p.Provider,
                Amount = p.Amount,
                Currency = p.Currency,
                Status = p.Status.ToString(),
                PaymentUrl = p.PaymentUrl,
                PaidAt = p.PaidAt,
                CreatedAt = p.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(payments);
    }

    [Authorize]
    [HttpPost("create")]
    public async Task<ActionResult<PaymentIntentResultDto>> CreatePayment(
        [FromBody] CreatePaymentRequestDto dto,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == dto.OrderId, cancellationToken);
        if (order is null)
            return NotFound(new { message = "Đơn hàng không tồn tại." });

        if (!User.IsAdmin() && order.UserId != User.GetUserId())
            return Forbid();

        var result = await paymentService.CreatePaymentIntentAsync(order, dto.ReturnUrl, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Sandbox confirmation endpoint for testing checkout flows when no real PayOS/VNPay merchant key is configured.
    /// Computes valid HMAC signature on the backend for the user's own pending order and triggers webhook processing.
    /// </summary>
    [Authorize]
    [HttpPost("sandbox/confirm")]
    public async Task<ActionResult<OrderDto>> ConfirmSandboxPayment(
        [FromBody] SandboxConfirmPaymentDto dto,
        CancellationToken cancellationToken)
    {
        if (!paymentService.IsSandboxMode)
            return BadRequest(new { message = "Endpoint Sandbox chỉ khả dụng trong chế độ thử nghiệm." });

        var order = await db.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OrderCode == dto.OrderCode, cancellationToken);

        if (order is null)
            return NotFound(new { message = "Đơn hàng không tồn tại." });

        if (!User.IsAdmin() && order.UserId != User.GetUserId())
            return Forbid();

        var status = dto.Succeed ? "Succeeded" : "Failed";
        var signature = paymentService.ComputeWebhookSignature(order.OrderCode, dto.TransactionCode, order.TotalAmount, status);

        var webhook = new PaymentWebhookDto
        {
            OrderCode = order.OrderCode,
            TransactionCode = dto.TransactionCode,
            Amount = order.TotalAmount,
            Status = status,
            Signature = signature,
            IdempotencyKey = dto.IdempotencyKey,
            Provider = "Sandbox"
        };

        var updatedOrder = await paymentService.ProcessWebhookAsync(webhook, "sandbox-confirm", cancellationToken);
        return Ok(updatedOrder);
    }

    /// <summary>
    /// Payment gateway webhook callback. Strictly verifies HMAC signature, order code, amount, and idempotency.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("webhook")]
    public async Task<ActionResult<OrderDto>> Webhook(
        [FromBody] PaymentWebhookDto webhook,
        CancellationToken cancellationToken)
    {
        var rawPayload = System.Text.Json.JsonSerializer.Serialize(webhook);
        var updatedOrder = await paymentService.ProcessWebhookAsync(webhook, rawPayload, cancellationToken);
        return Ok(updatedOrder);
    }
}
