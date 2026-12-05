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

            // The dashboard is also the profile page: account details and picture for everyone except
            // System Admins, plus the student profile (ViewMyProfile) for students.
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
                    ViewBag.Student = await _context.Students.AsNoTracking().FirstOrDefaultAsync(s => s.PersonId == me);
                    ViewBag.Courses = await _context.Courses.AsNoTracking().OrderBy(c => c.Code).ToListAsync();
                    ViewBag.Skills = await _context.Skills.AsNoTracking().OrderBy(s => s.Name).ToListAsync();

                    // ViewMyFields(@person_id) and the student's interests
                    var (fields, _) = await TryQueryAsync("SELECT * FROM dbo.ViewMyFields(@id)", "Could not load your fields", new SqlParameter("@id", me));
                    ViewBag.MyFields = fields?.Rows.Cast<DataRow>().Select(r => r[0]?.ToString() ?? "").Where(n => n != "").ToList();
                    ViewBag.Interests = await _context.StudentInterests.AsNoTracking().Where(i => i.PersonId == me)
                        .OrderBy(i => i.Interest).Select(i => i.Interest).ToListAsync();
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
