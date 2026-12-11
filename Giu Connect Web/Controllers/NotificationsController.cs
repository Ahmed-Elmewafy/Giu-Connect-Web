using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    // Component 5 - Notifications (b): every user can view their notifications and mark them as read.
    public class NotificationsController : PortalController
    {
        public NotificationsController(GiuConnectContext context) : base(context)
        {
        }

        // ViewMyNotifications(@recipient_id, @unread_only) and GetUnreadCount(@recipient_id)
        public async Task<IActionResult> Index(bool unreadOnly = false)
        {
            if (CurrentPersonId is not int me) return RedirectToAction("Login", "Account");

            ViewBag.UnreadOnly = unreadOnly;
            var (table, error) = await TryQueryAsync(
                "SELECT * FROM dbo.ViewMyNotifications(@id, @unread) ORDER BY [timestamp] DESC",
                "Could not load your notifications",
                new SqlParameter("@id", me), new SqlParameter("@unread", unreadOnly));
            ViewBag.Notifications = table;
            ViewBag.Error = error;

            var (count, _) = await TryQueryAsync("SELECT dbo.GetUnreadCount(@id) AS unread", "Could not count unread notifications",
                new SqlParameter("@id", me));
            ViewBag.UnreadCount = count != null && count.Rows.Count > 0 && count.Rows[0][0] is int n ? n : (int?)null;
            return View();
        }

        // MarkNotificationRead(@notif_id, @recipient_id)
        [HttpPost]
        public async Task<IActionResult> MarkRead(int notifId, bool unreadOnly = false)
        {
            if (CurrentPersonId is not int me) return RedirectToAction("Login", "Account");

            if (await CallProcedureAsync("MarkNotificationRead", "Could not mark the notification as read",
                    ("notif_id", notifId), ("recipient_id", me)) is (true, var message))
            {
                Succeed("Notification marked as read.", message);
            }
            return RedirectToAction("Index", new { unreadOnly });
        }

        // MarkAllNotificationsRead(@recipient_id)
        [HttpPost]
        public async Task<IActionResult> MarkAllRead(bool unreadOnly = false)
        {
            if (CurrentPersonId is not int me) return RedirectToAction("Login", "Account");

            if (await CallProcedureAsync("MarkAllNotificationsRead", "Could not mark your notifications as read",
                    ("recipient_id", me)) is (true, var message))
            {
                Succeed("All notifications marked as read.", message);
            }
            return RedirectToAction("Index", new { unreadOnly });
        }
    }
}
