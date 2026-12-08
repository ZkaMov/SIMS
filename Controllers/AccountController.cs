
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SIMS.Services;
using System;
using System.Linq;

namespace SIMS.Controllers
{
    public class AccountController : Controller
    {
        private readonly CsvService _csvService;

        public AccountController(CsvService csvService)
        {
            _csvService = csvService;
        }

        // Display login page
        [HttpGet]
        public IActionResult Login()
        {
            if (!string.IsNullOrEmpty(
                HttpContext.Session.GetString("Username")))
            {
                string role =
                    HttpContext.Session.GetString("Role") ?? "";

                if (role == "Teacher")
                    return RedirectToAction("Index", "Class");

                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // Process login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrEmpty(password))
            {
                ViewBag.Error =
                    "Please enter your username and password.";

                return View();
            }

            username = username.Trim();

            var user = _csvService.GetUsers().FirstOrDefault(u =>
                string.Equals(
                    u.Username?.Trim(),
                    username,
                    StringComparison.OrdinalIgnoreCase) &&
                u.Password == password);

            if (user == null)
            {
                ViewBag.Error = "Invalid username or password.";
                return View();
            }

            // Check account role
            if (user.Role != "Admin" &&
                user.Role != "Staff" &&
                user.Role != "Student" &&
                user.Role != "Teacher")
            {
                ViewBag.Error = "This account has an invalid role.";
                return View();
            }

            // Validate Student account
            if (user.Role == "Student")
            {
                if (string.IsNullOrWhiteSpace(user.StudentCode))
                {
                    ViewBag.Error =
                        "This account is not linked to a student record.";

                    return View();
                }

                bool studentExists = _csvService.GetStudents().Any(s =>
                    string.Equals(
                        s.StudentCode?.Trim(),
                        user.StudentCode.Trim(),
                        StringComparison.OrdinalIgnoreCase));

                if (!studentExists)
                {
                    ViewBag.Error =
                        "The linked student record could not be found.";

                    return View();
                }
            }

            // Validate Teacher account
            if (user.Role == "Teacher")
            {
                if (string.IsNullOrWhiteSpace(user.Username))
                {
                    ViewBag.Error =
                        "Invalid teacher account.";

                    return View();
                }
            }

            // Clear old session data
            HttpContext.Session.Clear();

            // Create new session
            HttpContext.Session.SetString(
                "Username", user.Username);

            HttpContext.Session.SetString(
                "Role", user.Role);

            HttpContext.Session.SetString(
                "StudentCode", user.StudentCode ?? "");

            // Redirect by role
            if (user.Role == "Admin")
            {
                return RedirectToAction("Index", "Home");
            }

            if (user.Role == "Teacher")
            {
                return RedirectToAction("Index", "Class");
            }

            if (user.Role == "Student")
            {
                return RedirectToAction("Index", "Student");
            }

            return RedirectToAction("Index", "Student");
        }

        // User Profile
        [HttpGet]
        public IActionResult Profile()
        {
            var username = HttpContext.Session.GetString("Username");
            var role = HttpContext.Session.GetString("Role") ?? "";

            if (string.IsNullOrWhiteSpace(username))
                return RedirectToAction("Login");

            var user = _csvService.GetUsers().FirstOrDefault(u =>
                string.Equals(u.Username?.Trim(), username.Trim(), StringComparison.OrdinalIgnoreCase));

            if (user == null)
                return RedirectToAction("Login");

            var allCourses = _csvService.GetCourses();
            var allClasses = _csvService.GetClassRooms();

            ViewBag.User = user;
            ViewBag.Role = role;
            ViewBag.Username = user.Username;

            if (role == "Student")
            {
                string studentCode = HttpContext.Session.GetString("StudentCode") ?? user.StudentCode ?? "";
                var student = _csvService.GetStudents().FirstOrDefault(s =>
                    string.Equals(s.StudentCode?.Trim(), studentCode.Trim(), StringComparison.OrdinalIgnoreCase));

                var myClasses = _csvService.GetClassesForStudent(studentCode);
                var courseIds = _csvService.GetEnrolledCourseIdsForStudent(studentCode);
                var myCourses = allCourses.Where(c => courseIds.Contains(c.Id)).ToList();

                ViewBag.Student = student;
                ViewBag.MyClasses = myClasses;
                ViewBag.MyCourses = myCourses;
                ViewBag.GradeCount = _csvService.GetGrades()
                    .Count(g => string.Equals(g.StudentCode?.Trim(), studentCode.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            else if (role == "Teacher")
            {
                var myClasses = _csvService.GetClassesForTeacher(user.Username);
                var classIds = myClasses.Select(c => c.Id).ToHashSet();
                var myCourses = allCourses.Where(c => myClasses.Any(mc => mc.CourseId == c.Id)).ToList();
                int studentCount = _csvService.GetClassStudents()
                    .Where(cs => classIds.Contains(cs.ClassId) &&
                                 string.Equals(cs.Status?.Trim(), "Active", StringComparison.OrdinalIgnoreCase))
                    .Select(cs => cs.StudentCode?.Trim() ?? "")
                    .Where(c => !string.IsNullOrWhiteSpace(c))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count();

                int lessonCount = _csvService.GetSchedules()
                    .Count(s => myClasses.Any(c =>
                        string.Equals(s.ClassName?.Trim(), c.ClassCode?.Trim(), StringComparison.OrdinalIgnoreCase)));

                ViewBag.MyClasses = myClasses;
                ViewBag.MyCourses = myCourses;
                ViewBag.TeacherStudentCount = studentCount;
                ViewBag.TeacherLessonCount = lessonCount;
            }
            else
            {
                ViewBag.TotalStudents = _csvService.GetStudents().Count;
                ViewBag.TotalCourses = allCourses.Count;
                ViewBag.TotalClasses = allClasses.Count;
                ViewBag.TotalUsers = _csvService.GetUsers().Count;
            }

            return View();
        }

        // Log out
        [HttpGet]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();

            return RedirectToAction("Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult LogoutPost()
        {
            HttpContext.Session.Clear();

            return RedirectToAction("Login");
        }
    }
}
