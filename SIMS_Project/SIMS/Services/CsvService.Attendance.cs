
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SIMS.Models;

namespace SIMS.Services
{
    public partial class CsvService
    {
        // GET ALL ATTENDANCE RECORDS
        public List<Attendance> GetAttendances()
        {
            var records = new List<Attendance>();
            var rows = ReadCsv("Attendances.csv");

            foreach (var values in rows.Skip(1))
            {
                if (values.Length < 8)
                    continue;

                int.TryParse(GetValue(values, 0), out int id);
                int.TryParse(GetValue(values, 1), out int classId);
                int.TryParse(GetValue(values, 10), out int originalId);

                bool.TryParse(GetValue(values, 8), out bool isMakeup);
                bool.TryParse(GetValue(values, 9), out bool isApproved);

                records.Add(new Attendance
                {
                    Id = id,
                    ClassId = classId,
                    StudentCode = GetValue(values, 2),
                    StudyDate = GetValue(values, 3),
                    Status = GetValue(values, 4),
                    Note = GetValue(values, 5),
                    RecordedBy = GetValue(values, 6),
                    RecordedAt = GetValue(values, 7),
                    IsMakeup = isMakeup,
                    IsApproved = isApproved,
                    OriginalAttendanceId = originalId,
                    ApprovedBy = GetValue(values, 11),
                    ApprovedAt = GetValue(values, 12)
                });
            }

            return records;
        }

        // ADD ATTENDANCE
        public bool AddAttendance(Attendance item)
        {
            var records = GetAttendances();

            bool duplicate = records.Any(x =>
                x.ClassId == item.ClassId &&
                string.Equals(
                    x.StudentCode,
                    item.StudentCode,
                    StringComparison.OrdinalIgnoreCase) &&
                x.StudyDate == item.StudyDate &&
                x.IsMakeup == item.IsMakeup);

            if (duplicate && !item.IsMakeup)
                return false;

            item.Id = GetNextId(records.Select(x => x.Id));

            if (string.IsNullOrWhiteSpace(item.RecordedAt))
            {
                item.RecordedAt = DateTime.Now.ToString(
                    "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture);
            }

            records.Add(item);
            SaveAttendances(records);

            return true;
        }

        // UPDATE ATTENDANCE
        public bool UpdateAttendance(Attendance updated)
        {
            var records = GetAttendances();

            var existing = records.FirstOrDefault(x =>
                x.Id == updated.Id);

            if (existing == null)
                return false;

            existing.Status = updated.Status;
            existing.Note = updated.Note;
            existing.StudyDate = updated.StudyDate;
            existing.RecordedBy = updated.RecordedBy;
            existing.RecordedAt = DateTime.Now.ToString(
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture);

            SaveAttendances(records);

            return true;
        }

        // APPROVE MAKEUP ATTENDANCE
        public bool ApproveMakeupAttendance(
            int makeupAttendanceId,
            string approvedBy)
        {
            var records = GetAttendances();

            var makeup = records.FirstOrDefault(x =>
                x.Id == makeupAttendanceId &&
                x.IsMakeup);

            if (makeup == null || makeup.IsApproved)
                return false;

            var original = records.FirstOrDefault(x =>
                x.Id == makeup.OriginalAttendanceId &&
                !x.IsMakeup &&
                x.ClassId == makeup.ClassId &&
                string.Equals(
                    x.StudentCode,
                    makeup.StudentCode,
                    StringComparison.OrdinalIgnoreCase) &&
                (x.Status == "Absent" || x.Status == "Excused"));

            if (original == null)
                return false;

            makeup.IsApproved = true;
            makeup.ApprovedBy = approvedBy;
            makeup.ApprovedAt = DateTime.Now.ToString(
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture);

            SaveAttendances(records);

            return true;
        }

        // SAVE ATTENDANCE CSV
        private void SaveAttendances(List<Attendance> records)
        {
            var rows = new List<string[]>
            {
                new[]
                {
                    "Id",
                    "ClassId",
                    "StudentCode",
                    "StudyDate",
                    "Status",
                    "Note",
                    "RecordedBy",
                    "RecordedAt",
                    "IsMakeup",
                    "IsApproved",
                    "OriginalAttendanceId",
                    "ApprovedBy",
                    "ApprovedAt"
                }
            };

            foreach (var item in records)
            {
                rows.Add(new[]
                {
                    item.Id.ToString(),
                    item.ClassId.ToString(),
                    item.StudentCode,
                    item.StudyDate,
                    item.Status,
                    item.Note,
                    item.RecordedBy,
                    item.RecordedAt,
                    item.IsMakeup.ToString(),
                    item.IsApproved.ToString(),
                    item.OriginalAttendanceId.ToString(),
                    item.ApprovedBy,
                    item.ApprovedAt
                });
            }

            WriteCsv("Attendances.csv", rows);
        }

        // CALCULATE STUDENT ATTENDANCE SUMMARY
        public AttendanceSummary GetAttendanceSummary(
            int classId,
            string studentCode)
        {
            var schedules = GetSchedules();
            var records = GetAttendances();

            var classItem = GetClassRooms()
                .FirstOrDefault(x => x.Id == classId);

            var summary = new AttendanceSummary
            {
                ClassId = classId,
                StudentCode = studentCode
            };

            if (classItem == null)
                return summary;

            // Only count schedules belonging to this class,
            // semester and academic year.
            var classSchedules = schedules
                .Where(x =>
                    (string.Equals(
                        x.ClassName,
                        classItem.ClassCode,
                        StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(
                        x.ClassName,
                        classItem.ClassName,
                        StringComparison.OrdinalIgnoreCase)) &&
                    string.Equals(
                        x.Semester,
                        classItem.Semester,
                        StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(
                        x.AcademicYear,
                        classItem.AcademicYear,
                        StringComparison.OrdinalIgnoreCase))
                .Select(x => x.StudyDate + "|" + x.StartTime)
                .Distinct()
                .ToList();

            summary.TotalSessions = classSchedules.Count;

            var studentRecords = records
                .Where(x =>
                    x.ClassId == classId &&
                    string.Equals(
                        x.StudentCode,
                        studentCode,
                        StringComparison.OrdinalIgnoreCase))
                .ToList();

            int approvedMakeups = studentRecords
                .Count(x => x.IsMakeup && x.IsApproved);

            int absences = studentRecords
                .Count(x =>
                    !x.IsMakeup &&
                    (x.Status == "Absent" || x.Status == "Excused"));

            int attended = studentRecords
                .Count(x =>
                    !x.IsMakeup &&
                    (x.Status == "Present" || x.Status == "Late"));

            // Approved makeup sessions offset previous absences.
            summary.AbsentSessions = Math.Max(
                0,
                absences - approvedMakeups);

            summary.PresentSessions = attended;
            summary.MakeupSessions = approvedMakeups;

            return summary;
        }

        // GET ATTENDANCE SUMMARIES FOR A CLASS
        public List<AttendanceSummary> GetClassAttendanceSummaries(
            int classId)
        {
            return GetActiveStudentsInClass(classId)
                .Select(x => GetAttendanceSummary(
                    classId,
                    x.StudentCode))
                .ToList();
        }
    }
}
