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
            var person = await _context.People
                .FirstOrDefaultAsync(p => p.Email == email && p.Password == password);

            if (person == null)
            {
                TempData["Error"] = "Login failed: Invalid email or password. Please check your credentials and try again.";
                return View();
            }

            if (person.AccountStatus != "Active")
            {
                TempData["Error"] = $"Login blocked: Your account status is '{person.AccountStatus}'. Contact a System Admin to activate it.";
                return View();
            }

            // Detect all roles for this person
            var roles = new List<string>();
            bool isStudent = await _context.Students.AnyAsync(s => s.PersonId == person.PersonId);
            bool isAcademic = await _context.GiuAcademics.AnyAsync(g => g.PersonId == person.PersonId);
            bool isPartnerProf = await _context.PartnerProfessors.AnyAsync(pp => pp.PersonId == person.PersonId);
            bool isCompanyRep = await _context.CompanyReps.AnyAsync(cr => cr.PersonId == person.PersonId);
            bool isTopicProvider = await _context.TopicProviders.AnyAsync(tp => tp.PersonId == person.PersonId);
            bool isInterviewer = await _context.Interviewers.AnyAsync(i => i.PersonId == person.PersonId);

            if (isStudent) roles.Add("Student");
            if (isAcademic) roles.Add("GIUAcademic");
            if (isPartnerProf) roles.Add("PartnerProfessor");
            if (isCompanyRep) roles.Add("CompanyRep");
            if (isTopicProvider) roles.Add("TopicProvider");
            if (isInterviewer) roles.Add("Interviewer");
            if (!isStudent && !isAcademic && !isPartnerProf && !isCompanyRep)
                roles.Add("SystemAdmin");

            // Save user info in Session
            HttpContext.Session.SetInt32("PersonId", person.PersonId);
            HttpContext.Session.SetString("FullName", person.FullName);
            HttpContext.Session.SetString("ProfilePic", person.ProfilePicture ?? "");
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

            var trimmedName = fullName.Trim();
            var trimmedEmail = email.Trim();
            var trimmedPhone = phone.Trim();

            if (await _context.People.AnyAsync(p => p.Email == trimmedEmail))
            {
                TempData["Error"] = "Registration failed: Email is already in use. Please enter a different email address.";
                return View();
            }

            if (await _context.People.AnyAsync(p => p.Phone == trimmedPhone))
            {
                TempData["Error"] = "Registration failed: Phone number is already in use. Please enter a different phone number.";
                return View();
            }

            try
            {
                _context.People.Add(new Person
                {
                    FullName = trimmedName,
                    Email = trimmedEmail,
                    Phone = trimmedPhone,
                    Password = password,
                    AccountStatus = "Active"
                });
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                var reason = (ex.InnerException ?? ex).Message;
                TempData["Error"] = $"Registration failed: {reason} Please check the entered values and try again.";
                return View();
            }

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

            var person = await _context.People.FirstOrDefaultAsync(p => p.Email == email && p.Phone == phone);
            if (person == null)
            {
                TempData["Error"] = "Verification failed: No account matches that email and phone number. Check your details or contact a System Admin.";
                return View();
            }

            // Only allow setting password if they haven't set a custom password yet (still on default '123456' or empty)
            if (!string.IsNullOrEmpty(person.Password) && person.Password != "123456")
            {
                TempData["Error"] = "This account already has a password set. Please log in normally.";
                return RedirectToAction("Login");
            }

            person.Password = newPassword;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Password created successfully! You can now log in with your new password.";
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

            var person = await _context.People.FindAsync(personId.Value);
            if (person == null) return RedirectToAction("Logout");

            string folder = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(folder);
            string fileName = $"user_{personId}_{Guid.NewGuid():N}{extension}";
            using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
            {
                await picture.CopyToAsync(stream);
            }

            // Remove the previous picture file so old uploads do not pile up
            string? oldPicture = person.ProfilePicture;
            if (!string.IsNullOrEmpty(oldPicture) && oldPicture.StartsWith("/uploads/"))
            {
                string oldPath = Path.Combine(folder, Path.GetFileName(oldPicture));
                if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
            }

            string url = "/uploads/" + fileName;
            person.ProfilePicture = url;
            await _context.SaveChangesAsync();
            HttpContext.Session.SetString("ProfilePic", url);

            TempData["Success"] = "Profile picture updated successfully.";
            return RedirectToAction("Profile");
        }

        // POST: /Account/RemoveProfilePicture (Bonus)
        [HttpPost]
        public async Task<IActionResult> RemoveProfilePicture()
        {
            int? personId = HttpContext.Session.GetInt32("PersonId");
            if (personId == null) return RedirectToAction("Login");
            if (IsAdmin()) return RedirectToAction("Index", "Home");

            var person = await _context.People.FindAsync(personId.Value);
            if (person == null) return RedirectToAction("Logout");
            if (string.IsNullOrEmpty(person.ProfilePicture))
            {
                TempData["Error"] = "There is no profile picture to remove.";
                return RedirectToAction("Profile");
            }

            if (person.ProfilePicture.StartsWith("/uploads/"))
            {
                string path = Path.Combine(_env.WebRootPath, "uploads", Path.GetFileName(person.ProfilePicture));
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
            person.ProfilePicture = null;
            await _context.SaveChangesAsync();
            HttpContext.Session.SetString("ProfilePic", "");

            TempData["Success"] = "Profile picture removed.";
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