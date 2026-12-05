using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models; // Check your Models folder namespace

namespace Giu_Connect_Web.Controllers
{
    public class AccountController : PortalController
    {
        private readonly IWebHostEnvironment _env;

        public AccountController(GiuConnectContext context, IWebHostEnvironment env) : base(context)
        {
            _env = env;
        }

        // GET: /Account/Login
        [HttpGet]
        public IActionResult Login() => View();

        // POST: /Account/Login
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Login failed: Please enter your email and password.";
                return View();
            }

            var dt = new DataTable();
            var conn = (SqlConnection)_context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open) await conn.OpenAsync();
            using (var cmd = new SqlCommand("AuthenticateUser", conn) { CommandType = CommandType.StoredProcedure })
            {
                cmd.Parameters.AddWithValue("@email", email.Trim());
                cmd.Parameters.AddWithValue("@password", password);
                using var reader = await cmd.ExecuteReaderAsync();
                dt.Load(reader);
            }

            if (dt.Rows.Count == 0)
            {
                TempData["Error"] = "Login failed: Invalid email or password. Please check your credentials and try again.";
                return View();
            }

            var row = dt.Rows[0];
            var accountStatus = row["account_status"]?.ToString() ?? "";
            if (accountStatus != "Active")
            {
                TempData["Error"] = $"Login blocked: Your account status is '{accountStatus}'. Contact a System Admin to activate it.";
                return View();
            }

            var roles = new List<string>();
            bool HasFlag(string col) => row[col] != DBNull.Value && Convert.ToInt32(row[col]) == 1;
            if (HasFlag("IsStudent")) roles.Add("Student");
            if (HasFlag("IsGIUAcademic")) roles.Add("GIUAcademic");
            if (HasFlag("IsPartnerProfessor")) roles.Add("PartnerProfessor");
            if (HasFlag("IsCompanyRep")) roles.Add("CompanyRep");
            if (HasFlag("IsTopicProvider")) roles.Add("TopicProvider");
            if (HasFlag("IsInterviewer")) roles.Add("Interviewer");
            if (HasFlag("IsSystemAdmin")) roles.Add("SystemAdmin");

            // Save user info in Session
            HttpContext.Session.SetInt32("PersonId", Convert.ToInt32(row["person_id"]));
            HttpContext.Session.SetString("FullName", row["full_name"]?.ToString() ?? "");
            HttpContext.Session.SetString("ProfilePic", row["profile_picture"] == DBNull.Value ? "" : row["profile_picture"].ToString()!);
            HttpContext.Session.SetString("Roles", string.Join(",", roles));

            return RedirectToAction("Index", "Home");
        }

        // GET: /Account/RegisterAdmin
        [HttpGet]
        public IActionResult RegisterAdmin() => View();

        // POST: /Account/RegisterAdmin
        [HttpPost]
        public async Task<IActionResult> RegisterAdmin(string fullName, string email, string phone, string password)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Registration failed: All fields are required. Please fill in every field.";
                return View();
            }

            if (await _context.People.AnyAsync(p => p.Email == email))
            {
                TempData["Error"] = "Registration failed: Email is already in use. Please enter a different email address.";
                return View();
            }

            if (await _context.People.AnyAsync(p => p.Phone == phone))
            {
                TempData["Error"] = "Registration failed: Phone number is already in use. Please enter a different phone number.";
                return View();
            }

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC RegisterSystemAdmin @p0, @p1, @p2, @p3",
                fullName, email, phone, password);

            TempData["Success"] = "System Admin account created successfully! You can now log in.";
            return RedirectToAction("Login");
        }
        // GET: /Account/SetPassword
        [HttpGet]
        public IActionResult SetPassword() => View();

        // POST: /Account/SetPassword
        [HttpPost]
        public async Task<IActionResult> SetPassword(string email, string phone, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone) ||
                string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                TempData["Error"] = "All fields are required. Please enter your email, registered phone number, new password, and confirm it.";
                return View();
            }

            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "Passwords do not match. Please re-enter the same password in both fields.";
                return View();
            }

            var (ok, message) = await CallProcedureAsync("SetPersonPassword", "Password setup failed",
                ("email", email.Trim()), ("phone", phone.Trim()), ("new_password", newPassword));
            if (!ok)
            {
                if (message != null && message.Contains("already", StringComparison.OrdinalIgnoreCase))
                    return RedirectToAction("Login");
                return View();
            }

            Succeed("Password created successfully! You can now log in with your new password.", message);
            return RedirectToAction("Login");
        }
        // GET: /Account/Profile
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (CurrentPersonId is not int me) return RedirectToAction("Login");
            if (IsAdmin()) return RedirectToAction("Index", "Home");

            var person = await _context.People.AsNoTracking().FirstOrDefaultAsync(p => p.PersonId == me);
            if (person == null) return RedirectToAction("Logout");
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

            return View();
        }

        private static readonly string[] AllowedImageTypes = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        private const long MaxImageBytes = 2 * 1024 * 1024;

        // POST: /Account/UploadProfilePicture (Bonus)
        [HttpPost]
        public async Task<IActionResult> UploadProfilePicture(IFormFile? picture)
        {
            int? personId = HttpContext.Session.GetInt32("PersonId");
            if (personId == null) return RedirectToAction("Login");
            if (IsAdmin()) return RedirectToAction("Index", "Home");

            if (picture == null || picture.Length == 0)
            {
                TempData["Error"] = "Upload failed: Please choose an image file first.";
                return RedirectToAction("Profile");
            }

            string extension = Path.GetExtension(picture.FileName).ToLowerInvariant();
            if (!AllowedImageTypes.Contains(extension) || !picture.ContentType.StartsWith("image/"))
            {
                TempData["Error"] = "Upload failed: The file must be a JPG, PNG, WEBP or GIF image.";
                return RedirectToAction("Profile");
            }
            if (picture.Length > MaxImageBytes)
            {
                TempData["Error"] = "Upload failed: The image is larger than 2 MB. Choose a smaller image.";
                return RedirectToAction("Profile");
            }

            var person = await _context.People.AsNoTracking().FirstOrDefaultAsync(p => p.PersonId == personId.Value);
            if (person == null) return RedirectToAction("Logout");

            string folder = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(folder);
            string fileName = $"user_{personId}_{Guid.NewGuid():N}{extension}";
            string newPath = Path.Combine(folder, fileName);
            using (var stream = new FileStream(newPath, FileMode.Create))
            {
                await picture.CopyToAsync(stream);
            }

            string url = "/uploads/" + fileName;
            var (ok, message) = await CallProcedureAsync("UpdateProfilePicture", "Upload failed",
                ("person_id", personId.Value), ("profile_picture", url));
            if (!ok)
            {
                if (System.IO.File.Exists(newPath)) System.IO.File.Delete(newPath);
                return RedirectToAction("Profile");
            }

            // Remove the previous picture file so old uploads do not pile up
            string? oldPicture = person.ProfilePicture;
            if (!string.IsNullOrEmpty(oldPicture) && oldPicture.StartsWith("/uploads/"))
            {
                string oldPath = Path.Combine(folder, Path.GetFileName(oldPicture));
                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
            }

            HttpContext.Session.SetString("ProfilePic", url);
            Succeed("Profile picture updated successfully.", message);
            return RedirectToAction("Profile");
        }

        // POST: /Account/RemoveProfilePicture (Bonus)
        [HttpPost]
        public async Task<IActionResult> RemoveProfilePicture()
        {
            int? personId = HttpContext.Session.GetInt32("PersonId");
            if (personId == null) return RedirectToAction("Login");
            if (IsAdmin()) return RedirectToAction("Index", "Home");

            var person = await _context.People.AsNoTracking().FirstOrDefaultAsync(p => p.PersonId == personId.Value);
            if (person == null) return RedirectToAction("Logout");
            if (string.IsNullOrEmpty(person.ProfilePicture))
            {
                TempData["Error"] = "There is no profile picture to remove.";
                return RedirectToAction("Profile");
            }

            var (ok, message) = await CallProcedureAsync("UpdateProfilePicture", "Failed to remove profile picture",
                ("person_id", personId.Value), ("profile_picture", (string?)null));
            if (!ok) return RedirectToAction("Profile");

            if (person.ProfilePicture.StartsWith("/uploads/"))
            {
                string path = Path.Combine(_env.WebRootPath, "uploads", Path.GetFileName(person.ProfilePicture));
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
            HttpContext.Session.SetString("ProfilePic", "");

            Succeed("Profile picture removed.", message);
            return RedirectToAction("Profile");
        }

        // GET: /Account/Logout
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            TempData["Success"] = "You have been logged out successfully.";
            return RedirectToAction("Login");
        }
    }
}