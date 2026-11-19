using EduPlan.Data;
using EduPlan.Models;
using EduPlan.Models.Enums;
using EduPlan.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EduPlan.Services;

public class OrderService : IOrderService
{
    private readonly ApplicationDbContext _context;
    private readonly IDiscountService _discountService;

    public OrderService(
        ApplicationDbContext context,
        IDiscountService discountService)
    {
        _context = context;
        _discountService = discountService;
    }

    public async Task<Order?> CreatePendingOrderAsync(
     string userId,
     IEnumerable<int> materialIds)
    {
        var requestedIds = materialIds
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        if (requestedIds.Count == 0)
        {
            return null;
        }

        var materials = await _context.Materials
            .Where(material =>
                requestedIds.Contains(material.Id) &&
                material.IsActive)
            .ToListAsync();

        if (materials.Count != requestedIds.Count)
        {
            return null;
        }

        var alreadyPurchasedIds = await _context.OrderItems
            .Where(item =>
                item.Order != null &&
                item.Order.UserId == userId &&
                item.Order.Status == OrderStatus.Paid)
            .Select(item => item.MaterialId)
            .Distinct()
            .ToListAsync();

        var materialsToOrder = materials
            .Where(material =>
                !alreadyPurchasedIds.Contains(material.Id))
            .ToList();

        if (materialsToOrder.Count == 0)
        {
            return null;
        }

        var user = await _context.Users
            .FirstOrDefaultAsync(item => item.Id == userId);

        if (user is null)
        {
            return null;
        }

        var discount = await _discountService
            .GetApplicableAsync(user, DateTime.UtcNow);

        var executionStrategy =
            _context.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var order = new Order
                {
                    UserId = userId,
                    Status = OrderStatus.Pending,
                    CreatedAt = DateTime.UtcNow,
                    DiscountId = discount?.Id
                };

                foreach (var material in materialsToOrder)
                {
                    var originalPrice = material.Price;
                    var price = discount is null
                        ? originalPrice
                        : Math.Round(
                            originalPrice *
                                (1m - discount.Percentage / 100m),
                            2,
                            MidpointRounding.AwayFromZero);

                    order.OrderItems.Add(new OrderItem
                    {
                        MaterialId = material.Id,
                        OriginalPrice = originalPrice,
                        Price = price
                    });

                    order.DiscountAmount += originalPrice - price;
                }

                _context.Orders.Add(order);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return order;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }

    public async Task<List<Order>> GetUserOrdersAsync(string userId)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(order => order.OrderItems)
                .ThenInclude(item => item.Material)
            .Include(order => order.Payment)
            .Include(order => order.PaymentHistory)
            .Include(order => order.Discount)
            .Where(order => order.UserId == userId)
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync();
    }

    public async Task<Order?> GetUserOrderByIdAsync(
        int orderId,
        string userId)
    {
        return await _context.Orders
            .AsNoTracking()
            .Include(order => order.OrderItems)
                .ThenInclude(item => item.Material)
            .Include(order => order.Payment)
            .Include(order => order.PaymentHistory)
            .Include(order => order.Discount)
            .FirstOrDefaultAsync(order =>
                order.Id == orderId &&
                order.UserId == userId);
    }

    public async Task<Order?> GetByIdAsync(int orderId)
    {
        return await _context.Orders
            .Include(order => order.OrderItems)
                .ThenInclude(item => item.Material)
            .Include(order => order.Payment)
            .Include(order => order.PaymentHistory)
            .Include(order => order.Discount)
            .FirstOrDefaultAsync(order =>
                order.Id == orderId);
    }


    public async Task<bool> MarkAsPaidAsync(int orderId)
    {
        var order = await _context.Orders
            .Include(item => item.Payment)
            .Include(item => item.OrderItems)
            .FirstOrDefaultAsync(item => item.Id == orderId);

        if (order is null)
        {
            return false;
        }

        if (order.Status == OrderStatus.Paid &&
            order.Payment?.Status == PaymentStatus.Paid)
        {
            return true;
        }

        var now = DateTime.UtcNow;
        var amount = order.OrderItems.Sum(item => item.Price);

        var executionStrategy =
            _context.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                order.Status = OrderStatus.Paid;
                order.PaidAt = now;

                if (order.Payment is null)
                {
                    order.Payment = new Payment
                    {
                        OrderId = order.Id,
                        Currency = "RON",
                        Status = PaymentStatus.Paid,
                        CreatedAt = now,
                        PaidAt = now
                    };

                    _context.Payments.Add(order.Payment);
                    await _context.SaveChangesAsync();
                }
                else
                {
                    order.Payment.Status = PaymentStatus.Paid;
                    order.Payment.PaidAt = now;
                }

                _context.PaymentHistories.Add(new PaymentHistory
                {
                    OrderId = order.Id,
                    PaymentId = order.Payment.Id,
                    Amount = amount,
                    Currency = order.Payment.Currency,
                    Status = PaymentStatus.Paid,
                    EventType = "approved_by_admin",
                    CreatedAt = now,
                    PaidAt = now
                });

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });
    }

    public async Task<bool> MarkAsFailedAsync(int orderId)
    {
        var order = await _context.Orders
            .Include(item => item.Payment)
            .FirstOrDefaultAsync(item => item.Id == orderId);

        if (order is null)
        {
            return false;
        }

        order.Status = OrderStatus.Failed;

        if (order.Payment is not null)
        {
            order.Payment.Status = PaymentStatus.Failed;

            order.Payment.History.Add(new PaymentHistory
            {
                OrderId = order.Id,
                PaymentId = order.Payment.Id,
                Amount = order.OrderItems.Sum(item => item.Price),
                Currency = order.Payment.Currency,
                Status = PaymentStatus.Failed,
                EventType = "failed",
                CreatedAt = DateTime.UtcNow
            });
        }

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> CancelAsync(
        int orderId,
        string userId)
    {
        var order = await _context.Orders
            .FirstOrDefaultAsync(item =>
                item.Id == orderId &&
                item.UserId == userId);

        if (order is null ||
            order.Status != OrderStatus.Pending)
        {
            return false;
        }

        order.Status = OrderStatus.Cancelled;

        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> UserOwnsMaterialAsync(
    string userId,
    int materialId)
    {
        return await _context.OrderItems
            .AnyAsync(item =>
                item.MaterialId == materialId &&
                item.Order != null &&
                item.Order.UserId == userId &&
                item.Order.Status ==
                    Models.Enums.OrderStatus.Paid);
    }

    public async Task<OrderStatus?> GetStatusAsync(int orderId)
    {
        var order = await _context.Orders
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == orderId);

        return order?.Status;
    }
}

