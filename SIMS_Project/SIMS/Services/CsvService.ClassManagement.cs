
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SIMS.Models;

namespace SIMS.Services
{
    public partial class CsvService
    {
        // CLASS FUNCTIONS

        public List<ClassRoom> GetClassRooms()
        {
            var rows = ReadCsv("Classes.csv");
            var classes = new List<ClassRoom>();

            for (int i = 1; i < rows.Count; i++)
            {
                var values = rows[i];

                if (values.Length < 9 ||
                    !int.TryParse(GetValue(values, 0), out int id) ||
                    !int.TryParse(GetValue(values, 3), out int courseId) ||
                    !int.TryParse(GetValue(values, 7), out int maxStudents))
                {
                    continue;
                }

                classes.Add(new ClassRoom
                {
                    Id = id,
                    ClassCode = GetValue(values, 1),
                    ClassName = GetValue(values, 2),
                    CourseId = courseId,
                    TeacherUsername = GetValue(values, 4),
                    Semester = GetValue(values, 5),
                    AcademicYear = GetValue(values, 6),
                    MaxStudents = maxStudents,
                    Description = GetValue(values, 8)
                });
            }

            return classes;
        }

        public void AddClassRoom(ClassRoom item)
        {
            var classes = GetClassRooms();

            item.Id = GetNextId(classes.Select(x => x.Id));

            classes.Add(item);

            SaveClassRooms(classes);
        }

        public void UpdateClassRoom(ClassRoom updated)
        {
            var classes = GetClassRooms();

            var item = classes.FirstOrDefault(
                x => x.Id == updated.Id);

            if (item == null)
                return;

            item.ClassCode = updated.ClassCode;
            item.ClassName = updated.ClassName;
            item.CourseId = updated.CourseId;
            item.TeacherUsername = updated.TeacherUsername;
            item.Semester = updated.Semester;
            item.AcademicYear = updated.AcademicYear;
            item.MaxStudents = updated.MaxStudents;
            item.Description = updated.Description;

            SaveClassRooms(classes);
        }

        public bool DeleteClassRoom(int id)
        {
            var classes = GetClassRooms();

            var item = classes.FirstOrDefault(x => x.Id == id);

            if (item == null)
                return false;

            // Do not delete a class that has student records.
            if (GetClassStudents().Any(x => x.ClassId == id))
                return false;

            classes.Remove(item);

            SaveClassRooms(classes);

            return true;
        }

        private void SaveClassRooms(List<ClassRoom> classes)
        {
            var rows = new List<string[]>
            {
                new[]
                {
                    "Id",
                    "ClassCode",
                    "ClassName",
                    "CourseId",
                    "TeacherUsername",
                    "Semester",
                    "AcademicYear",
                    "MaxStudents",
                    "Description"
                }
            };

            foreach (var item in classes)
            {
                rows.Add(new[]
                {
                    item.Id.ToString(CultureInfo.InvariantCulture),
                    item.ClassCode ?? "",
                    item.ClassName ?? "",
                    item.CourseId.ToString(CultureInfo.InvariantCulture),
                    item.TeacherUsername ?? "",
                    item.Semester ?? "",
                    item.AcademicYear ?? "",
                    item.MaxStudents.ToString(CultureInfo.InvariantCulture),
                    item.Description ?? ""
                });
            }

            WriteCsv("Classes.csv", rows);
        }

        // CLASS STUDENT FUNCTIONS

        public List<ClassStudent> GetClassStudents()
        {
            var rows = ReadCsv("ClassStudents.csv");
            var result = new List<ClassStudent>();

            for (int i = 1; i < rows.Count; i++)
            {
                var values = rows[i];

                if (values.Length < 5 ||
                    !int.TryParse(GetValue(values, 0), out int id) ||
                    !int.TryParse(GetValue(values, 1), out int classId))
                {
                    continue;
                }

                result.Add(new ClassStudent
                {
                    Id = id,
                    ClassId = classId,
                    StudentCode = GetValue(values, 2),
                    EnrolledDate = GetValue(values, 3),
                    Status = GetValue(values, 4)
                });
            }

            return result;
        }

        public bool AddStudentToClass(int classId, string studentCode)
        {
            var classes = GetClassRooms();
            var students = GetStudents();
            var memberships = GetClassStudents();

            var item = classes.FirstOrDefault(x => x.Id == classId);

            if (item == null)
                return false;

            if (!students.Any(x =>
                string.Equals(
                    x.StudentCode,
                    studentCode,
                    StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            bool alreadyEnrolled = memberships.Any(x =>
                x.ClassId == classId &&
                string.Equals(
                    x.StudentCode,
                    studentCode,
                    StringComparison.OrdinalIgnoreCase) &&
                x.Status == "Active");

            if (alreadyEnrolled)
                return false;

            int currentCount = memberships.Count(x =>
                x.ClassId == classId && x.Status == "Active");

            if (currentCount >= item.MaxStudents)
                return false;

            memberships.Add(new ClassStudent
            {
                Id = GetNextId(memberships.Select(x => x.Id)),
                ClassId = classId,
                StudentCode = studentCode.Trim(),
                EnrolledDate = DateTime.Now.ToString("yyyy-MM-dd"),
                Status = "Active"
            });

            SaveClassStudents(memberships);

            return true;
        }

        public bool RemoveStudentFromClass(int classId, string studentCode)
        {
            var memberships = GetClassStudents();

            var item = memberships.FirstOrDefault(x =>
                x.ClassId == classId &&
                string.Equals(
                    x.StudentCode,
                    studentCode,
                    StringComparison.OrdinalIgnoreCase) &&
                x.Status == "Active");

            if (item == null)
                return false;

            // Keep the enrollment history.
            item.Status = "Removed";

            SaveClassStudents(memberships);

            return true;
        }

        public List<ClassStudent> GetActiveStudentsInClass(int classId)
        {
            return GetClassStudents()
                .Where(x => x.ClassId == classId &&
                            x.Status == "Active")
                .ToList();
        }

        public List<ClassRoom> GetClassesForStudent(string studentCode)
        {
            if (string.IsNullOrWhiteSpace(studentCode))
                return new List<ClassRoom>();

            string normalized = studentCode.Trim();

            var classIds = GetClassStudents()
                .Where(x =>
                    string.Equals(
                        x.Status?.Trim(),
                        "Active",
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(
                        x.StudentCode?.Trim(),
                        normalized,
                        StringComparison.OrdinalIgnoreCase))
                .Select(x => x.ClassId)
                .ToHashSet();

            return GetClassRooms()
                .Where(x => classIds.Contains(x.Id))
                .ToList();
        }

        public List<ClassRoom> GetClassesForTeacher(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return new List<ClassRoom>();

            string normalized = username.Trim();

            return GetClassRooms()
                .Where(x => string.Equals(
                    x.TeacherUsername?.Trim(),
                    normalized,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        public HashSet<int> GetEnrolledCourseIdsForStudent(string studentCode)
        {
            var courseIds = new HashSet<int>();

            if (string.IsNullOrWhiteSpace(studentCode))
                return courseIds;

            string normalized = studentCode.Trim();

            var student = GetStudents().FirstOrDefault(s =>
                string.Equals(
                    s.StudentCode?.Trim(),
                    normalized,
                    StringComparison.OrdinalIgnoreCase));

            if (student != null && student.CourseId > 0)
            {
                courseIds.Add(student.CourseId);
            }

            foreach (var classRoom in GetClassesForStudent(normalized))
            {
                if (classRoom.CourseId > 0)
                {
                    courseIds.Add(classRoom.CourseId);
                }
            }

            return courseIds;
        }

        private void SaveClassStudents(List<ClassStudent> memberships)
        {
            var rows = new List<string[]>
            {
                new[]
                {
                    "Id",
                    "ClassId",
                    "StudentCode",
                    "EnrolledDate",
                    "Status"
                }
            };

            foreach (var item in memberships)
            {
                rows.Add(new[]
                {
                    item.Id.ToString(CultureInfo.InvariantCulture),
                    item.ClassId.ToString(CultureInfo.InvariantCulture),
                    item.StudentCode ?? "",
                    item.EnrolledDate ?? "",
                    item.Status ?? ""
                });
            }

            WriteCsv("ClassStudents.csv", rows);
        }
    }
}
