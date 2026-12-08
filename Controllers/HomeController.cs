
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SIMS.Services;
using System;
using System.Linq;

namespace SIMS.Controllers
{
    public class HomeController : Controller
    {
        private readonly CsvService _csvService;
        private readonly SchoolDataService _schoolService;

        public HomeController(
            CsvService csvService,
            SchoolDataService schoolService)
        {
            _csvService = csvService;
            _schoolService = schoolService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var username =
                HttpContext.Session.GetString("Username");

            var role =
                HttpContext.Session.GetString("Role");

            if (string.IsNullOrEmpty(username))
            {
                return RedirectToAction("Login", "Account");
            }

            var students = _csvService.GetStudents();
            var courses = _csvService.GetCourses();
            var users = _schoolService.GetUsers();
            var tuitions = _schoolService.GetTuitions();

            ViewBag.Username = username;
            ViewBag.Role = role;

            if (role == "Student")
            {
                string studentCode = HttpContext.Session.GetString("StudentCode") ?? "";
                var studentClasses = _csvService.GetClassesForStudent(studentCode);
                var enrolledCourseIds = _csvService.GetEnrolledCourseIdsForStudent(studentCode);
                var studentCourses = courses
                    .Where(c => enrolledCourseIds.Contains(c.Id))
                    .ToList();

                ViewBag.MyClasses = studentClasses;
                ViewBag.MyCourses = studentCourses;
                ViewBag.TotalStudents = studentClasses.Count;
                ViewBag.TotalCourses = studentCourses.Count;
            }
            else if (role == "Teacher")
            {
                var teacherClasses = _csvService.GetClassesForTeacher(username);
                var teacherClassIds = teacherClasses.Select(c => c.Id).ToHashSet();
                var teacherStudentCount = _csvService.GetClassStudents()
                    .Where(cs =>
                        teacherClassIds.Contains(cs.ClassId) &&
                        string.Equals(cs.Status?.Trim(), "Active", StringComparison.OrdinalIgnoreCase))
                    .Select(cs => cs.StudentCode?.Trim() ?? "")
                    .Where(code => !string.IsNullOrWhiteSpace(code))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count();

                ViewBag.MyClasses = teacherClasses;
                ViewBag.TotalStudents = teacherStudentCount;
                ViewBag.TotalCourses = teacherClasses
                    .Select(c => c.CourseId)
                    .Distinct()
                    .Count();
            }
            else
            {
                ViewBag.TotalStudents = students.Count;
                ViewBag.TotalCourses = courses.Count;
            }

            // Only Admin can see all account statistics.
            ViewBag.TotalUsers =
            role == "Admin" ? users.Count.ToString() : "Restricted";

            // Students created during the current month.
            int newStudents = students.Count(s =>
            {
                if (DateTime.TryParse(
                    s.DateOfBirth,
                    out DateTime date))
                {
                    // DateOfBirth is not the creation date.
                    // Do not use it to calculate new registrations.
                    return false;
                }

                return false;
            });

            ViewBag.NewStudents = "N/A";

            // Tuition statistics.
            if (role == "Admin" || role == "Staff")
            {
                ViewBag.TotalTuition =
                    tuitions.Sum(t => t.TuitionFee);

                ViewBag.TotalPaid =
                    tuitions.Sum(t => t.AmountPaid);

                ViewBag.TotalDebt =
                    tuitions.Sum(t =>
                        Math.Max(0, t.OutstandingBalance));

                ViewBag.UnpaidStudents =
                    tuitions
                        .Where(t => t.OutstandingBalance > 0)
                        .Select(t => t.StudentCode)
                        .Distinct()
                        .Count();
            }
            else
            {
                ViewBag.TotalTuition = null;
                ViewBag.TotalPaid = null;
                ViewBag.TotalDebt = null;
                ViewBag.UnpaidStudents = null;
            }

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}
