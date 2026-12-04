using Giu_Connect_Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Diagnostics;

namespace Giu_Connect_Web.Controllers
{
    public class HomeController : PortalController
    {
        public HomeController(GiuConnectContext context) : base(context)
        {
        }

        public async Task<IActionResult> Index()
        {
            if (CurrentPersonId is not int me)
            {
                return RedirectToAction("Login", "Account");
            }

            // GetUnreadCount(@recipient_id) for the "You have new messages" panel next to the welcome
            var (count, error) = await TryQueryAsync("SELECT dbo.GetUnreadCount(@id) AS unread",
                "Could not check for new messages", new SqlParameter("@id", me));
            ViewBag.UnreadCount = count != null && count.Rows.Count > 0 && count.Rows[0][0] is int n ? n : (int?)null;
            ViewBag.UnreadError = error;
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
