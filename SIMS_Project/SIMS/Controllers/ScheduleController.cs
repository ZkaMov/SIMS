
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using SIMS.Models;
using SIMS.Services;

namespace SIMS.Controllers
{
    public class ScheduleController : Controller
    {
        private readonly CsvService _service;

        public ScheduleController(CsvService service)
        {
            _service = service;
        }

        private string Role =>
            HttpContext.Session.GetString("Role") ?? "";

        private string Username =>
            HttpContext.Session.GetString("Username") ?? "";

        private bool IsLoggedIn =>
            !string.IsNullOrEmpty(
                HttpContext.Session.GetString("Username"));

        private bool IsAdminOrStaff =>
            Role == "Admin" || Role == "Staff";

        private IActionResult? CheckLogin()
        {
            if (!IsLoggedIn)
                return RedirectToAction("Login", "Account");

            return null;
        }

        private static bool IsScheduleForClass(
            ClassSchedule schedule,
            ClassRoom classRoom)
        {
            string scheduleClass = schedule.ClassName?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(scheduleClass))
                return false;

            bool classMatches =
                string.Equals(
                    scheduleClass,
                    classRoom.ClassCode?.Trim(),
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(
                    scheduleClass,
                    classRoom.ClassName?.Trim(),
                    StringComparison.OrdinalIgnoreCase);

            if (!classMatches)
                return false;

            if (!string.IsNullOrWhiteSpace(classRoom.Semester) &&
                !string.IsNullOrWhiteSpace(schedule.Semester) &&
                !string.Equals(
                    schedule.Semester.Trim(),
                    classRoom.Semester.Trim(),
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(classRoom.AcademicYear) &&
                !string.IsNullOrWhiteSpace(schedule.AcademicYear) &&
                !string.Equals(
                    schedule.AcademicYear.Trim(),
                    classRoom.AcademicYear.Trim(),
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }

        private Dictionary<string, string> GetClassMajorMap()
        {
            var classes = _service.GetClassRooms();
            var students = _service.GetStudents();
            var classStudents = _service.GetClassStudents();
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var cls in classes)
            {
                var studentCodes = classStudents
                    .Where(cs => cs.ClassId == cls.Id &&
                                 string.Equals(cs.Status?.Trim(), "Active", StringComparison.OrdinalIgnoreCase))
                    .Select(cs => cs.StudentCode?.Trim() ?? "")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var major = students
                    .Where(s => studentCodes.Contains(s.StudentCode?.Trim() ?? "") || s.CourseId == cls.CourseId)
                    .Select(s => s.Major?.Trim() ?? "")
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m)) ?? "";

                if (!string.IsNullOrWhiteSpace(cls.ClassCode))
                {
                    map[cls.ClassCode.Trim()] = major;
                }
            }

            return map;
        }

        private List<string> GetAllMajors()
        {
            return _service.GetStudents()
                .Select(s => s.Major?.Trim() ?? "")
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(m => m)
                .ToList();
        }

        private void LoadFormOptions()
        {
            ViewBag.Courses = _service.GetCourses();
            ViewBag.Classes = _service.GetClassRooms()
                .OrderBy(c => c.ClassCode)
                .ToList();
            ViewBag.Teachers = _service.GetUsers()
                .Where(u => string.Equals(
                    u.Role,
                    "Teacher",
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
            ViewBag.Majors = GetAllMajors();
            ViewBag.ClassMajors = GetClassMajorMap();
        }

        // DISPLAY SCHEDULES
        public IActionResult Index(
            string? search,
            string? semester,
            string? academicYear,
            string? major)
        {
            var check = CheckLogin();
            if (check != null) return check;

            var schedules = _service.GetSchedules();

            string studentCode =
                HttpContext.Session.GetString("StudentCode") ?? "";

            var classes = _service.GetClassRooms();

            // TEACHER: only schedules of assigned classes
            if (Role == "Teacher")
            {
                var assignedClasses = _service.GetClassesForTeacher(Username);

                schedules = schedules
                    .Where(s => assignedClasses.Any(c => IsScheduleForClass(s, c)))
                    .ToList();
            }
            // STUDENT: only schedules they have permission to view
            // (explicitly granted permission OR active enrollment in a matching non-restricted class)
            else if (Role == "Student")
            {
                if (string.IsNullOrWhiteSpace(studentCode))
                {
                    schedules = new List<ClassSchedule>();
                }
                else
                {
                    var explicitScheduleIds = _service.GetSchedulePermissions()
                        .Where(p => string.Equals(
                            p.StudentCode?.Trim(),
                            studentCode.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                        .Select(p => p.ScheduleId)
                        .ToHashSet();

                    var enrolledClasses = _service.GetClassesForStudent(studentCode);

                    schedules = schedules
                        .Where(s =>
                            explicitScheduleIds.Contains(s.Id) ||
                            (!s.RestrictToAssigned &&
                             enrolledClasses.Any(c => IsScheduleForClass(s, c))))
                        .ToList();
                }
            }
            else if (!IsAdminOrStaff)
            {
                return Forbid();
            }

            // SEARCH
            if (!string.IsNullOrWhiteSpace(search))
            {
                schedules = schedules.Where(x =>
                    (x.Subject ?? "").Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    (x.CourseCode ?? "").Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    (x.ClassName ?? "").Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase) ||
                    (x.Lecturer ?? "").Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            // SEMESTER FILTER
            if (!string.IsNullOrWhiteSpace(semester))
            {
                schedules = schedules
                    .Where(x => x.Semester == semester)
                    .ToList();
            }

            // ACADEMIC YEAR FILTER
            if (!string.IsNullOrWhiteSpace(academicYear))
            {
                schedules = schedules
                    .Where(x => x.AcademicYear == academicYear)
                    .ToList();
            }

            // MAJOR FILTER
            var classMajors = GetClassMajorMap();
            if (!string.IsNullOrWhiteSpace(major))
            {
                schedules = schedules
                    .Where(x =>
                        classMajors.TryGetValue(x.ClassName?.Trim() ?? "", out var clsMajor) &&
                        string.Equals(clsMajor, major.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            ViewBag.Role = Role;
            ViewBag.Search = search;
            ViewBag.Semester = semester;
            ViewBag.AcademicYear = academicYear;
            ViewBag.SelectedMajor = major;
            ViewBag.Majors = GetAllMajors();
            ViewBag.ClassMajors = classMajors;
            ViewBag.Classes = Role == "Teacher"
                ? _service.GetClassesForTeacher(Username)
                : Role == "Student"
                    ? _service.GetClassesForStudent(studentCode)
                    : classes;
            ViewBag.PermissionCounts = IsAdminOrStaff
                ? _service.GetSchedulePermissions()
                    .GroupBy(p => p.ScheduleId)
                    .ToDictionary(g => g.Key, g => g.Count())
                : new Dictionary<int, int>();

            return View(schedules
                .OrderBy(x => x.StudyDate)
                .ThenBy(x => x.StartTime)
                .ToList());
        }

        // CLASS TIMETABLE VIEW
        [HttpGet]
        public IActionResult ClassSchedule(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            string studentCode = HttpContext.Session.GetString("StudentCode") ?? "";
            var allClasses = _service.GetClassRooms().OrderBy(c => c.ClassCode).ToList();
            var accessibleClasses = Role == "Teacher"
                ? _service.GetClassesForTeacher(Username).OrderBy(c => c.ClassCode).ToList()
                : Role == "Student"
                    ? _service.GetClassesForStudent(studentCode).OrderBy(c => c.ClassCode).ToList()
                    : IsAdminOrStaff
                        ? allClasses
                        : new List<ClassRoom>();

            var classRoom = allClasses.FirstOrDefault(c => c.Id == id);
            if (classRoom == null)
                return NotFound();

            if (!accessibleClasses.Any(c => c.Id == classRoom.Id))
                return Forbid();

            var schedules = _service.GetSchedules()
                .Where(s => IsScheduleForClass(s, classRoom))
                .ToList();

            if (Role == "Student")
            {
                var explicitScheduleIds = _service.GetSchedulePermissions()
                    .Where(p => string.Equals(
                        p.StudentCode?.Trim(),
                        studentCode.Trim(),
                        StringComparison.OrdinalIgnoreCase))
                    .Select(p => p.ScheduleId)
                    .ToHashSet();

                schedules = schedules
                    .Where(s => !s.RestrictToAssigned || explicitScheduleIds.Contains(s.Id))
                    .ToList();
            }

            ViewBag.Role = Role;
            ViewBag.ClassRoom = classRoom;
            ViewBag.Course = _service.GetCourses().FirstOrDefault(c => c.Id == classRoom.CourseId);
            ViewBag.Classes = accessibleClasses;

            return View(schedules
                .OrderBy(x => x.StudyDate)
                .ThenBy(x => x.StartTime)
                .ToList());
        }

        // CREATE - GET
        [HttpGet]
        public IActionResult Create()
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (!IsAdminOrStaff)
                return Forbid();

            LoadFormOptions();

            return View();
        }

        // CREATE - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(ClassSchedule item)
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (!IsAdminOrStaff)
                return Forbid();

            if (!ValidateSchedule(item))
            {
                LoadFormOptions();
                return View(item);
            }

            _service.AddSchedule(item);

            TempData["Success"] =
                "Schedule added successfully.";

            return RedirectToAction(nameof(Index));
        }

        // EDIT - GET
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (!IsAdminOrStaff)
                return Forbid();

            var item = _service.GetSchedules()
                .FirstOrDefault(x => x.Id == id);

            if (item == null)
                return NotFound();

            LoadFormOptions();

            return View(item);
        }

        // EDIT - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(ClassSchedule item)
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (!IsAdminOrStaff)
                return Forbid();

            if (!ValidateSchedule(item))
            {
                LoadFormOptions();
                return View(item);
            }

            _service.UpdateSchedule(item);

            TempData["Success"] =
                "Schedule updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // PERMISSIONS - GET
        [HttpGet]
        public IActionResult Permissions(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (!IsAdminOrStaff)
                return Forbid();

            var schedule = _service.GetSchedules()
                .FirstOrDefault(x => x.Id == id);

            if (schedule == null)
                return NotFound();

            var matchingClasses = _service.GetClassRooms()
                .Where(c => IsScheduleForClass(schedule, c))
                .ToList();

            var matchingClassIds = matchingClasses
                .Select(c => c.Id)
                .ToHashSet();

            var enrolledStudentCodes = _service.GetClassStudents()
                .Where(cs =>
                    matchingClassIds.Contains(cs.ClassId) &&
                    string.Equals(
                        cs.Status?.Trim(),
                        "Active",
                        StringComparison.OrdinalIgnoreCase))
                .Select(cs => cs.StudentCode?.Trim() ?? "")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var grantedCodes = _service.GetPermissionsForSchedule(id)
                .Select(p => p.StudentCode?.Trim() ?? "")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            ViewBag.Schedule = schedule;
            ViewBag.MatchingClasses = matchingClasses;
            ViewBag.EnrolledStudentCodes = enrolledStudentCodes;
            ViewBag.GrantedCodes = grantedCodes;
            ViewBag.Students = _service.GetStudents()
                .OrderBy(s => s.StudentCode)
                .ToList();

            return View(schedule);
        }

        // PERMISSIONS - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Permissions(
            int id,
            bool restrictToAssigned,
            string[]? selectedStudentCodes)
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (!IsAdminOrStaff)
                return Forbid();

            var schedule = _service.GetSchedules()
                .FirstOrDefault(x => x.Id == id);

            if (schedule == null)
                return NotFound();

            _service.SetSchedulePermissions(
                id,
                restrictToAssigned,
                selectedStudentCodes ?? Array.Empty<string>(),
                Username);

            TempData["Success"] =
                "Schedule permissions updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // DELETE
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var check = CheckLogin();
            if (check != null) return check;

            if (Role != "Admin")
                return Forbid();

            _service.DeleteSchedule(id);

            TempData["Success"] =
                "Schedule deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        // VALIDATE SCHEDULE
        private bool ValidateSchedule(ClassSchedule item)
        {
            if (string.IsNullOrWhiteSpace(item.CourseCode))
                ModelState.AddModelError(
                    "CourseCode",
                    "Course code is required.");

            if (string.IsNullOrWhiteSpace(item.Subject))
                ModelState.AddModelError(
                    "Subject",
                    "Subject is required.");

            if (string.IsNullOrWhiteSpace(item.ClassName))
                ModelState.AddModelError(
                    "ClassName",
                    "Class name is required.");

            if (string.IsNullOrWhiteSpace(item.Lecturer))
                ModelState.AddModelError(
                    "Lecturer",
                    "Lecturer is required.");

            if (string.IsNullOrWhiteSpace(item.Room))
                ModelState.AddModelError(
                    "Room",
                    "Room is required.");

            if (!DateTime.TryParse(item.StudyDate, out _))
                ModelState.AddModelError(
                    "StudyDate",
                    "A valid study date is required.");

            if (!TimeSpan.TryParse(item.StartTime, out var start) ||
                !TimeSpan.TryParse(item.EndTime, out var end) ||
                end <= start)
            {
                ModelState.AddModelError(
                    "EndTime",
                    "End time must be later than start time.");
            }

            if (string.IsNullOrWhiteSpace(item.Semester))
                ModelState.AddModelError(
                    "Semester",
                    "Semester is required.");

            if (string.IsNullOrWhiteSpace(item.AcademicYear))
                ModelState.AddModelError(
                    "AcademicYear",
                    "Academic year is required.");

            return ModelState.IsValid;
        }
    }
}
