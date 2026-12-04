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

        // Role keys used in the Manage Users page, with their display names.
        public static readonly Dictionary<string, string> UserRoles = new()
        {
            ["Student"] = "Students",
            ["GIUAcademic"] = "GIU Academics",
            ["PartnerProfessor"] = "Partner Professors",
            ["CompanyRep"] = "Company Representatives",
            ["SystemAdmin"] = "System Admins"
        };

        public AdminController(GiuConnectContext context)
        {
            _context = context;
        }

        private bool IsAdmin() =>
            (HttpContext.Session.GetString("Roles") ?? "").Split(',').Contains("SystemAdmin");

        private IQueryable<Person> PeopleInRole(string role) => role switch
        {
            "Student" => _context.People.Where(p => p.Student != null),
            "GIUAcademic" => _context.People.Where(p => p.GiuAcademic != null),
            "PartnerProfessor" => _context.People.Where(p => p.PartnerProfessor != null),
            "CompanyRep" => _context.People.Where(p => p.CompanyRep != null),
            "SystemAdmin" => _context.People.Where(p => p.Student == null && p.GiuAcademic == null &&
                                                         p.PartnerProfessor == null && p.CompanyRep == null),
            _ => _context.People.Where(p => false)
        };

        private async Task<DataTable> QueryAsync(string sql, params SqlParameter[] parameters)
        {
            var dt = new DataTable();
            var conn = (SqlConnection)_context.Database.GetDbConnection();
            if (conn.State != ConnectionState.Open) await conn.OpenAsync();
            using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddRange(parameters);
            using var reader = await cmd.ExecuteReaderAsync();
            dt.Load(reader);
            return dt;
        }

        // Runs a Milestone 2 stored procedure and reports the database error to the user if it fails.
        private async Task<bool> ExecuteProcedureAsync(string failurePrefix, string sql, params object[] parameters)
        {
            try
            {
                await _context.Database.ExecuteSqlRawAsync(sql, parameters);
                return true;
            }
            catch (SqlException ex)
            {
                TempData["Error"] = $"{failurePrefix}: {ex.Message} Please check the entered values and try again.";
                return false;
            }
        }

        // 1. Manage users: stats per role (GetUserStatsByRole), choose role, search by ID or show all (Requirement d & e)
        public async Task<IActionResult> Users(string? role, int? searchId, bool showAll = false)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            // Milestone 2 function: GetUserStatsByRole() -> role, number of persons, number of active accounts
            var statsTable = await QueryAsync("SELECT * FROM dbo.GetUserStatsByRole()");
            ViewBag.Stats = statsTable;

            if (string.IsNullOrEmpty(role) || !UserRoles.ContainsKey(role))
            {
                return View();
            }

            ViewBag.Role = role;
            int? currentAdminId = HttpContext.Session.GetInt32("PersonId");

            if (searchId.HasValue)
            {
                ViewBag.SearchId = searchId.Value;
                var person = await PeopleInRole(role)
                    .Include(p => p.TopicProvider)
                    .Include(p => p.Interviewer)
                    .FirstOrDefaultAsync(p => p.PersonId == searchId.Value);

                if (person == null)
                {
                    ViewBag.SearchError = $"No {UserRoles[role].ToLower()} found with ID {searchId.Value}. Check the ID or choose a different role.";
                }
                else
                {
                    ViewBag.SelectedPerson = person;
                    ViewBag.IsSelf = person.PersonId == currentAdminId;
                    // Milestone 2 function: ViewPersonInfo(@person_id)
                    ViewBag.PersonDetails = await QueryAsync("SELECT * FROM dbo.ViewPersonInfo(@id)",
                        new SqlParameter("@id", searchId.Value));
                }
            }

            if (showAll)
            {
                ViewBag.ShowAll = true;
                ViewBag.RoleUsers = await PeopleInRole(role)
                    .OrderBy(p => p.PersonId)
                    .ToListAsync();
            }

            return View();
        }

        // 2. Activate, deactivate, or suspend a person's account (Requirement e)
        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int personId, string accountStatus, string? role)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (!await _context.People.AnyAsync(p => p.PersonId == personId))
            {
                TempData["Error"] = "Status update failed: Person ID does not exist.";
                return RedirectToAction("Users", new { role });
            }

            // Milestone 2 procedure: UpdateAccountStatus
            if (await ExecuteProcedureAsync("Status update failed",
                    "EXEC UpdateAccountStatus @p0, @p1", personId, accountStatus))
            {
                TempData["Success"] = $"Account status updated to '{accountStatus}'.";
            }
            return RedirectToAction("Users", new { role, searchId = personId });
        }

        // Update a person's contact details (User story: UpdatePersonContact)
        [HttpPost]
        public async Task<IActionResult> UpdateContact(int personId, string email, string phone, string? role)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone))
            {
                TempData["Error"] = "Contact update failed: Email and phone are both required.";
            }
            else if (await _context.People.AnyAsync(p => p.PersonId != personId && (p.Email == email || p.Phone == phone)))
            {
                TempData["Error"] = "Contact update failed: Another person already uses this email or phone. Use unique values.";
            }
            else if (await ExecuteProcedureAsync("Contact update failed",
                         "EXEC UpdatePersonContact @p0, @p1, @p2", personId, email, phone))
            {
                TempData["Success"] = "Contact details updated successfully.";
            }
            return RedirectToAction("Users", new { role, searchId = personId });
        }

        // Allow an academic, partner professor or company rep to submit thesis topics (User story: RegisterTopicProvider)
        [HttpPost]
        public async Task<IActionResult> RegisterTopicProvider(int personId, string? role)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (await _context.TopicProviders.AnyAsync(t => t.PersonId == personId))
            {
                TempData["Error"] = "This person is already registered as a topic provider.";
            }
            else if (await ExecuteProcedureAsync("Topic provider registration failed",
                         "EXEC RegisterTopicProvider @p0", personId))
            {
                TempData["Success"] = "Person can now submit thesis topics.";
            }
            return RedirectToAction("Users", new { role, searchId = personId });
        }

        // Register an academic, partner professor or company rep as an interviewer (User story: RegisterInterviewer)
        [HttpPost]
        public async Task<IActionResult> RegisterInterviewer(int personId, string interviewerRole, string? role)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(interviewerRole))
            {
                TempData["Error"] = "Interviewer registration failed: Please enter the interviewer role.";
            }
            else if (await _context.Interviewers.AnyAsync(i => i.PersonId == personId))
            {
                TempData["Error"] = "This person is already registered as an interviewer.";
            }
            else if (await ExecuteProcedureAsync("Interviewer registration failed",
                         "EXEC RegisterInterviewer @p0, @p1", personId, interviewerRole))
            {
                TempData["Success"] = "Person registered as an interviewer.";
            }
            return RedirectToAction("Users", new { role, searchId = personId });
        }

        // 3. Page to create Student, GIU Academic, Partner Professor, or Company Rep (Requirement b)
        [HttpGet]
        public async Task<IActionResult> CreateUser()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            ViewBag.Programs = await _context.Programs.OrderBy(p => p.Name).ToListAsync();
            ViewBag.Departments = await _context.Departments.OrderBy(d => d.Name).ToListAsync();
            ViewBag.PartnerDepartments = await _context.PartnerDepartments.OrderBy(d => d.Name).ToListAsync();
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

            if (await ExecuteProcedureAsync("Failed to add student",
                    "EXEC AddStudent @p0, @p1, @p2, @p3, @p4, @p5, @p6, @p7, @p8",
                    fullName, email, phone, studentNo, currentSemester, gpa, languageLevel, (object?)cv ?? DBNull.Value, programId))
            {
                TempData["Success"] = "Student added successfully!";
            }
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

            if (await ExecuteProcedureAsync("Failed to add GIU Academic",
                    "EXEC AddGIUAcademic @p0, @p1, @p2, @p3, @p4",
                    fullName, email, phone, academicRank, deptId))
            {
                TempData["Success"] = "GIU Academic added successfully!";
            }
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

            if (await ExecuteProcedureAsync("Failed to add Partner Professor",
                    "EXEC AddPartnerProfessor @p0, @p1, @p2, @p3, @p4",
                    fullName, email, phone, title, pdeptId))
            {
                TempData["Success"] = "Partner Professor added successfully!";
            }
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

            if (await ExecuteProcedureAsync("Failed to add Company Representative",
                    "EXEC AddCompanyRep @p0, @p1, @p2, @p3, @p4, @p5, @p6",
                    fullName, email, phone, companyName, sector, position, location))
            {
                TempData["Success"] = "Company Representative added successfully!";
            }
            return RedirectToAction("CreateUser");
        }

        // Component 1 - Academic Catalogue (a): add a degree program to a department (AddProgram)
        [HttpGet]
        public async Task<IActionResult> AddProgram()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            ViewBag.Departments = await _context.Departments.OrderBy(d => d.Name).ToListAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddProgram(string name, string degreeLevel, int totalCreditHours, string? description, int deptId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(degreeLevel))
            {
                TempData["Error"] = "Failed to add program: Name and degree level are required.";
                return RedirectToAction("AddProgram");
            }
            if (totalCreditHours <= 0)
            {
                TempData["Error"] = "Failed to add program: Total credit hours must be greater than 0.";
                return RedirectToAction("AddProgram");
            }
            if (!await _context.Departments.AnyAsync(d => d.DeptId == deptId))
            {
                TempData["Error"] = "Failed to add program: Please choose an existing department.";
                return RedirectToAction("AddProgram");
            }

            if (await ExecuteProcedureAsync("Failed to add program",
                    "EXEC AddProgram @p0, @p1, @p2, @p3, @p4",
                    name, degreeLevel, totalCreditHours, (object?)description ?? DBNull.Value, deptId))
            {
                TempData["Success"] = $"Program '{name}' added successfully!";
            }
            return RedirectToAction("AddProgram");
        }

        // Component 1 - Academic Catalogue (b): add a course to a program (AddCourse)
        [HttpGet]
        public async Task<IActionResult> AddCourse()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            ViewBag.Programs = await _context.Programs.OrderBy(p => p.Name).ToListAsync();
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddCourse(string code, string title, int creditHours, int level, int programId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(title))
            {
                TempData["Error"] = "Failed to add course: Code and title are required.";
                return RedirectToAction("AddCourse");
            }
            if (creditHours <= 0 || level <= 0)
            {
                TempData["Error"] = "Failed to add course: Credit hours and level must be greater than 0.";
                return RedirectToAction("AddCourse");
            }
            if (!await _context.Programs.AnyAsync(p => p.ProgramId == programId))
            {
                TempData["Error"] = "Failed to add course: Please choose an existing program.";
                return RedirectToAction("AddCourse");
            }
            if (await _context.Courses.AnyAsync(c => c.Code == code))
            {
                TempData["Error"] = $"Failed to add course: A course with code '{code}' already exists. Use a unique code.";
                return RedirectToAction("AddCourse");
            }

            if (await ExecuteProcedureAsync("Failed to add course",
                    "EXEC AddCourse @p0, @p1, @p2, @p3, @p4",
                    code, title, creditHours, level, programId))
            {
                TempData["Success"] = $"Course '{code} - {title}' added successfully!";
            }
            return RedirectToAction("AddCourse");
        }

        // Component 1 - Academic Catalogue (c): add a partner university (AddPartnerUniversity)
        [HttpGet]
        public IActionResult AddPartnerUniversity()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> AddPartnerUniversity(string name, string country, string city, string? description, string partnershipStatus, string contactInfo)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(country) || string.IsNullOrWhiteSpace(city) ||
                string.IsNullOrWhiteSpace(partnershipStatus) || string.IsNullOrWhiteSpace(contactInfo))
            {
                TempData["Error"] = "Failed to add partner university: Name, country, city, partnership status and contact info are required.";
                return RedirectToAction("AddPartnerUniversity");
            }

            if (await ExecuteProcedureAsync("Failed to add partner university",
                    "EXEC AddPartnerUniversity @p0, @p1, @p2, @p3, @p4, @p5",
                    name, country, city, (object?)description ?? DBNull.Value, partnershipStatus, contactInfo))
            {
                TempData["Success"] = $"Partner university '{name}' added successfully!";
            }
            return RedirectToAction("AddPartnerUniversity");
        }

        // Component 5 - Notifications (a): send a notification to a person (SendNotification)
        [HttpGet]
        public IActionResult SendNotification(int? recipientId)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            ViewBag.RecipientId = recipientId;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SendNotification(int recipientId, string message, string category, string urgency, string? returnRole)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            IActionResult Back() => string.IsNullOrEmpty(returnRole)
                ? RedirectToAction("SendNotification", new { recipientId })
                : RedirectToAction("Users", new { role = returnRole, searchId = recipientId });

            if (string.IsNullOrWhiteSpace(message) || string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(urgency))
            {
                TempData["Error"] = "Failed to send notification: Message, category and urgency are required.";
                return Back();
            }
            if (!await _context.People.AnyAsync(p => p.PersonId == recipientId))
            {
                TempData["Error"] = $"Failed to send notification: No person exists with ID {recipientId}.";
                return Back();
            }

            if (await ExecuteProcedureAsync("Failed to send notification",
                    "EXEC SendNotification @p0, @p1, @p2, @p3",
                    recipientId, message, category, urgency))
            {
                TempData["Success"] = $"Notification sent to person #{recipientId}.";
            }
            return Back();
        }
    }
}
