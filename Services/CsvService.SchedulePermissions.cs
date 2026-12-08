using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SIMS.Models;

namespace SIMS.Services
{
    public partial class CsvService
    {
        public List<SchedulePermission> GetSchedulePermissions()
        {
            var rows = ReadCsv("SchedulePermissions.csv");
            var permissions = new List<SchedulePermission>();

            for (int i = 1; i < rows.Count; i++)
            {
                var values = rows[i];

                if (values.Length < 3 ||
                    !int.TryParse(GetValue(values, 0), out int id) ||
                    !int.TryParse(GetValue(values, 1), out int scheduleId))
                {
                    continue;
                }

                permissions.Add(new SchedulePermission
                {
                    Id = id,
                    ScheduleId = scheduleId,
                    StudentCode = GetValue(values, 2).Trim(),
                    GrantedBy = GetValue(values, 3).Trim(),
                    GrantedAt = GetValue(values, 4).Trim()
                });
            }

            return permissions;
        }

        public List<SchedulePermission> GetPermissionsForSchedule(int scheduleId)
        {
            return GetSchedulePermissions()
                .Where(x => x.ScheduleId == scheduleId)
                .ToList();
        }

        public void SetSchedulePermissions(
            int scheduleId,
            bool restrictToAssigned,
            IEnumerable<string> studentCodes,
            string grantedBy)
        {
            var schedules = GetSchedules();
            var targetSchedule = schedules.FirstOrDefault(s => s.Id == scheduleId);
            if (targetSchedule != null && targetSchedule.RestrictToAssigned != restrictToAssigned)
            {
                targetSchedule.RestrictToAssigned = restrictToAssigned;
                SaveSchedules(schedules);
            }

            var validStudentCodes = GetStudents()
                .Select(s => s.StudentCode?.Trim() ?? "")
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var normalizedCodes = (studentCodes ?? Enumerable.Empty<string>())
                .Select(c => c?.Trim() ?? "")
                .Where(c => !string.IsNullOrWhiteSpace(c) && validStudentCodes.Contains(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var permissions = GetSchedulePermissions()
                .Where(p => p.ScheduleId != scheduleId)
                .ToList();

            int nextId = GetNextId(permissions.Select(p => p.Id));
            string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

            foreach (var code in normalizedCodes)
            {
                permissions.Add(new SchedulePermission
                {
                    Id = nextId++,
                    ScheduleId = scheduleId,
                    StudentCode = code,
                    GrantedBy = grantedBy ?? "",
                    GrantedAt = now
                });
            }

            SaveSchedulePermissions(permissions);
        }

        public void DeleteSchedulePermissionsForSchedule(int scheduleId)
        {
            var permissions = GetSchedulePermissions();
            if (!permissions.Any(p => p.ScheduleId == scheduleId))
                return;

            permissions.RemoveAll(p => p.ScheduleId == scheduleId);
            SaveSchedulePermissions(permissions);
        }

        private void SaveSchedulePermissions(List<SchedulePermission> permissions)
        {
            var rows = new List<string[]>
            {
                new[]
                {
                    "Id",
                    "ScheduleId",
                    "StudentCode",
                    "GrantedBy",
                    "GrantedAt"
                }
            };

            foreach (var item in permissions)
            {
                rows.Add(new[]
                {
                    item.Id.ToString(CultureInfo.InvariantCulture),
                    item.ScheduleId.ToString(CultureInfo.InvariantCulture),
                    item.StudentCode ?? "",
                    item.GrantedBy ?? "",
                    item.GrantedAt ?? ""
                });
            }

            WriteCsv("SchedulePermissions.csv", rows);
        }
    }
}
