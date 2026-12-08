
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SIMS.Models;
using SIMS.Services;
using SIMS.Security;
using System;
using System.Linq;

namespace SIMS.Controllers
{
    public class ClassController : Controller
    {
        private readonly CsvService _service;

        public ClassController(CsvService service)
        {
            _service = service;
        }

        private string Role =>
            HttpContext.Session.GetString("Role") ?? "";

        private string Username =>
            HttpContext.Session.GetString("Username") ?? "";

        private IActionResult? CheckLogin()
        {
            if (string.IsNullOrWhiteSpace(Username))
                return RedirectToAction("Login", "Account");

            return null;
        }

        // CLASS LIST

        [RoleAuthorize("Admin", "Staff", "Teacher", "Student")]
        [HttpGet]
        public IActionResult Index(string? search)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var classes = _service.GetClassRooms();

            if (Role == "Teacher")
            {
                classes = _service.GetClassesForTeacher(Username);
            }
            else if (Role == "Student")
            {
                string studentCode =
                    HttpContext.Session.GetString("StudentCode") ?? "";

                classes = _service.GetClassesForStudent(studentCode);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                classes = classes.Where(x =>
                    (x.ClassCode ?? "").Contains(
                        search.Trim(),
                        StringComparison.OrdinalIgnoreCase) ||
                    (x.ClassName ?? "").Contains(
                        search.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var visibleClassIds = classes.Select(c => c.Id).ToHashSet();
            var classStudents = _service.GetClassStudents()
                .Where(cs =>
                    Role == "Admin" ||
                    Role == "Staff" ||
                    visibleClassIds.Contains(cs.ClassId))
                .ToList();

            ViewBag.Role = Role;
            ViewBag.Search = search;
            ViewBag.Courses = _service.GetCourses();
            ViewBag.ClassStudents = classStudents;

            return View(classes.OrderBy(x => x.ClassCode).ToList());
        }

        // CLASS DETAILS

        [RoleAuthorize("Admin", "Staff", "Teacher", "Student")]
        [HttpGet]
        public IActionResult Details(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var item = _service.GetClassRooms()
                .FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound();

            if (!CanAccessClass(item))
                return Forbid();

            var memberships = _service.GetActiveStudentsInClass(id);
            var allStudents = _service.GetStudents();

            var students = memberships
                .Select(m => allStudents.FirstOrDefault(s =>
                    string.Equals(
                        s.StudentCode,
                        m.StudentCode,
                        StringComparison.OrdinalIgnoreCase)))
                .Where(s => s != null)
                .ToList();

            var classAssignments = _service.GetAssignments()
                .Where(a => a.ClassId == item.Id)
                .ToList();
            var assignmentIds = classAssignments.Select(a => a.Id).ToHashSet();
            var classSubmissions = _service.GetAssignmentSubmissions()
                .Where(s => assignmentIds.Contains(s.AssignmentId))
                .ToList();

            ViewBag.Students = students;
            ViewBag.Role = Role;
            ViewBag.Course = _service.GetCourses()
                .FirstOrDefault(x => x.Id == item.CourseId);
            ViewBag.ClassAssignments = classAssignments;
            ViewBag.ClassSubmissions = classSubmissions;

            return View(item);
        }

        // CREATE CLASS

        [RoleAuthorize("Admin")]
        [HttpGet]
        public IActionResult Create()
        {
            var check = CheckLogin();
            if (check != null) return check;

            LoadFormData();

            return View();
        }

        [RoleAuthorize("Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(ClassRoom item, DateTime? startDate, DateTime? endDate)
        {
            var check = CheckLogin();
            if (check != null) return check;

            LoadFormData();
            ApplyAcademicYearDates(item, startDate, endDate);

            if (!ValidateClass(item))
                return View(item);

            bool duplicate = _service.GetClassRooms().Any(x =>
                string.Equals(
                    x.ClassCode,
                    item.ClassCode.Trim(),
                    StringComparison.OrdinalIgnoreCase));

            if (duplicate)
            {
                ModelState.AddModelError(
                    "ClassCode",
                    "Class code already exists.");

                return View(item);
            }

            item.ClassCode = item.ClassCode.Trim();
            item.ClassName = item.ClassName.Trim();
            item.TeacherUsername = item.TeacherUsername.Trim();
            item.Semester = item.Semester.Trim();
            item.AcademicYear = item.AcademicYear.Trim();
            item.Description = item.Description?.Trim() ?? "";

            _service.AddClassRoom(item);

            TempData["Success"] = "Class created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // EDIT CLASS

        [RoleAuthorize("Admin")]
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var item = _service.GetClassRooms()
                .FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound();

            LoadFormData();
            PopulateAcademicYearDates(item.AcademicYear);

            return View(item);
        }

        [RoleAuthorize("Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(ClassRoom item, DateTime? startDate, DateTime? endDate)
        {
            var check = CheckLogin();
            if (check != null) return check;

            LoadFormData();
            ApplyAcademicYearDates(item, startDate, endDate);

            var classes = _service.GetClassRooms();

            if (!classes.Any(x => x.Id == item.Id))
                return NotFound();

            if (!ValidateClass(item))
                return View(item);

            bool duplicate = classes.Any(x =>
                x.Id != item.Id &&
                string.Equals(
                    x.ClassCode,
                    item.ClassCode.Trim(),
                    StringComparison.OrdinalIgnoreCase));

            if (duplicate)
            {
                ModelState.AddModelError(
                    "ClassCode",
                    "Class code already exists.");

                return View(item);
            }

            item.ClassCode = item.ClassCode.Trim();
            item.ClassName = item.ClassName.Trim();
            item.TeacherUsername = item.TeacherUsername.Trim();
            item.Semester = item.Semester.Trim();
            item.AcademicYear = item.AcademicYear.Trim();
            item.Description = item.Description?.Trim() ?? "";

            _service.UpdateClassRoom(item);

            TempData["Success"] = "Class updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // DELETE CLASS

        [RoleAuthorize("Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var item = _service.GetClassRooms()
                .FirstOrDefault(x => x.Id == id);

            if (item == null)
            {
                TempData["Error"] = "Class not found.";
                return RedirectToAction(nameof(Index));
            }

            bool deleted = _service.DeleteClassRoom(id);

            TempData[deleted ? "Success" : "Error"] = deleted
                ? "Class deleted successfully."
                : "Class cannot be deleted because it has enrollment records.";

            return RedirectToAction(nameof(Index));
        }

        // ADD STUDENT TO CLASS

        [RoleAuthorize("Admin", "Staff")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddStudent(int classId, string studentCode)
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (string.IsNullOrWhiteSpace(studentCode))
            {
                TempData["Error"] = "Please enter a student code.";
                return RedirectToAction(nameof(Details), new { id = classId });
            }

            bool added = _service.AddStudentToClass(
                classId,
                studentCode.Trim());

            TempData[added ? "Success" : "Error"] = added
                ? "Student added to class successfully."
                : "Student could not be added. Check the student code, enrollment or class capacity.";

            return RedirectToAction(nameof(Details), new { id = classId });
        }

        // REMOVE STUDENT FROM CLASS

        [RoleAuthorize("Admin", "Staff")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveStudent(int classId, string studentCode)
        {
            var check = CheckLogin();
            if (check != null) return check;

            bool removed = _service.RemoveStudentFromClass(
                classId,
                studentCode);

            TempData[removed ? "Success" : "Error"] = removed
                ? "Student removed from class."
                : "Student enrollment was not found.";

            return RedirectToAction(nameof(Details), new { id = classId });
        }

        // ACCESS PERMISSIONS

        private bool CanAccessClass(ClassRoom item)
        {
            if (Role == "Admin" || Role == "Staff")
                return true;

            if (Role == "Teacher")
            {
                return string.Equals(
                    item.TeacherUsername?.Trim(),
                    Username.Trim(),
                    StringComparison.OrdinalIgnoreCase);
            }

            if (Role == "Student")
            {
                string studentCode =
                    HttpContext.Session.GetString("StudentCode") ?? "";

                return _service.GetActiveStudentsInClass(item.Id)
                    .Any(x => string.Equals(
                        x.StudentCode?.Trim(),
                        studentCode.Trim(),
                        StringComparison.OrdinalIgnoreCase));
            }

            return false;
        }

        // FORM DATA

        private void LoadFormData()
        {
            ViewBag.Courses = _service.GetCourses();

            ViewBag.Teachers = _service.GetUsers()
                .Where(x => string.Equals(
                    x.Role,
                    "Teacher",
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        private void ApplyAcademicYearDates(ClassRoom item, DateTime? startDate, DateTime? endDate)
        {
            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd") ?? "";
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd") ?? "";

            if (startDate.HasValue && endDate.HasValue)
            {
                if (endDate.Value <= startDate.Value)
                {
                    ModelState.AddModelError("AcademicYear", "End date must be later than start date.");
                    item.AcademicYear = "";
                }
                else
                {
                    item.AcademicYear = $"{startDate.Value:yyyy-MM-dd} - {endDate.Value:yyyy-MM-dd}";
                }
            }
            else if (string.IsNullOrWhiteSpace(item.AcademicYear))
            {
                ModelState.AddModelError("AcademicYear", "Please select both start date and end date.");
            }
        }

        private void PopulateAcademicYearDates(string? academicYear)
        {
            ViewBag.StartDate = "";
            ViewBag.EndDate = "";

            if (string.IsNullOrWhiteSpace(academicYear))
                return;

            var parts = academicYear.Split(" - ", StringSplitOptions.TrimEntries);
            if (parts.Length == 2 &&
                DateTime.TryParse(parts[0], out var start) &&
                DateTime.TryParse(parts[1], out var end))
            {
                ViewBag.StartDate = start.ToString("yyyy-MM-dd");
                ViewBag.EndDate = end.ToString("yyyy-MM-dd");
            }
        }

        // CLASS VALIDATION

        private bool ValidateClass(ClassRoom item)
        {
            if (string.IsNullOrWhiteSpace(item.ClassCode))
                ModelState.AddModelError(
                    "ClassCode",
                    "Class code is required.");

            if (string.IsNullOrWhiteSpace(item.ClassName))
                ModelState.AddModelError(
                    "ClassName",
                    "Class name is required.");

            if (!_service.GetCourses().Any(x => x.Id == item.CourseId))
                ModelState.AddModelError(
                    "CourseId",
                    "Please select a valid course.");

            if (string.IsNullOrWhiteSpace(item.TeacherUsername) ||
                !_service.GetUsers().Any(x =>
                    string.Equals(
                        x.Role,
                        "Teacher",
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(
                        x.Username,
                        item.TeacherUsername.Trim(),
                        StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(
                    "TeacherUsername",
                    "Please select a valid teacher account.");
            }

            if (string.IsNullOrWhiteSpace(item.Semester))
                ModelState.AddModelError(
                    "Semester",
                    "Semester is required.");

            if (string.IsNullOrWhiteSpace(item.AcademicYear))
                ModelState.AddModelError(
                    "AcademicYear",
                    "Academic year is required.");

            if (item.MaxStudents < 1)
                ModelState.AddModelError(
                    "MaxStudents",
                    "Maximum students must be at least 1.");

            return ModelState.IsValid;
        }
    }
}
