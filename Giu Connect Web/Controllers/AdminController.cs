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

        // Calls a Milestone 2 stored procedure by name. The parameter list is read from the database
        // (DeriveParameters), so values are bound to the procedure's real parameters by name, OUTPUT
        // parameters are supplied, and any confirmation message (PRINT, SELECT or OUTPUT) is returned.
        // On failure the database error is shown to the user instead of crashing the page.
        private async Task<(bool ok, string? message)> CallProcedureAsync(string procedure, string failurePrefix,
            params (string name, object? value)[] values)
        {
            static string Norm(string n) => n.TrimStart('@').Replace("_", "").ToLowerInvariant();

            try
            {
                var conn = (SqlConnection)_context.Database.GetDbConnection();
                if (conn.State != ConnectionState.Open) await conn.OpenAsync();

                var messages = new List<string>();
                SqlInfoMessageEventHandler onInfo = (_, e) => messages.Add(e.Message);
                conn.InfoMessage += onInfo;
                try
                {
                    using var cmd = new SqlCommand(procedure, conn) { CommandType = CommandType.StoredProcedure };
                    SqlCommandBuilder.DeriveParameters(cmd);

                    var inputs = cmd.Parameters.Cast<SqlParameter>()
                        .Where(p => p.Direction == ParameterDirection.Input || p.Direction == ParameterDirection.InputOutput)
                        .ToList();
                    bool allNamesMatch = values.All(v => inputs.Any(p => Norm(p.ParameterName) == Norm(v.name)));

                    for (int i = 0; i < inputs.Count; i++)
                    {
                        object? value = null;
                        if (allNamesMatch)
                            value = values.FirstOrDefault(v => Norm(v.name) == Norm(inputs[i].ParameterName)).value;
                        else if (i < values.Length)
                            value = values[i].value;
                        inputs[i].Value = value ?? DBNull.Value;
                    }

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        do
                        {
                            while (await reader.ReadAsync())
                            {
                                if (reader.FieldCount > 0 && !reader.IsDBNull(0))
                                    messages.Add(reader.GetValue(0)?.ToString() ?? "");
                            }
                        } while (await reader.NextResultAsync());
                    }

                    foreach (SqlParameter p in cmd.Parameters)
                    {
                        if ((p.Direction == ParameterDirection.Output || p.Direction == ParameterDirection.InputOutput) && p.Value != DBNull.Value)
                            messages.Add($"{p.ParameterName.TrimStart('@').Replace('_', ' ')}: {p.Value}");
                    }
                }
                finally
                {
                    conn.InfoMessage -= onInfo;
                }

                var text = string.Join(" ", messages.Where(m => !string.IsNullOrWhiteSpace(m)));
                // Procedures that report problems with PRINT/SELECT instead of RAISERROR
                if (text.Contains("error", StringComparison.OrdinalIgnoreCase) ||
                    text.Contains("fail", StringComparison.OrdinalIgnoreCase) ||
                    text.Contains("not exist", StringComparison.OrdinalIgnoreCase) ||
                    text.Contains("invalid", StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Error"] = $"{failurePrefix}: {text}";
                    return (false, text);
                }
                return (true, string.IsNullOrWhiteSpace(text) ? null : text);
            }
            catch (Exception ex)
            {
                var sqlError = ex as SqlException ?? ex.InnerException as SqlException;
                var reason = sqlError?.Message ?? ex.Message;
                TempData["Error"] = $"{failurePrefix}: {reason} Please check the entered values and try again.";
                return (false, reason);
            }
        }

        // Shows the procedure's own confirmation (its PRINT message) when it has one.
        private void Succeed(string fallback, string? procedureMessage) =>
            TempData["Success"] = string.IsNullOrWhiteSpace(procedureMessage) ? fallback : procedureMessage;

        // 1. Manage users: stats per role (GetUserStatsByRole), choose role, search by ID or show all (Requirement d & e)
        public async Task<IActionResult> Users(string? role, int? searchId, bool showAll = false)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            // Milestone 2 function: GetUserStatsByRole() -> role, number of persons, number of active accounts
            try
            {
                var statsTable = await QueryAsync("SELECT * FROM dbo.GetUserStatsByRole()");
                // Persons without a portal role ("general person") are not shown on this page
                foreach (var row in statsTable.Rows.Cast<DataRow>()
                             .Where(r => (r[0]?.ToString() ?? "").Contains("general", StringComparison.OrdinalIgnoreCase))
                             .ToList())
                {
                    statsTable.Rows.Remove(row);
                }
                ViewBag.Stats = statsTable;
            }
            catch (SqlException ex)
            {
                ViewBag.StatsError = $"Could not load user statistics: {ex.Message}";
            }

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
                    try
                    {
                        // Milestone 2 function: ViewPersonInfo(@person_id)
                        var details = await QueryAsync("SELECT * FROM dbo.ViewPersonInfo(@id)",
                            new SqlParameter("@id", searchId.Value));

                        string[] knownRoles = { "Student", "GIU Academic", "Partner Professor", "Company Representative", "General Person" };
                        var fnRole = details.Rows.Count > 0 && details.Columns.Contains("role")
                            ? details.Rows[0]["role"]?.ToString() : null;
                        if (fnRole == null || !knownRoles.Contains(fnRole))
                        {
                            // The function's columns are shifted (it was created with "select p.*" before
                            // password/profile_picture were added). Never show its output in that state.
                            ViewBag.SearchError = "The database function ViewPersonInfo returns its columns in the wrong order, so the details cannot be shown safely. " +
                                                  "Correct ViewPersonInfo in the database, then search again.";
                        }
                        else
                        {
                            ViewBag.PersonDetails = details;
                            var row = details.Rows[0];
                            // Resolve IDs returned by the function to readable names
                            if (details.Columns.Contains("program_id") && row["program_id"] is int programId)
                                ViewBag.ProgramName = await _context.Programs.Where(x => x.ProgramId == programId).Select(x => x.Name).FirstOrDefaultAsync();
                            if (details.Columns.Contains("dept_id") && row["dept_id"] is int deptId)
                                ViewBag.DeptName = await _context.Departments.Where(x => x.DeptId == deptId).Select(x => x.Name).FirstOrDefaultAsync();
                            if (details.Columns.Contains("pdept_id") && row["pdept_id"] is int pdeptId)
                                ViewBag.PdeptName = await _context.PartnerDepartments.Where(x => x.PdeptId == pdeptId).Select(x => x.Name).FirstOrDefaultAsync();
                        }
                    }
                    catch (SqlException ex)
                    {
                        ViewBag.SearchError = $"Could not load the person's details: {ex.Message}";
                    }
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
            if (await CallProcedureAsync("UpdateAccountStatus", "Status update failed",
                    ("person_id", personId), ("account_status", accountStatus)) is (true, var procMessage))
            {
                Succeed($"Account status updated to '{accountStatus}'.", procMessage);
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
            else if (await CallProcedureAsync("UpdatePersonContact", "Contact update failed",
                    ("person_id", personId), ("email", email), ("phone", phone)) is (true, var procMessage))
            {
                Succeed("Contact details updated successfully.", procMessage);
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
            else if (await CallProcedureAsync("RegisterTopicProvider", "Topic provider registration failed",
                    ("person_id", personId)) is (true, var procMessage))
            {
                Succeed("Person can now submit thesis topics.", procMessage);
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
            else if (await CallProcedureAsync("RegisterInterviewer", "Interviewer registration failed",
                    ("person_id", personId), ("role", interviewerRole)) is (true, var procMessage))
            {
                Succeed("Person registered as an interviewer.", procMessage);
            }
            return RedirectToAction("Users", new { role, searchId = personId });
        }

        // 3. Page to create Student, GIU Academic, Partner Professor, or Company Rep (Requirement b)
        [HttpGet]
        public async Task<IActionResult> CreateUser()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            try
            {
                ViewBag.Programs = await _context.Programs.OrderBy(p => p.Name).ToListAsync();
                ViewBag.Departments = await _context.Departments.OrderBy(d => d.Name).ToListAsync();
                ViewBag.PartnerDepartments = await _context.PartnerDepartments.OrderBy(d => d.Name).ToListAsync();
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Could not load programs and departments: {(ex.InnerException ?? ex).Message}";
            }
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

            if (await CallProcedureAsync("AddStudent", "Failed to add student",
                    ("full_name", fullName), ("email", email), ("phone", phone), ("student_no", studentNo), ("current_semester", currentSemester), ("gpa", gpa), ("language_level", languageLevel), ("cv", cv), ("program_id", programId)) is (true, var procMessage))
            {
                Succeed("Student added successfully!", procMessage);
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

            if (await CallProcedureAsync("AddGIUAcademic", "Failed to add GIU Academic",
                    ("full_name", fullName), ("email", email), ("phone", phone), ("academic_rank", academicRank), ("dept_id", deptId)) is (true, var procMessage))
            {
                Succeed("GIU Academic added successfully!", procMessage);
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

            if (await CallProcedureAsync("AddPartnerProfessor", "Failed to add Partner Professor",
                    ("full_name", fullName), ("email", email), ("phone", phone), ("title", title), ("pdept_id", pdeptId)) is (true, var procMessage))
            {
                Succeed("Partner Professor added successfully!", procMessage);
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

            if (await CallProcedureAsync("AddCompanyRep", "Failed to add Company Representative",
                    ("full_name", fullName), ("email", email), ("phone", phone), ("company_name", companyName), ("sector", sector), ("position", position), ("location", location)) is (true, var procMessage))
            {
                Succeed("Company Representative added successfully!", procMessage);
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

            if (await CallProcedureAsync("AddProgram", "Failed to add program",
                    ("name", name), ("degree_level", degreeLevel), ("total_credit_hours", totalCreditHours), ("description", description), ("dept_id", deptId)) is (true, var procMessage))
            {
                Succeed($"Program '{name}' added successfully!", procMessage);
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

            if (await CallProcedureAsync("AddCourse", "Failed to add course",
                    ("code", code), ("title", title), ("credit_hours", creditHours), ("level", level), ("program_id", programId)) is (true, var procMessage))
            {
                Succeed($"Course '{code} - {title}' added successfully!", procMessage);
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

            if (await CallProcedureAsync("AddPartnerUniversity", "Failed to add partner university",
                    ("name", name), ("country", country), ("city", city), ("description", description), ("partnership_status", partnershipStatus), ("contact_info", contactInfo)) is (true, var procMessage))
            {
                Succeed($"Partner university '{name}' added successfully!", procMessage);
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

            if (await CallProcedureAsync("SendNotification", "Failed to send notification",
                    ("recipient_id", recipientId), ("message", message), ("category", category), ("urgency", urgency)) is (true, var procMessage))
            {
                Succeed($"Notification sent to person #{recipientId}.", procMessage);
            }
            return Back();
        }
    }
}
