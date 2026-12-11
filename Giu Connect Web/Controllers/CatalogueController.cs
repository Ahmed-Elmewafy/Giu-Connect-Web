using Microsoft.AspNetCore.Mvc;
using Giu_Connect_Web.Models;

namespace Giu_Connect_Web.Controllers
{
    // System Admin - Academic Catalogue and Partner Universities: faculties, departments, fields,
    // research areas, program classification, prerequisites, and partner departments and programs.
    public class CatalogueController : PortalController
    {
        private const string Role = "SystemAdmin";

        public CatalogueController(GiuConnectContext context) : base(context)
        {
        }

        // GIU catalogue: AddFaculty, AddDepartment, AddField, AddResearchArea, AddSkill, ClassifyProgram, AddPrerequisite
        public async Task<IActionResult> Index()
        {
            if (Deny(Role) is { } denied) return denied;

            var faculties = await Lists.Faculties();
            var fields = await Lists.Fields();
            var programs = await Lists.Programs();
            var courses = await Lists.Courses();

            return View("ActionPage", new ActionPage
            {
                Title = "Faculties, Fields & Courses",
                Intro = "Add faculties, departments, fields, research areas and skills, classify programs into fields and set course prerequisites.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "faculty", Button = "Add faculty", Action = "AddFaculty", Submit = "Add faculty",
                        Fields = { new("name", "Name") { MaxLength = 150 }, new("description", "Description", "textarea", false) { MaxLength = 500 } }
                    },
                    new ActionForm
                    {
                        Id = "department", Button = "Add department", Action = "AddDepartment", Submit = "Add department",
                        Unavailable = faculties.Count == 0 ? "Add a faculty first." : null,
                        Fields = { FormField.Select("facultyId", "Faculty", faculties), new("name", "Name") { MaxLength = 150 }, new("description", "Description", "textarea", false) { MaxLength = 500 } }
                    },
                    new ActionForm
                    {
                        Id = "field", Button = "Add field", Action = "AddField", Submit = "Add field",
                        Fields = { new("name", "Name") { MaxLength = 100 }, new("description", "Description", "textarea", false) { MaxLength = 500 } }
                    },
                    new ActionForm
                    {
                        Id = "area", Button = "Add research area", Action = "AddResearchArea", Submit = "Add research area",
                        Unavailable = fields.Count == 0 ? "Add a field first." : null,
                        Fields = { FormField.Select("fieldId", "Field", fields), new("name", "Name") { MaxLength = 150 }, new("description", "Description", "textarea", false) { MaxLength = 500 } }
                    },
                    new ActionForm
                    {
                        Id = "skill", Button = "Add skill", Action = "AddSkill", Submit = "Add skill",
                        Fields =
                        {
                            new("name", "Name") { MaxLength = 100 },
                            new("category", "Category", "text", false) { MaxLength = 50, Placeholder = "Example: Programming" },
                            new("description", "Description", "textarea", false) { MaxLength = 500 }
                        }
                    },
                    new ActionForm
                    {
                        Id = "classify", Button = "Classify program", Action = "ClassifyProgram", Submit = "Classify program",
                        Fields = { FormField.Select("programId", "Program", programs), FormField.Select("fieldId", "Field", fields) }
                    },
                    new ActionForm
                    {
                        Id = "prereq", Button = "Add prerequisite", Action = "AddPrerequisite", Submit = "Add prerequisite",
                        Fields = { FormField.Select("courseId", "Course", courses), FormField.Select("prereqCourseId", "Required before it", courses) }
                    }
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> AddFaculty(string name, string? description)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(name) == null) Fail("Failed to add faculty: Name is required.");
            else await RunAsync("AddFaculty", "Failed to add faculty", $"Faculty '{name.Trim()}' added.", ("name", name.Trim()), ("description", Clean(description)));
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> AddDepartment(int facultyId, string name, string? description)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(name) == null) Fail("Failed to add department: Name is required.");
            else await RunAsync("AddDepartment", "Failed to add department", $"Department '{name.Trim()}' added.",
                ("name", name.Trim()), ("description", Clean(description)), ("faculty_id", facultyId));
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> AddField(string name, string? description)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(name) == null) Fail("Failed to add field: Name is required.");
            else await RunAsync("AddField", "Failed to add field", $"Field '{name.Trim()}' added.", ("name", name.Trim()), ("description", Clean(description)));
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> AddResearchArea(int fieldId, string name, string? description)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(name) == null) Fail("Failed to add research area: Name is required.");
            else await RunAsync("AddResearchArea", "Failed to add research area", $"Research area '{name.Trim()}' added.",
                ("name", name.Trim()), ("description", Clean(description)), ("field_id", fieldId));
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> AddSkill(string name, string? category, string? description)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(name) == null) Fail("Failed to add skill: Name is required.");
            else await RunAsync("AddSkill", "Failed to add skill", $"Skill '{name.Trim()}' added.",
                ("name", name.Trim()), ("category", Clean(category)), ("description", Clean(description)));
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> ClassifyProgram(int programId, int fieldId)
        {
            if (Deny(Role) is { } denied) return denied;
            await RunAsync("ClassifyProgram", "Failed to classify program", "Program classified.", ("program_id", programId), ("field_id", fieldId));
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> AddPrerequisite(int courseId, int prereqCourseId)
        {
            if (Deny(Role) is { } denied) return denied;
            if (courseId == prereqCourseId) Fail("Failed to add prerequisite: A course cannot be its own prerequisite.");
            else await RunAsync("AddPrerequisite", "Failed to add prerequisite", "Prerequisite added.", ("course_id", courseId), ("prereq_course_id", prereqCourseId));
            return RedirectToAction("Index");
        }

        // Partner universities: AddPartnerDepartment, AddPartnerProgram
        public async Task<IActionResult> Partners()
        {
            if (Deny(Role) is { } denied) return denied;

            var universities = await Lists.PartnerUniversities();
            var departments = await Lists.PartnerDepartments();
            var fields = await Lists.Fields();

            return View("ActionPage", new ActionPage
            {
                Title = "Partner Departments & Programs",
                Intro = "Add departments to partner universities and add their degree programs, each classified into a field.",
                Forms =
                {
                    new ActionForm
                    {
                        Id = "pdept", Button = "Add partner department", Action = "AddPartnerDepartment", Submit = "Add department",
                        Unavailable = universities.Count == 0 ? "Add a partner university first." : null,
                        Fields = { FormField.Select("partnerUniId", "Partner university", universities), new("name", "Name") { MaxLength = 150 }, new("description", "Description", "textarea", false) { MaxLength = 500 } }
                    },
                    new ActionForm
                    {
                        Id = "pprog", Button = "Add partner program", Action = "AddPartnerProgram", Submit = "Add program",
                        Unavailable = departments.Count == 0 ? "Add a partner department first." : fields.Count == 0 ? "Add a field first." : null,
                        Fields =
                        {
                            FormField.Select("pdeptId", "Partner department", departments),
                            new("name", "Name") { MaxLength = 150 },
                            new("degreeLevel", "Degree level") { MaxLength = 30, Placeholder = "Example: Master" },
                            FormField.Select("fieldId", "Field", fields),
                            new("description", "Description", "textarea", false) { MaxLength = 500 }
                        }
                    }
                }
            });
        }

        [HttpPost]
        public async Task<IActionResult> AddPartnerDepartment(int partnerUniId, string name, string? description)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(name) == null) Fail("Failed to add partner department: Name is required.");
            else await RunAsync("AddPartnerDepartment", "Failed to add partner department", $"Partner department '{name.Trim()}' added.",
                ("name", name.Trim()), ("description", Clean(description)), ("partner_uni_id", partnerUniId));
            return RedirectToAction("Partners");
        }

        [HttpPost]
        public async Task<IActionResult> AddPartnerProgram(int pdeptId, string name, string degreeLevel, int fieldId, string? description)
        {
            if (Deny(Role) is { } denied) return denied;
            if (Clean(name) == null || Clean(degreeLevel) == null) Fail("Failed to add partner program: Name and degree level are required.");
            else await RunAsync("AddPartnerProgram", "Failed to add partner program", $"Partner program '{name.Trim()}' added.",
                ("name", name.Trim()), ("degree_level", degreeLevel.Trim()), ("description", Clean(description)), ("pdept_id", pdeptId), ("field_id", fieldId));
            return RedirectToAction("Partners");
        }
    }
}
