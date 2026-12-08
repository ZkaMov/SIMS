
using System;
using System.Linq;
using SIMS.Models;

namespace SIMS.Services
{
    public partial class CsvService
    {
        // Check whether a student has failed attendance
        // in the course and semester of this grade.
        public bool HasAttendanceFailure(Grade grade)
        {
            if (grade == null ||
                string.IsNullOrWhiteSpace(grade.StudentCode) ||
                string.IsNullOrWhiteSpace(grade.CourseCode))
            {
                return false;
            }

            // Find the course.
            var course = GetCourses().FirstOrDefault(x =>
                string.Equals(
                    x.CourseCode,
                    grade.CourseCode,
                    StringComparison.OrdinalIgnoreCase));

            if (course == null)
                return false;

            // Find classes in which this student is actively enrolled.
            var enrolledClassIds = GetClassStudents()
                .Where(x =>
                    string.Equals(
                        x.StudentCode,
                        grade.StudentCode,
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(
                        x.Status,
                        "Active",
                        StringComparison.OrdinalIgnoreCase))
                .Select(x => x.ClassId)
                .ToList();

            // Match the enrolled classes with the grade's course,
            // semester and academic year.
            var matchingClasses = GetClassRooms()
                .Where(x =>
                    enrolledClassIds.Contains(x.Id) &&
                    x.CourseId == course.Id &&
                    string.Equals(
                        x.Semester,
                        grade.Semester,
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(
                        x.AcademicYear,
                        grade.AcademicYear,
                        StringComparison.OrdinalIgnoreCase))
                .ToList();

            // Fail attendance if any matching class exceeds 20%.
            foreach (var classItem in matchingClasses)
            {
                var summary = GetAttendanceSummary(
                    classItem.Id,
                    grade.StudentCode);

                if (summary != null &&
                    summary.IsAttendanceFailed)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
