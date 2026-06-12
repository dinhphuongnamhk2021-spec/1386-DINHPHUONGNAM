using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webanhang.Models;

namespace webanhang.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MessageApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public MessageApiController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // GET api/message/{orderId} - Lấy lịch sử tin nhắn theo đơn hàng (hoặc general chat nếu orderId = 0)
        [HttpGet("{orderId:int}")]
        public async Task<IActionResult> GetMessages(int orderId, [FromQuery] string? userId = null)
        {
            var currentUserId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            var messagesQuery = _db.Messages.AsQueryable();

            if (orderId == 0)
            {
                // General Chat
                string targetUserId;
                if (isAdmin)
                {
                    // Admin may optionally pass a userId query param to view a specific conversation.
                    // If omitted, we return all general chat messages (admin can filter client‑side).
                    if (!string.IsNullOrEmpty(userId))
                    {
                        targetUserId = userId;
                        messagesQuery = messagesQuery.Where(m => m.OrderId == null && (m.SenderId == targetUserId || m.ReceiverId == targetUserId));
                    }
                    else
                    {
                        // Return all general chat messages for admin view.
                        messagesQuery = messagesQuery.Where(m => m.OrderId == null);
                    }
                }
                else
                {
                    targetUserId = currentUserId!;
                    messagesQuery = messagesQuery.Where(m => m.OrderId == null && (m.SenderId == targetUserId || m.ReceiverId == targetUserId));
                }
            }
            else
            {
                var order = await _db.Orders.FindAsync(orderId);
                if (order == null) return NotFound(new { error = "Đơn hàng không tồn tại." });

                if (order.CustomerId != currentUserId && !isAdmin)
                    return Forbid();

                messagesQuery = messagesQuery.Where(m => m.OrderId == orderId);
            }

            var messagesList = await messagesQuery.OrderBy(m => m.SentAt).ToListAsync();

            // Đánh dấu đã đọc cho người nhận hiện tại
            var unread = messagesList.Where(m => m.ReceiverId == currentUserId && !m.IsRead).ToList();
            if (unread.Any())
            {
                unread.ForEach(m => m.IsRead = true);
                await _db.SaveChangesAsync();
            }

            // Lấy trước thông tin User và Admin Role để map trong bộ nhớ, tránh query tuần tự (N+1)
            var senderIds = messagesList.Select(m => m.SenderId).Distinct().ToList();
            
            var usersMap = await _db.Users
                .Where(u => senderIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName ?? u.UserName ?? "Người dùng");

            var adminUserIds = await _db.UserRoles
                .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
                .Where(x => senderIds.Contains(x.UserId) && x.Name == "Admin")
                .Select(x => x.UserId)
                .ToListAsync();

            var messages = messagesList.Select(m => new
            {
                m.Id,
                m.SenderId,
                m.ReceiverId,
                m.Content,
                SentAt = m.SentAt.ToString("HH:mm dd/MM/yyyy"),
                m.IsRead,
                SenderName = usersMap.ContainsKey(m.SenderId) ? usersMap[m.SenderId] : "Người dùng",
                IsAdmin = adminUserIds.Contains(m.SenderId)
            }).ToList();

            return Ok(messages);
        }

        // POST api/message - Gửi tin nhắn mới
        [HttpPost]
        public async Task<IActionResult> SendMessage([FromBody] SendMessageRequest req)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var userId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            string receiverId;
            int? dbOrderId = req.OrderId == 0 ? null : req.OrderId;

            // Lấy danh sách ID của Admin
            var adminRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");
            string adminUserId = null;
            if (adminRole != null)
            {
                var adminUserRole = await _db.UserRoles.FirstOrDefaultAsync(ur => ur.RoleId == adminRole.Id);
                adminUserId = adminUserRole?.UserId;
            }

            if (req.OrderId == 0)
            {
                // General Chat
                if (isAdmin)
                {
                    // Admin sending to general chat; no specific receiver needed
                    receiverId = null;
                }
                else
                {
                    receiverId = adminUserId ?? userId!;
                }
            }
            else
            {
                // Order Chat
                var order = await _db.Orders.FindAsync(req.OrderId);
                if (order == null) return NotFound(new { error = "Đơn hàng không tồn tại." });

                if (order.CustomerId != userId && !isAdmin)
                    return Forbid();

                if (isAdmin)
                {
                    receiverId = order.CustomerId;
                }
                else
                {
                    receiverId = adminUserId ?? order.CustomerId;
                }
            }

            var message = new Message
            {
                SenderId = userId!,
                ReceiverId = receiverId,
                OrderId = dbOrderId,
                Content = req.Content.Trim(),
                SentAt = DateTime.UtcNow,
                IsRead = false
            };
            _db.Messages.Add(message);
            await _db.SaveChangesAsync();

            var sender = await _db.Users.FindAsync(userId);

            return Ok(new
            {
                message.Id,
                message.SenderId,
                message.ReceiverId,
                message.Content,
                SentAt = message.SentAt.ToString("HH:mm dd/MM/yyyy"),
                message.IsRead,
                SenderName = sender?.FullName ?? sender?.UserName ?? "Người dùng",
                IsAdmin = isAdmin
            });
        }

        // GET api/message/unread-count - Số tin chưa đọc
        [HttpGet("unread-count")]
        public async Task<IActionResult> UnreadCount()
        {
            var userId = _userManager.GetUserId(User);
            var count = await _db.Messages
                .CountAsync(m => m.ReceiverId == userId && !m.IsRead);
            return Ok(new { count });
        }

        // GET api/message/conversations - Lấy danh sách các cuộc trò chuyện (chỉ dành cho Admin)
        [HttpGet("conversations")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetConversations()
        {
            var currentUserId = _userManager.GetUserId(User);

            // Lấy tất cả tin nhắn hỗ trợ chung (OrderId == null)
            var messages = await _db.Messages
                .Where(m => m.OrderId == null)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            // Nhóm theo người dùng (người không phải Admin)
            var adminRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == "Admin");
            var adminUserIds = adminRole != null 
                ? await _db.UserRoles.Where(ur => ur.RoleId == adminRole.Id).Select(ur => ur.UserId).ToListAsync()
                : new List<string>();

            var conversations = messages
                .Select(m => new {
                    UserId = adminUserIds.Contains(m.SenderId) ? m.ReceiverId : m.SenderId,
                    m.Content,
                    m.SentAt,
                    m.IsRead,
                    m.SenderId,
                    m.ReceiverId
                })
                .GroupBy(c => c.UserId)
                .Select(g => new
                {
                    UserId = g.Key,
                    LastMessage = g.First().Content,
                    SentAt = g.First().SentAt.ToString("HH:mm dd/MM/yyyy"),
                    UnreadCount = g.Count(m => m.ReceiverId == currentUserId && !m.IsRead),
                    UserName = _db.Users.Where(u => u.Id == g.Key).Select(u => u.FullName ?? u.UserName).FirstOrDefault() ?? "Khách hàng"
                })
                .ToList();

            return Ok(conversations);
        }

        // PUT api/message/mark-read/{orderId} - Đánh dấu đã đọc
        [HttpPut("mark-read/{orderId:int}")]
        public async Task<IActionResult> MarkRead(int orderId, [FromQuery] string? userId = null)
        {
            var currentUserId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole("Admin");

            List<Message> msgs;
            if (orderId == 0)
            {
                if (isAdmin)
                {
                    if (string.IsNullOrEmpty(userId)) return BadRequest();
                    msgs = await _db.Messages
                        .Where(m => m.OrderId == null && m.SenderId == userId && m.ReceiverId == currentUserId && !m.IsRead)
                        .ToListAsync();
                }
                else
                {
                    msgs = await _db.Messages
                        .Where(m => m.OrderId == null && m.ReceiverId == currentUserId && !m.IsRead)
                        .ToListAsync();
                }
            }
            else
            {
                msgs = await _db.Messages
                    .Where(m => m.OrderId == orderId && m.ReceiverId == currentUserId && !m.IsRead)
                    .ToListAsync();
            }

            msgs.ForEach(m => m.IsRead = true);
            await _db.SaveChangesAsync();
            return Ok(new { marked = msgs.Count });
        }
    }

    public class SendMessageRequest
    {
        public int OrderId { get; set; }
        public string Content { get; set; } = string.Empty;
        public string? TargetUserId { get; set; }
    }
}
