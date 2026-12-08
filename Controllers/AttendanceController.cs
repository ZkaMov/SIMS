
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SIMS.Models;
using SIMS.Services;
using SIMS.Security;
using System;
using System.Linq;

namespace SIMS.Controllers
{
    public class AttendanceController : Controller
    {
        private readonly CsvService _service;

        public AttendanceController(CsvService service)
        {
            _service = service;
        }

        private string Role =>
            HttpContext.Session.GetString("Role") ?? "";

        private string Username =>
            HttpContext.Session.GetString("Username") ?? "";

        private string StudentCode =>
            HttpContext.Session.GetString("StudentCode") ?? "";

        // ATTENDANCE LIST

        [RoleAuthorize("Admin", "Staff", "Teacher", "Student")]
        [HttpGet]
        public IActionResult Index(int? classId)
        {
            var records = _service.GetAttendances();
            var classes = _service.GetClassRooms();

            if (Role == "Student")
            {
                records = records
                    .Where(x => string.Equals(
                        x.StudentCode,
                        StudentCode,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
            else if (Role == "Teacher")
            {
                var teacherClassIds = classes
                    .Where(x => string.Equals(
                        x.TeacherUsername,
                        Username,
                        StringComparison.OrdinalIgnoreCase))
                    .Select(x => x.Id)
                    .ToList();

                records = records
                    .Where(x => teacherClassIds.Contains(x.ClassId))
                    .ToList();
            }

            if (classId.HasValue && Role != "Student")
            {
                if (Role == "Teacher" && !CanManageClass(classId.Value))
                    return Forbid();

                records = records
                    .Where(x => x.ClassId == classId.Value)
                    .ToList();
            }

            ViewBag.Role = Role;
            ViewBag.Classes = classes
                .Where(x =>
                    Role != "Teacher" ||
                    string.Equals(
                        x.TeacherUsername,
                        Username,
                        StringComparison.OrdinalIgnoreCase))
                .ToList();

            ViewBag.ClassId = classId;

            return View(records
                .OrderByDescending(x => x.StudyDate)
                .ToList());
        }

        // MARK ATTENDANCE

        [RoleAuthorize("Admin", "Teacher")]
        [HttpGet]
        public IActionResult Mark(int classId, string studyDate)
        {
            if (!CanManageClass(classId))
                return Forbid();

            if (!DateTime.TryParse(studyDate, out DateTime date))
                return BadRequest("Invalid study date.");

            var classItem = _service.GetClassRooms()
                .FirstOrDefault(x => x.Id == classId);

            if (classItem == null)
                return NotFound();

            ViewBag.Class = classItem;
            ViewBag.StudyDate = date.ToString("yyyy-MM-dd");

            var students = _service.GetActiveStudentsInClass(classId);
            var allStudents = _service.GetStudents();
            var records = _service.GetAttendances();

            ViewBag.Students = students
                .Select(x => new
                {
                    Enrollment = x,
                    Student = allStudents.FirstOrDefault(s =>
                        string.Equals(
                            s.StudentCode,
                            x.StudentCode,
                            StringComparison.OrdinalIgnoreCase)),
                    Attendance = records.FirstOrDefault(a =>
                        a.ClassId == classId &&
                        a.StudentCode == x.StudentCode &&
                        a.StudyDate == date.ToString("yyyy-MM-dd") &&
                        !a.IsMakeup)
                })
                .ToList();

            return View();
        }

        [RoleAuthorize("Admin", "Teacher")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Save(
            int classId,
            string studyDate,
            string[] studentCodes,
            string[] statuses,
            string[] notes)
        {
            if (!CanManageClass(classId))
                return Forbid();

            if (!DateTime.TryParse(studyDate, out DateTime date))
                return BadRequest("Invalid study date.");

            if (studentCodes == null || statuses == null ||
                studentCodes.Length != statuses.Length)
                return BadRequest("Invalid attendance data.");

            string normalizedDate = date.ToString("yyyy-MM-dd");

            var activeStudents = _service
                .GetActiveStudentsInClass(classId);

            for (int i = 0; i < studentCodes.Length; i++)
            {
                string code = studentCodes[i].Trim();
                string status = statuses[i];

                if (!activeStudents.Any(x =>
                    string.Equals(
                        x.StudentCode,
                        code,
                        StringComparison.OrdinalIgnoreCase)))
                    continue;

                if (status != "Present" &&
                    status != "Absent" &&
                    status != "Late" &&
                    status != "Excused")
                    continue;

                var existing = _service.GetAttendances()
                    .FirstOrDefault(x =>
                        x.ClassId == classId &&
                        string.Equals(
                            x.StudentCode,
                            code,
                            StringComparison.OrdinalIgnoreCase) &&
                        x.StudyDate == normalizedDate &&
                        !x.IsMakeup);

                var item = new Attendance
                {
                    ClassId = classId,
                    StudentCode = code,
                    StudyDate = normalizedDate,
                    Status = status,
                    Note = notes != null && i < notes.Length
                        ? notes[i]
                        : "",
                    RecordedBy = Username
                };

                if (existing == null)
                {
                    _service.AddAttendance(item);
                }
                else
                {
                    item.Id = existing.Id;
                    _service.UpdateAttendance(item);
                }
            }

            TempData["Success"] = "Attendance saved successfully.";

            return RedirectToAction(
                nameof(Index),
                new { classId });
        }

        // CREATE MAKEUP ATTENDANCE REQUEST

        [RoleAuthorize("Teacher")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RequestMakeup(
            int classId,
            string studentCode,
            int originalAttendanceId,
            string makeupDate,
            string note)
        {
            if (!CanManageClass(classId))
                return Forbid();

            var original = _service.GetAttendances()
                .FirstOrDefault(x =>
                    x.Id == originalAttendanceId &&
                    x.ClassId == classId &&
                    x.StudentCode == studentCode &&
                    !x.IsMakeup &&
                    (x.Status == "Absent" || x.Status == "Excused"));

            if (original == null)
            {
                TempData["Error"] = "Original absence record was not found.";
                return RedirectToAction(nameof(Index), new { classId });
            }

            if (!DateTime.TryParse(makeupDate, out DateTime date))
            {
                TempData["Error"] = "Invalid makeup date.";
                return RedirectToAction(nameof(Index), new { classId });
            }

            bool alreadyRequested = _service.GetAttendances().Any(x =>
                x.IsMakeup &&
                x.OriginalAttendanceId == originalAttendanceId);

            if (alreadyRequested)
            {
                TempData["Error"] = "A makeup request already exists.";
                return RedirectToAction(nameof(Index), new { classId });
            }

            _service.AddAttendance(new Attendance
            {
                ClassId = classId,
                StudentCode = studentCode,
                StudyDate = date.ToString("yyyy-MM-dd"),
                Status = "Present",
                Note = note ?? "",
                RecordedBy = Username,
                IsMakeup = true,
                OriginalAttendanceId = originalAttendanceId
            });

            TempData["Success"] = "Makeup attendance request created.";

            return RedirectToAction(nameof(Index), new { classId });
        }

        // APPROVE MAKEUP

        [RoleAuthorize("Admin", "Staff")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ApproveMakeup(int id)
        {
            var approved = _service.ApproveMakeupAttendance(
                id,
                Username);

            TempData[approved ? "Success" : "Error"] = approved
                ? "Makeup attendance approved."
                : "Makeup attendance could not be approved.";

            return RedirectToAction(nameof(Index));
        }

        // ACCESS CHECK

        private bool CanManageClass(int classId)
        {
            var item = _service.GetClassRooms()
                .FirstOrDefault(x => x.Id == classId);

            if (item == null)
                return false;

            if (Role == "Admin")
                return true;

            if (Role == "Teacher")
            {
                return string.Equals(
                    item.TeacherUsername,
                    Username,
                    StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        // ATTENDANCE SUMMARY
        [RoleAuthorize("Admin", "Staff", "Teacher", "Student")]
        [HttpGet]
        public IActionResult Summary(int classId)
        {
            var classItem = _service.GetClassRooms()
                .FirstOrDefault(x => x.Id == classId);

            if (classItem == null)
                return NotFound();

            if (Role == "Teacher" && !CanManageClass(classId))
                return Forbid();

            if (Role == "Student")
            {
                bool enrolled = _service.GetActiveStudentsInClass(classId)
                    .Any(x => string.Equals(
                        x.StudentCode,
                        StudentCode,
                        StringComparison.OrdinalIgnoreCase));

                if (!enrolled)
                    return Forbid();

                var ownSummary = new[]
                {
                    _service.GetAttendanceSummary(classId, StudentCode)
                };

                ViewBag.Role = Role;
                ViewBag.Class = classItem;

                return View(ownSummary);
            }

            var summaries = _service.GetClassAttendanceSummaries(classId);

            ViewBag.Role = Role;
            ViewBag.Class = classItem;

            return View(summaries);
        }

    }
}
