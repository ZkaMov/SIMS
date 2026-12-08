
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SIMS.Models;
using SIMS.Services;
using System;
using System.Linq;

namespace SIMS.Controllers
{
    public class GradeController : Controller
    {
        private readonly CsvService _service;

        public GradeController(CsvService service)
        {
            _service = service;
        }

        private string Role =>
            HttpContext.Session.GetString("Role") ?? "";

        private bool IsLoggedIn =>
            !string.IsNullOrEmpty(
                HttpContext.Session.GetString("Username"));

        private IActionResult? CheckLogin()
        {
            if (!IsLoggedIn)
                return RedirectToAction("Login", "Account");

            return null;
        }

        // LOAD STUDENTS AND COURSES
        private void LoadStudents()
        {
            ViewBag.Students = _service.GetStudents();
            ViewBag.Courses = _service.GetCourses();
        }

        // AUTOMATICALLY GET STUDENT AND COURSE INFORMATION
        private bool AssignStudentInformation(Grade grade)
        {
            var student = _service.GetStudents()
                .FirstOrDefault(x =>
                    x.StudentCode == grade.StudentCode);

            if (student == null)
            {
                ModelState.AddModelError(
                    "StudentCode",
                    "Please select a valid student.");

                return false;
            }

            var course = _service.GetCourses()
                .FirstOrDefault(x =>
                    x.Id == student.CourseId);

            if (course == null)
            {
                ModelState.AddModelError(
                    "StudentCode",
                    "The selected student does not have a valid course.");

                return false;
            }

            grade.StudentName = student.FullName;
            grade.CourseCode = course.CourseCode;
            grade.Subject = course.CourseName;

            return true;
        }

        // VIEW GRADES
        public IActionResult Index(string? search)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var grades = _service.GetGrades();

            // Students can only view their own grades.
            if (Role == "Student")
            {
                string studentCode =
                    HttpContext.Session.GetString("StudentCode") ?? "";

                grades = grades.Where(x =>
                    x.StudentCode == studentCode).ToList();
            }
            else if (Role != "Admin" && Role != "Staff")
            {
                return Forbid();
            }

            // Search grades for Admin and Staff.
            if (!string.IsNullOrWhiteSpace(search) &&
                Role != "Student")
            {
                grades = grades.Where(x =>
                    x.StudentCode.Contains(
                        search, StringComparison.OrdinalIgnoreCase) ||
                    x.StudentName.Contains(
                        search, StringComparison.OrdinalIgnoreCase) ||
                    x.Subject.Contains(
                        search, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            // Calculate the displayed result using both
            // academic scores and attendance.
            foreach (var grade in grades)
            {
                bool attendanceFailed =
                    _service.HasAttendanceFailure(grade);

                grade.Result =
                    grade.TotalScore >= 5 && !attendanceFailed
                    ? "Pass"
                    : "Fail";
            }

            ViewBag.Role = Role;
            ViewBag.Search = search;

            return View(grades);
        }

        // CREATE GRADE - ADMIN AND STAFF
        [HttpGet]
        public IActionResult Create()
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (Role != "Admin" && Role != "Staff")
                return Forbid();

            LoadStudents();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Grade grade)
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (Role != "Admin" && Role != "Staff")
                return Forbid();

            AssignStudentInformation(grade);

            if (!ValidateGrade(grade))
            {
                LoadStudents();
                return View(grade);
            }

            grade.Result = grade.TotalScore >= 5
                ? "Pass"
                : "Fail";

            _service.AddGrade(grade);

            TempData["Success"] =
                "Grade added successfully.";

            return RedirectToAction(nameof(Index));
        }

        // EDIT GRADE - ADMIN AND STAFF
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (Role != "Admin" && Role != "Staff")
                return Forbid();

            var grade = _service.GetGrades()
                .FirstOrDefault(x => x.Id == id);

            if (grade == null)
                return NotFound();

            LoadStudents();

            return View(grade);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(Grade grade)
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (Role != "Admin" && Role != "Staff")
                return Forbid();

            var existingGrade = _service.GetGrades()
                .FirstOrDefault(x => x.Id == grade.Id);

            if (existingGrade == null)
                return NotFound();

            AssignStudentInformation(grade);

            if (!ValidateGrade(grade))
            {
                LoadStudents();
                return View(grade);
            }

            grade.Result = grade.TotalScore >= 5
                ? "Pass"
                : "Fail";

            _service.UpdateGrade(grade);

            TempData["Success"] =
                "Grade updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // DELETE GRADE - ADMIN ONLY
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (Role != "Admin")
                return Forbid();

            _service.DeleteGrade(id);

            TempData["Success"] =
                "Grade deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        // VALIDATE GRADE
        private bool ValidateGrade(Grade grade)
        {
            if (grade.AssignmentGrade < 0 ||
                grade.AssignmentGrade > 10)
            {
                ModelState.AddModelError(
                    "AssignmentGrade",
                    "Score must be between 0 and 10.");
            }

            if (grade.ExamGrade < 0 ||
                grade.ExamGrade > 10)
            {
                ModelState.AddModelError(
                    "ExamGrade",
                    "Score must be between 0 and 10.");
            }

            if (grade.FinalGrade < 0 ||
                grade.FinalGrade > 10)
            {
                ModelState.AddModelError(
                    "FinalGrade",
                    "Score must be between 0 and 10.");
            }

            if (string.IsNullOrWhiteSpace(grade.Semester))
            {
                ModelState.AddModelError(
                    "Semester",
                    "Semester is required.");
            }

            if (string.IsNullOrWhiteSpace(grade.AcademicYear))
            {
                ModelState.AddModelError(
                    "AcademicYear",
                    "Academic year is required.");
            }

            return ModelState.IsValid;
        }
    }
}
