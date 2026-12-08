using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using SIMS.Models;
using SIMS.Security;
using SIMS.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace SIMS.Controllers
{
    public class AssignmentController : Controller
    {
        private readonly CsvService _service;
        private readonly IWebHostEnvironment _env;

        public AssignmentController(CsvService service, IWebHostEnvironment env)
        {
            _service = service;
            _env = env;
        }

        private string Role => HttpContext.Session.GetString("Role") ?? "";
        private string Username => HttpContext.Session.GetString("Username") ?? "";
        private string StudentCode => HttpContext.Session.GetString("StudentCode") ?? "";

        private IActionResult? CheckLogin()
        {
            if (string.IsNullOrWhiteSpace(Username))
                return RedirectToAction("Login", "Account");
            return null;
        }

        private List<ClassRoom> GetAccessibleClasses()
        {
            if (Role == "Teacher")
                return _service.GetClassesForTeacher(Username).OrderBy(c => c.ClassCode).ToList();

            if (Role == "Student")
                return _service.GetClassesForStudent(StudentCode).OrderBy(c => c.ClassCode).ToList();

            if (Role == "Admin" || Role == "Staff")
                return _service.GetClassRooms().OrderBy(c => c.ClassCode).ToList();

            return new List<ClassRoom>();
        }

        private string GetUploadFolder()
        {
            string folder = Path.Combine(_env.WebRootPath, "uploads", "assignments");
            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);
            return folder;
        }

        private static bool IsPdfFile(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return false;

            string ext = Path.GetExtension(file.FileName);
            return string.Equals(ext, ".pdf", StringComparison.OrdinalIgnoreCase);
        }

        [RoleAuthorize("Admin", "Staff", "Teacher", "Student")]
        [HttpGet]
        public IActionResult Index(int? classId)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var classes = GetAccessibleClasses();
            var classIds = classes.Select(c => c.Id).ToHashSet();

            var assignments = _service.GetAssignments()
                .Where(a => classIds.Contains(a.ClassId))
                .ToList();

            if (classId.HasValue)
            {
                if (!classIds.Contains(classId.Value))
                    return Forbid();

                assignments = assignments.Where(a => a.ClassId == classId.Value).ToList();
            }

            var submissions = _service.GetAssignmentSubmissions();

            ViewBag.Role = Role;
            ViewBag.Classes = classes;
            ViewBag.SelectedClassId = classId;
            ViewBag.Submissions = submissions;
            ViewBag.StudentCode = StudentCode;

            return View(assignments.OrderByDescending(a => a.Id).ToList());
        }

        [RoleAuthorize("Admin", "Teacher")]
        [HttpGet]
        public IActionResult Create(int? classId)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var classes = GetAccessibleClasses();
            ViewBag.Classes = classes;
            ViewBag.Role = Role;

            return View(new Assignment
            {
                ClassId = classId ?? (classes.FirstOrDefault()?.Id ?? 0),
                DueDate = DateTime.Today.AddDays(7).ToString("yyyy-MM-dd") + "T23:59"
            });
        }

        [RoleAuthorize("Admin", "Teacher")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(Assignment model, IFormFile? attachmentFile)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var classes = GetAccessibleClasses();
            ViewBag.Classes = classes;
            ViewBag.Role = Role;

            if (!classes.Any(c => c.Id == model.ClassId))
                ModelState.AddModelError("ClassId", "Please select a valid class.");

            if (string.IsNullOrWhiteSpace(model.Title))
                ModelState.AddModelError("Title", "Assignment title is required.");

            if (string.IsNullOrWhiteSpace(model.DueDate) || !DateTime.TryParse(model.DueDate, out var parsedDue))
                ModelState.AddModelError("DueDate", "A valid due date is required.");

            if (attachmentFile != null && attachmentFile.Length > 0 && !IsPdfFile(attachmentFile))
                ModelState.AddModelError("", "Only PDF (.pdf) files are allowed for assignment attachments.");

            if (!ModelState.IsValid)
                return View(model);

            string attachmentName = "";
            string attachmentPath = "";

            if (attachmentFile != null && attachmentFile.Length > 0)
            {
                string safeName = $"{Guid.NewGuid():N}_{Path.GetFileName(attachmentFile.FileName)}";
                string fullPath = Path.Combine(GetUploadFolder(), safeName);
                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    attachmentFile.CopyTo(stream);
                }
                attachmentName = Path.GetFileName(attachmentFile.FileName);
                attachmentPath = safeName;
            }

            var item = new Assignment
            {
                ClassId = model.ClassId,
                Title = model.Title.Trim(),
                Description = model.Description?.Trim() ?? "",
                DueDate = DateTime.Parse(model.DueDate).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                CreatedBy = Username,
                CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                AttachmentName = attachmentName,
                AttachmentPath = attachmentPath
            };

            _service.AddAssignment(item);
            TempData["Success"] = "Assignment created successfully.";
            return RedirectToAction(nameof(Index), new { classId = item.ClassId });
        }

        [RoleAuthorize("Admin", "Staff", "Teacher", "Student")]
        [HttpGet]
        public IActionResult Details(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var assignment = _service.GetAssignments().FirstOrDefault(a => a.Id == id);
            if (assignment == null) return NotFound();

            var classes = GetAccessibleClasses();
            var classRoom = classes.FirstOrDefault(c => c.Id == assignment.ClassId);
            if (classRoom == null) return Forbid();

            var allSubmissions = _service.GetAssignmentSubmissions()
                .Where(s => s.AssignmentId == id)
                .ToList();

            var classEnrollments = _service.GetActiveStudentsInClass(classRoom.Id);
            var allStudents = _service.GetStudents();
            var enrolledStudents = classEnrollments
                .Select(e => allStudents.FirstOrDefault(s =>
                    string.Equals(s.StudentCode?.Trim(), e.StudentCode?.Trim(), StringComparison.OrdinalIgnoreCase)))
                .Where(s => s != null)
                .ToList();

            var mySubmission = Role == "Student"
                ? allSubmissions.FirstOrDefault(s =>
                    string.Equals(s.StudentCode?.Trim(), StudentCode.Trim(), StringComparison.OrdinalIgnoreCase))
                : null;

            ViewBag.Role = Role;
            ViewBag.ClassRoom = classRoom;
            ViewBag.EnrolledStudents = enrolledStudents;
            ViewBag.Submissions = allSubmissions;
            ViewBag.MySubmission = mySubmission;

            return View(assignment);
        }

        [RoleAuthorize("Student")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Submit(int assignmentId, IFormFile? pdfFile, string? note)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var assignment = _service.GetAssignments().FirstOrDefault(a => a.Id == assignmentId);
            if (assignment == null) return NotFound();

            var myClasses = GetAccessibleClasses();
            if (!myClasses.Any(c => c.Id == assignment.ClassId))
                return Forbid();

            if (pdfFile == null || pdfFile.Length == 0)
            {
                TempData["Error"] = "Please choose a PDF file to submit.";
                return RedirectToAction(nameof(Details), new { id = assignmentId });
            }

            if (!IsPdfFile(pdfFile))
            {
                TempData["Error"] = "Only PDF (.pdf) files are accepted.";
                return RedirectToAction(nameof(Details), new { id = assignmentId });
            }

            string safeName = $"{assignmentId}_{StudentCode}_{Guid.NewGuid():N}.pdf";
            string fullPath = Path.Combine(GetUploadFolder(), safeName);
            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                pdfFile.CopyTo(stream);
            }

            var student = _service.GetStudents().FirstOrDefault(s =>
                string.Equals(s.StudentCode?.Trim(), StudentCode.Trim(), StringComparison.OrdinalIgnoreCase));

            string status = "Submitted";
            if (DateTime.TryParse(assignment.DueDate, out var due) && DateTime.Now > due)
            {
                status = "Late";
            }

            _service.UpsertSubmission(new AssignmentSubmission
            {
                AssignmentId = assignmentId,
                StudentCode = StudentCode,
                StudentName = student?.FullName ?? Username,
                FileName = Path.GetFileName(pdfFile.FileName),
                FilePath = safeName,
                SubmittedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                Note = note?.Trim() ?? "",
                Status = status
            });

            TempData["Success"] = "Your PDF assignment has been submitted successfully.";
            return RedirectToAction(nameof(Details), new { id = assignmentId });
        }

        [RoleAuthorize("Admin", "Staff", "Teacher", "Student")]
        [HttpGet]
        public IActionResult ViewSubmissionPdf(int id, bool download = false)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var submission = _service.GetAssignmentSubmissions().FirstOrDefault(s => s.Id == id);
            if (submission == null) return NotFound();

            var assignment = _service.GetAssignments().FirstOrDefault(a => a.Id == submission.AssignmentId);
            if (assignment == null) return NotFound();

            var classes = GetAccessibleClasses();
            if (!classes.Any(c => c.Id == assignment.ClassId))
                return Forbid();

            if (Role == "Student" &&
                !string.Equals(submission.StudentCode?.Trim(), StudentCode.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            string fullPath = Path.Combine(GetUploadFolder(), submission.FilePath);
            if (!System.IO.File.Exists(fullPath))
                return NotFound("PDF file not found on server.");

            var bytes = System.IO.File.ReadAllBytes(fullPath);
            if (download)
                return File(bytes, "application/pdf", submission.FileName);

            var contentDisposition = new ContentDispositionHeaderValue("inline");
            contentDisposition.SetHttpFileName(submission.FileName);
            Response.Headers[HeaderNames.ContentDisposition] = contentDisposition.ToString();
            return File(bytes, "application/pdf");
        }

        [RoleAuthorize("Admin", "Staff", "Teacher", "Student")]
        [HttpGet]
        public IActionResult ViewAttachmentPdf(int id, bool download = false)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var assignment = _service.GetAssignments().FirstOrDefault(a => a.Id == id);
            if (assignment == null || string.IsNullOrWhiteSpace(assignment.AttachmentPath))
                return NotFound();

            var classes = GetAccessibleClasses();
            if (!classes.Any(c => c.Id == assignment.ClassId))
                return Forbid();

            string fullPath = Path.Combine(GetUploadFolder(), assignment.AttachmentPath);
            if (!System.IO.File.Exists(fullPath))
                return NotFound("PDF file not found on server.");

            var bytes = System.IO.File.ReadAllBytes(fullPath);
            string fileName = string.IsNullOrWhiteSpace(assignment.AttachmentName) ? "assignment.pdf" : assignment.AttachmentName;

            if (download)
                return File(bytes, "application/pdf", fileName);

            var contentDisposition = new ContentDispositionHeaderValue("inline");
            contentDisposition.SetHttpFileName(fileName);
            Response.Headers[HeaderNames.ContentDisposition] = contentDisposition.ToString();
            return File(bytes, "application/pdf");
        }

        [RoleAuthorize("Admin", "Teacher")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult GradeSubmission(int submissionId, int assignmentId, string score, string? feedback)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var assignment = _service.GetAssignments().FirstOrDefault(a => a.Id == assignmentId);
            if (assignment == null) return NotFound();

            var classes = GetAccessibleClasses();
            if (!classes.Any(c => c.Id == assignment.ClassId))
                return Forbid();

            if (!double.TryParse(score?.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out double numericScore) ||
                numericScore < 0 || numericScore > 10)
            {
                TempData["Error"] = "Score must be a valid number between 0 and 10.";
                return RedirectToAction(nameof(Details), new { id = assignmentId });
            }

            string formattedScore = numericScore.ToString("0.##", CultureInfo.InvariantCulture);
            if (!_service.GradeSubmission(submissionId, formattedScore, feedback?.Trim() ?? "", Username))
            {
                TempData["Error"] = "Submission not found.";
                return RedirectToAction(nameof(Details), new { id = assignmentId });
            }

            TempData["Success"] = "Grade and feedback saved successfully.";
            return RedirectToAction(nameof(Details), new { id = assignmentId });
        }

        [RoleAuthorize("Admin", "Teacher")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var assignment = _service.GetAssignments().FirstOrDefault(a => a.Id == id);
            if (assignment == null) return NotFound();

            var classes = GetAccessibleClasses();
            if (!classes.Any(c => c.Id == assignment.ClassId))
                return Forbid();

            _service.DeleteAssignment(id);
            TempData["Success"] = "Assignment deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
