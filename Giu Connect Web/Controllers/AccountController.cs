using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Giu_Connect_Web.Models; // Check your Models folder namespace

namespace Giu_Connect_Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly GiuConnectContext _context;
        private readonly IWebHostEnvironment _env;

        public AccountController(GiuConnectContext context, IWebHostEnvironment env)
        {
            _context = context;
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

            TempData["Success"] = $"Welcome back, {person.FullName}!";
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
        // POST: /Account/UploadProfilePicture (Bonus)
        [HttpPost]
        public async Task<IActionResult> UploadProfilePicture(IFormFile picture)
        {
            int? personId = HttpContext.Session.GetInt32("PersonId");
            if (personId == null) return RedirectToAction("Login");

            if (picture == null || picture.Length == 0)
            {
                TempData["Error"] = "Upload failed: Please select a valid image file.";
                return RedirectToAction("Index", "Home");
            }

            string folder = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(folder);
            string fileName = $"user_{personId}_{Guid.NewGuid():N}{Path.GetExtension(picture.FileName)}";
            using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
            {
                await picture.CopyToAsync(stream);
            }

            string url = "/uploads/" + fileName;
            var person = await _context.People.FindAsync(personId.Value);
            if (person != null)
            {
                person.ProfilePicture = url;
                await _context.SaveChangesAsync();
                HttpContext.Session.SetString("ProfilePic", url);
            }

            TempData["Success"] = "Profile picture updated successfully.";
            return RedirectToAction("Index", "Home");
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