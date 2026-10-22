using EduPlan.Models;
using EduPlan.Models.Enums;

namespace EduPlan.Services.Interfaces;

public interface IOrderService
{
    Task<Order?> CreatePendingOrderAsync(
        string userId,
        IEnumerable<int> materialIds);

    Task<List<Order>> GetUserOrdersAsync(
        string userId);

    Task<Order?> GetUserOrderByIdAsync(
        int orderId,
        string userId);

    Task<Order?> GetByIdAsync(
        int orderId);

    Task<bool> MarkAsPaidAsync(
        int orderId);

    Task<bool> MarkAsFailedAsync(
        int orderId);

    Task<bool> CancelAsync(
        int orderId,
        string userId);

    Task<bool> UserOwnsMaterialAsync(
        string userId,
        int materialId);

    Task<OrderStatus?> GetStatusAsync(
        int orderId);
}