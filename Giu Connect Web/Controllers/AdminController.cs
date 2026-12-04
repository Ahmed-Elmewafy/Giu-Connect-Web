using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    public class AdminController : Controller
    {
        private readonly GiuConnectContext _context;

        public AdminController(GiuConnectContext context)
        {
            _context = context;
        }

        private bool IsAdmin() =>
            (HttpContext.Session.GetString("Roles") ?? "").Split(',').Contains("SystemAdmin");

        // 1. View all users & inspect complete details of any person (Requirement d & e)
        public async Task<IActionResult> Users(int? selectedPersonId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            int? currentAdminId = HttpContext.Session.GetInt32("PersonId");

            ViewBag.AllUsers = await _context.People
                .Where(p => p.PersonId != currentAdminId)
                .OrderBy(p => p.PersonId)
                .ToListAsync();
            if (selectedPersonId.HasValue)
            {
                // Call Milestone 2 TVF: ViewPersonInfo(@person_id)
                var dt = new DataTable();
                var conn = (SqlConnection)_context.Database.GetDbConnection();
                if (conn.State != ConnectionState.Open) await conn.OpenAsync();
                using var cmd = new SqlCommand("SELECT * FROM dbo.ViewPersonInfo(@id)", conn);
                cmd.Parameters.AddWithValue("@id", selectedPersonId.Value);
                using var reader = await cmd.ExecuteReaderAsync();
                dt.Load(reader);

                ViewBag.PersonDetails = dt;
            }

            return View();
        }

        // 2. Activate, deactivate, or suspend a person's account (Requirement e)
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int personId, string accountStatus)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (!await _context.People.AnyAsync(p => p.PersonId == personId))
            {
                TempData["Error"] = "Status update failed: Person ID does not exist.";
                return RedirectToAction("Users");
            }

            // Call Milestone 2 Procedure: UpdateAccountStatus
            await _context.Database.ExecuteSqlRawAsync(
                "EXEC UpdateAccountStatus @p0, @p1", personId, accountStatus);

            TempData["Success"] = $"Account status updated to '{accountStatus}'.";
            return RedirectToAction("Users", new { selectedPersonId = personId });
        }

        // 3. Page to create Student, GIU Academic, Partner Professor, or Company Rep (Requirement b)
        [HttpGet]
        public async Task<IActionResult> CreateUser()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            ViewBag.Programs = await _context.Programs.ToListAsync();
            ViewBag.Departments = await _context.Departments.ToListAsync();
            ViewBag.PartnerDepartments = await _context.PartnerDepartments.ToListAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddStudent(string fullName, string email, string phone, string studentNo, int currentSemester, decimal gpa, string languageLevel, string? cv, int programId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (await _context.People.AnyAsync(p => p.Email == email || p.Phone == phone) ||
                await _context.Students.AnyAsync(s => s.StudentNo == studentNo))
            {
                TempData["Error"] = "Failed to add student: Email, Phone, or Student Number already exists. Use unique values.";
                return RedirectToAction("CreateUser");
            }
            if (currentSemester <= 0 || gpa < 0.70m || gpa > 5.00m)
            {
                TempData["Error"] = "Failed to add student: Semester must be > 0 and GPA must be between 0.70 and 5.00.";
                return RedirectToAction("CreateUser");
            }

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC AddStudent @p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8",
                fullName, email, phone, studentNo, currentSemester, gpa, languageLevel, (object?)cv ?? DBNull.Value, programId);

            TempData["Success"] = "Student added successfully!";
            return RedirectToAction("CreateUser");
        }

        [HttpPost]
        public async Task<IActionResult> AddGIUAcademic(string fullName, string email, string phone, string academicRank, int deptId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (await _context.People.AnyAsync(p => p.Email == email || p.Phone == phone))
            {
                TempData["Error"] = "Failed to add GIU Academic: Email or Phone already exists. Use unique values.";
                return RedirectToAction("CreateUser");
            }

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC AddGIUAcademic @p0, @p1, @p2, @p3, @p4",
                fullName, email, phone, academicRank, deptId);

            TempData["Success"] = "GIU Academic added successfully!";
            return RedirectToAction("CreateUser");
        }

        [HttpPost]
        public async Task<IActionResult> AddPartnerProfessor(string fullName, string email, string phone, string title, int pdeptId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (await _context.People.AnyAsync(p => p.Email == email || p.Phone == phone))
            {
                TempData["Error"] = "Failed to add Partner Professor: Email or Phone already exists. Use unique values.";
                return RedirectToAction("CreateUser");
            }

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC AddPartnerProfessor @p0, @p1, @p2, @p3, @p4",
                fullName, email, phone, title, pdeptId);

            TempData["Success"] = "Partner Professor added successfully!";
            return RedirectToAction("CreateUser");
        }

        [HttpPost]
        public async Task<IActionResult> AddCompanyRep(string fullName, string email, string phone, string companyName, string sector, string position, string location)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (await _context.People.AnyAsync(p => p.Email == email || p.Phone == phone))
            {
                TempData["Error"] = "Failed to add Company Representative: Email or Phone already exists. Use unique values.";
                return RedirectToAction("CreateUser");
            }

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC AddCompanyRep @p0, @p1, @p2, @p3, @p4, @p5, @p6",
                fullName, email, phone, companyName, sector, position, location);

            TempData["Success"] = "Company Representative added successfully!";
            return RedirectToAction("CreateUser");
        }
    }
}