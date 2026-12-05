using System.Data;
using Giu_Connect_Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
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

            // Compact dashboard summary: account details for everyone except System Admins,
            // plus headline student/company info. Full details and edits live on Account/Profile.
            if (!IsAdmin())
            {
                var person = await _context.People.AsNoTracking().FirstOrDefaultAsync(p => p.PersonId == me);
                if (person == null) return RedirectToAction("Logout", "Account");
                ViewBag.Person = person;

                if (HasRole("Student"))
                {
                    var (profile, profileError) = await TryQueryAsync("SELECT * FROM dbo.ViewMyProfile(@id)",
                        "Could not load your student profile", new SqlParameter("@id", me));
                    ViewBag.Profile = profile;
                    ViewBag.ProfileError = profileError;
                }
                if (HasRole("CompanyRep"))
                {
                    ViewBag.Company = await _context.CompanyReps.AsNoTracking().FirstOrDefaultAsync(c => c.PersonId == me);
                }
            }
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
