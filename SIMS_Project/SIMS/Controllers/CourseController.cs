using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SIMS.Services;
using SIMS.Security;
using SIMS.Models;
using System;
using System.Linq;

namespace SIMS.Controllers
{
    public class CourseController : Controller
    {
        private readonly CsvService _csvService;

        public CourseController(CsvService csvService)
        {
            _csvService = csvService;
        }

        // View course list
        [RoleAuthorize("Admin", "Staff", "Teacher", "Student")]
        public IActionResult Index()
        {
            string role = HttpContext.Session.GetString("Role") ?? "";
            string username = HttpContext.Session.GetString("Username") ?? "";
            string studentCode = HttpContext.Session.GetString("StudentCode") ?? "";

            var courses = _csvService.GetCourses();

            if (role == "Student")
            {
                var student = _csvService.GetStudents().FirstOrDefault(s =>
                    string.Equals(
                        s.StudentCode?.Trim(),
                        studentCode.Trim(),
                        StringComparison.OrdinalIgnoreCase));

                var enrolledClasses = _csvService.GetClassesForStudent(studentCode);
                var enrolledCourseIds = _csvService.GetEnrolledCourseIdsForStudent(studentCode);

                ViewBag.PrimaryCourseId = student?.CourseId ?? 0;
                ViewBag.EnrolledCourseIds = enrolledCourseIds;
                ViewBag.EnrolledClasses = enrolledClasses;
            }
            else if (role == "Teacher")
            {
                var teachingClasses = _csvService.GetClassesForTeacher(username);
                var teachingCourseIds = teachingClasses
                    .Select(c => c.CourseId)
                    .Where(id => id > 0)
                    .ToHashSet();

                ViewBag.TeachingCourseIds = teachingCourseIds;
                ViewBag.TeachingClasses = teachingClasses;
            }

            ViewBag.Role = role;

            return View(courses);
        }

        // View course details
        [RoleAuthorize("Admin", "Staff", "Teacher", "Student")]
        [HttpGet]
        public IActionResult Details(int id)
        {
            var course = _csvService.GetCourses()
                .FirstOrDefault(c => c.Id == id);

            if (course == null)
                return NotFound();

            string role = HttpContext.Session.GetString("Role") ?? "";
            if (role == "Student")
            {
                string studentCode = HttpContext.Session.GetString("StudentCode") ?? "";
                ViewBag.IsEnrolled = _csvService.GetEnrolledCourseIdsForStudent(studentCode).Contains(id);
                ViewBag.EnrolledClasses = _csvService.GetClassesForStudent(studentCode)
                    .Where(c => c.CourseId == id)
                    .ToList();
            }

            ViewBag.Role = role;

            return View(course);
        }

        // Create course - Admin only
        [RoleAuthorize("Admin")]
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [RoleAuthorize("Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Course course)
        {
            if (string.IsNullOrWhiteSpace(course.CourseCode) ||
                string.IsNullOrWhiteSpace(course.CourseName))
            {
                ViewBag.Error =
                    "Course Code and Course Name are required.";

                return View(course);
            }

            if (course.MaxStudents < 0)
            {
                ViewBag.Error =
                    "Maximum students cannot be negative.";

                return View(course);
            }

            course.CourseCode = course.CourseCode.Trim();
            course.CourseName = course.CourseName.Trim();
            course.Description = course.Description?.Trim() ?? "";

            var courses = _csvService.GetCourses();

            if (courses.Any(c => string.Equals(
                c.CourseCode?.Trim(),
                course.CourseCode,
                StringComparison.OrdinalIgnoreCase)))
            {
                ViewBag.Error = "Course Code already exists.";
                return View(course);
            }

            _csvService.AddCourse(course);

            TempData["Success"] = "Course created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Edit course - Admin only
        [RoleAuthorize("Admin")]
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var course = _csvService.GetCourses()
                .FirstOrDefault(c => c.Id == id);

            if (course == null)
                return NotFound();

            return View(course);
        }

        [RoleAuthorize("Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Course course)
        {
            if (string.IsNullOrWhiteSpace(course.CourseCode) ||
                string.IsNullOrWhiteSpace(course.CourseName))
            {
                ViewBag.Error =
                    "Course Code and Course Name are required.";

                return View(course);
            }

            if (course.MaxStudents < 0)
            {
                ViewBag.Error =
                    "Maximum students cannot be negative.";

                return View(course);
            }

            var courses = _csvService.GetCourses();

            if (!courses.Any(c => c.Id == course.Id))
                return NotFound();

            course.CourseCode = course.CourseCode.Trim();
            course.CourseName = course.CourseName.Trim();
            course.Description = course.Description?.Trim() ?? "";

            if (courses.Any(c =>
                c.Id != course.Id &&
                string.Equals(
                    c.CourseCode?.Trim(),
                    course.CourseCode,
                    StringComparison.OrdinalIgnoreCase)))
            {
                ViewBag.Error = "Course Code already exists.";
                return View(course);
            }

            _csvService.UpdateCourse(course);

            TempData["Success"] = "Course updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Delete course - Admin only
        [RoleAuthorize("Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var course = _csvService.GetCourses()
                .FirstOrDefault(c => c.Id == id);

            if (course == null)
            {
                TempData["Error"] = "Course not found.";
                return RedirectToAction(nameof(Index));
            }

            bool deleted = _csvService.DeleteCourse(id);

            if (!deleted)
            {
                TempData["Error"] =
                    "This course cannot be deleted because one or more students are linked to it.";
            }
            else
            {
                TempData["Success"] = "Course deleted successfully.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}