using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using webanhang.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace webanhang.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly ApplicationDbContext _db;

        public ChatHub(ApplicationDbContext db)
        {
            _db = db;
        }

        // Tham gia nhóm chat theo OrderId (hoặc General Chat nếu orderId = 0)
        public async Task JoinOrderChat(int orderId, string? targetUserId = null)
        {
            var userId = Context.UserIdentifier;
            var isAdmin = Context.User!.IsInRole("Admin");

            if (orderId == 0)
            {
                // General Chat: both admin and users join the same group
                await Groups.AddToGroupAsync(Context.ConnectionId, "general");
            }
            else
            {
                var order = await _db.Orders.FindAsync(orderId);
                if (order == null) return;

                // Chỉ cho phép buyer của đơn hoặc Admin tham gia
                if (order.CustomerId != userId && !isAdmin) return;

                await Groups.AddToGroupAsync(Context.ConnectionId, $"order_{orderId}");
            }
        }

        // Gửi tin nhắn
        public async Task SendMessage(int orderId, string content, string? targetUserId = null)
        {
            var userId = Context.UserIdentifier;
            if (string.IsNullOrWhiteSpace(content) || content.Length > 2000) return;

            var isAdmin = Context.User!.IsInRole("Admin");

            // Lấy danh sách ID của Admin
            var adminUsers = await _db.Users
                .Where(u => _db.UserRoles
                    .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
                    .Any(x => x.UserId == u.Id && x.Name == "Admin"))
                .Select(u => u.Id)
                .ToListAsync();

            string? receiverId = null;
            string groupName;
            int? dbOrderId = orderId == 0 ? null : orderId;

            if (orderId == 0)
            {
                // General Chat: broadcast to shared group
                receiverId = null; // No specific receiver
                groupName = "general";
            }
            else
            {
                // Order Chat
                var order = await _db.Orders.FindAsync(orderId);
                if (order == null) return;

                if (order.CustomerId != userId && !isAdmin) return;

                if (isAdmin)
                {
                    receiverId = order.CustomerId;
                }
                else
                {
                    receiverId = adminUsers.FirstOrDefault() ?? order.CustomerId;
                }
                groupName = $"order_{orderId}";
            }

            var sender = await _db.Users.FindAsync(userId);

            var message = new Message
            {
                SenderId = userId!,
                ReceiverId = receiverId,
                OrderId = dbOrderId,
                Content = content.Trim(),
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            _db.Messages.Add(message);
            await _db.SaveChangesAsync();

            // Broadcast to the appropriate group
            await Clients.Group(groupName).SendAsync("ReceiveMessage", new
            {
                id = message.Id,
                senderId = userId,
                senderName = sender?.FullName ?? sender?.UserName ?? "Người dùng",
                isAdmin,
                content = message.Content,
                sentAt = message.SentAt.ToString("HH:mm dd/MM/yyyy"),
                orderId
            });

            // If the message is from a user (not admin) in general chat, notify admins
            if (!isAdmin && orderId == 0)
            {
                await Clients.Group("AdminGroup").SendAsync("NewMessageNotification", new
                {
                    orderId,
                    senderId = userId,
                    senderName = sender?.FullName ?? "Khách hàng"
                });
            }
        }

        public override async Task OnConnectedAsync()
        {
            var isAdmin = Context.User!.IsInRole("Admin");
            if (isAdmin)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "AdminGroup");
            }
            await base.OnConnectedAsync();
        }
    }
}
