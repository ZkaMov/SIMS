using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SIMS.Services;
using SIMS.Security;
using SIMS.Models;
using System;
using System.Linq;

namespace SIMS.Controllers
{
    public class StudentController : Controller
    {
        private readonly CsvService _csvService;

        public StudentController(CsvService csvService)
        {
            _csvService = csvService;
        }

        // View student list
        [RoleAuthorize("Admin", "Staff", "Teacher", "Student")]
        [HttpGet]
        public IActionResult Index(string searchString, int? classId, string? major)
        {
            string role = HttpContext.Session.GetString("Role") ?? "";
            string username = HttpContext.Session.GetString("Username") ?? "";
            string studentCode = HttpContext.Session.GetString("StudentCode") ?? "";

            var students = _csvService.GetStudents();
            var allClasses = _csvService.GetClassRooms();
            var activeEnrollments = _csvService.GetClassStudents()
                .Where(cs => string.Equals(
                    cs.Status?.Trim(),
                    "Active",
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

            var visibleClasses = allClasses;

            // Students can only view their own records.
            if (role == "Student")
            {
                students = students
                    .Where(s => string.Equals(
                        s.StudentCode?.Trim(),
                        studentCode.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();

                visibleClasses = _csvService.GetClassesForStudent(studentCode);
                var visibleClassIds = visibleClasses.Select(c => c.Id).ToHashSet();

                activeEnrollments = activeEnrollments
                    .Where(cs =>
                        visibleClassIds.Contains(cs.ClassId) &&
                        string.Equals(
                            cs.StudentCode?.Trim(),
                            studentCode.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
            // Teachers can only view students enrolled in classes they teach.
            else if (role == "Teacher")
            {
                visibleClasses = _csvService.GetClassesForTeacher(username);
                var teacherClassIds = visibleClasses.Select(c => c.Id).ToHashSet();

                if (classId.HasValue && !teacherClassIds.Contains(classId.Value))
                {
                    return Forbid();
                }

                activeEnrollments = activeEnrollments
                    .Where(cs => teacherClassIds.Contains(cs.ClassId))
                    .ToList();

                var allowedStudentCodes = activeEnrollments
                    .Where(cs => !classId.HasValue || cs.ClassId == classId.Value)
                    .Select(cs => cs.StudentCode?.Trim() ?? "")
                    .Where(code => !string.IsNullOrWhiteSpace(code))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                students = students
                    .Where(s => allowedStudentCodes.Contains(
                        s.StudentCode?.Trim() ?? ""))
                    .ToList();
            }
            else if (classId.HasValue)
            {
                var classStudentCodes = activeEnrollments
                    .Where(cs => cs.ClassId == classId.Value)
                    .Select(cs => cs.StudentCode?.Trim() ?? "")
                    .Where(code => !string.IsNullOrWhiteSpace(code))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                students = students
                    .Where(s => classStudentCodes.Contains(
                        s.StudentCode?.Trim() ?? ""))
                    .ToList();
            }

            // Major filter
            var allMajors = students
                .Select(s => s.Major?.Trim() ?? "")
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(m => m)
                .ToList();

            if (!string.IsNullOrWhiteSpace(major))
            {
                students = students
                    .Where(s => string.Equals(
                        s.Major?.Trim(),
                        major.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            // Search is applied after the role restriction.
            if (!string.IsNullOrWhiteSpace(searchString))
            {
                students = students
                    .Where(s =>
                        (s.StudentCode ?? "").Contains(
                            searchString.Trim(),
                            StringComparison.OrdinalIgnoreCase) ||
                        (s.FullName ?? "").Contains(
                            searchString.Trim(),
                            StringComparison.OrdinalIgnoreCase) ||
                        (s.Major ?? "").Contains(
                            searchString.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            ViewBag.SearchString = searchString;
            ViewBag.SelectedClassId = classId;
            ViewBag.SelectedMajor = major;
            ViewBag.Majors = allMajors;
            ViewBag.Role = role;
            ViewBag.Courses = _csvService.GetCourses();
            ViewBag.Classes = visibleClasses.OrderBy(c => c.ClassCode).ToList();
            ViewBag.ClassStudents = activeEnrollments;

            return View(students);
        }

        // Create student - Admin and Staff only
        [RoleAuthorize("Admin", "Staff")]
        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Courses = _csvService.GetCourses();
            return View();
        }

        [RoleAuthorize("Admin", "Staff")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Student student)
        {
            ViewBag.Courses = _csvService.GetCourses();

            if (string.IsNullOrWhiteSpace(student.StudentCode) ||
                string.IsNullOrWhiteSpace(student.FullName))
            {
                ViewBag.Error =
                    "Student Code and Full Name are required.";

                return View(student);
            }

            student.StudentCode = student.StudentCode.Trim();
            student.FullName = student.FullName.Trim();

            var students = _csvService.GetStudents();

            if (students.Any(s => string.Equals(
                (s.StudentCode ?? "").Trim(),
                student.StudentCode,
                StringComparison.OrdinalIgnoreCase)))
            {
                ViewBag.Error = "Student Code already exists.";
                return View(student);
            }

            var courses = _csvService.GetCourses();

            if (!courses.Any(c => c.Id == student.CourseId))
            {
                ViewBag.Error = "Please select a valid course.";
                return View(student);
            }

            student.Email = student.Email?.Trim() ?? "";
            student.Phone = student.Phone?.Trim() ?? "";
            student.AcademicRecord = student.AcademicRecord?.Trim() ?? "";
            student.Major = student.Major?.Trim() ?? "";

            _csvService.AddStudent(student);

            TempData["Success"] = "Student created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Edit student - Admin and Staff only
        [RoleAuthorize("Admin", "Staff")]
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var student = _csvService.GetStudents()
                .FirstOrDefault(s => s.Id == id);

            if (student == null)
                return NotFound();

            ViewBag.Courses = _csvService.GetCourses();

            return View(student);
        }

        [RoleAuthorize("Admin", "Staff")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Student student)
        {
            ViewBag.Courses = _csvService.GetCourses();

            var students = _csvService.GetStudents();

            if (!students.Any(s => s.Id == student.Id))
                return NotFound();

            if (string.IsNullOrWhiteSpace(student.StudentCode) ||
                string.IsNullOrWhiteSpace(student.FullName))
            {
                ViewBag.Error =
                    "Student Code and Full Name are required.";

                return View(student);
            }

            student.StudentCode = student.StudentCode.Trim();
            student.FullName = student.FullName.Trim();

            if (students.Any(s =>
                s.Id != student.Id &&
                string.Equals(
                    (s.StudentCode ?? "").Trim(),
                    student.StudentCode,
                    StringComparison.OrdinalIgnoreCase)))
            {
                ViewBag.Error = "Student Code already exists.";
                return View(student);
            }

            var courses = _csvService.GetCourses();

            if (!courses.Any(c => c.Id == student.CourseId))
            {
                ViewBag.Error = "Please select a valid course.";
                return View(student);
            }

            student.Email = student.Email?.Trim() ?? "";
            student.Phone = student.Phone?.Trim() ?? "";
            student.AcademicRecord = student.AcademicRecord?.Trim() ?? "";
            student.Major = student.Major?.Trim() ?? "";

            _csvService.UpdateStudent(student);

            TempData["Success"] = "Student updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Delete student - Admin and Staff only
        [RoleAuthorize("Admin", "Staff")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var student = _csvService.GetStudents()
                .FirstOrDefault(s => s.Id == id);

            if (student == null)
            {
                TempData["Error"] = "Student not found.";
                return RedirectToAction(nameof(Index));
            }

            _csvService.DeleteStudent(id);

            TempData["Success"] = "Student deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}