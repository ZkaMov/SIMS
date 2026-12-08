using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SIMS.Models;

namespace SIMS.Services
{
    public partial class CsvService
    {
        public List<Assignment> GetAssignments()
        {
            var rows = ReadCsv("Assignments.csv");
            var list = new List<Assignment>();

            for (int i = 1; i < rows.Count; i++)
            {
                var v = rows[i];
                if (v.Length < 7 ||
                    !int.TryParse(GetValue(v, 0), out int id) ||
                    !int.TryParse(GetValue(v, 1), out int classId))
                {
                    continue;
                }

                list.Add(new Assignment
                {
                    Id = id,
                    ClassId = classId,
                    Title = GetValue(v, 2),
                    Description = GetValue(v, 3),
                    DueDate = GetValue(v, 4),
                    CreatedBy = GetValue(v, 5),
                    CreatedAt = GetValue(v, 6),
                    AttachmentName = GetValue(v, 7),
                    AttachmentPath = GetValue(v, 8)
                });
            }

            return list;
        }

        public void AddAssignment(Assignment item)
        {
            var list = GetAssignments();
            item.Id = GetNextId(list.Select(x => x.Id));
            list.Add(item);
            SaveAssignments(list);
        }

        public void DeleteAssignment(int id)
        {
            var list = GetAssignments();
            var item = list.FirstOrDefault(x => x.Id == id);
            if (item == null) return;
            list.Remove(item);
            SaveAssignments(list);

            var subs = GetAssignmentSubmissions()
                .Where(s => s.AssignmentId != id)
                .ToList();
            SaveAssignmentSubmissions(subs);
        }

        private void SaveAssignments(List<Assignment> list)
        {
            var rows = new List<string[]>
            {
                new[] { "Id", "ClassId", "Title", "Description", "DueDate", "CreatedBy", "CreatedAt", "AttachmentName", "AttachmentPath" }
            };

            foreach (var a in list)
            {
                rows.Add(new[]
                {
                    a.Id.ToString(CultureInfo.InvariantCulture),
                    a.ClassId.ToString(CultureInfo.InvariantCulture),
                    a.Title ?? "",
                    a.Description ?? "",
                    a.DueDate ?? "",
                    a.CreatedBy ?? "",
                    a.CreatedAt ?? "",
                    a.AttachmentName ?? "",
                    a.AttachmentPath ?? ""
                });
            }

            WriteCsv("Assignments.csv", rows);
        }

        public List<AssignmentSubmission> GetAssignmentSubmissions()
        {
            var rows = ReadCsv("AssignmentSubmissions.csv");
            var list = new List<AssignmentSubmission>();

            for (int i = 1; i < rows.Count; i++)
            {
                var v = rows[i];
                if (v.Length < 7 ||
                    !int.TryParse(GetValue(v, 0), out int id) ||
                    !int.TryParse(GetValue(v, 1), out int assignmentId))
                {
                    continue;
                }

                list.Add(new AssignmentSubmission
                {
                    Id = id,
                    AssignmentId = assignmentId,
                    StudentCode = GetValue(v, 2),
                    StudentName = GetValue(v, 3),
                    FileName = GetValue(v, 4),
                    FilePath = GetValue(v, 5),
                    SubmittedAt = GetValue(v, 6),
                    Note = GetValue(v, 7),
                    Status = string.IsNullOrWhiteSpace(GetValue(v, 8)) ? "Submitted" : GetValue(v, 8),
                    Score = GetValue(v, 9),
                    Feedback = GetValue(v, 10),
                    GradedBy = GetValue(v, 11),
                    GradedAt = GetValue(v, 12)
                });
            }

            return list;
        }

        public void UpsertSubmission(AssignmentSubmission submission)
        {
            var list = GetAssignmentSubmissions();
            var existing = list.FirstOrDefault(s =>
                s.AssignmentId == submission.AssignmentId &&
                string.Equals(s.StudentCode?.Trim(), submission.StudentCode?.Trim(), StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                existing.StudentName = submission.StudentName;
                existing.FileName = submission.FileName;
                existing.FilePath = submission.FilePath;
                existing.SubmittedAt = submission.SubmittedAt;
                existing.Note = submission.Note;
                existing.Status = submission.Status;
            }
            else
            {
                submission.Id = GetNextId(list.Select(x => x.Id));
                list.Add(submission);
            }

            SaveAssignmentSubmissions(list);
        }

        public bool GradeSubmission(int submissionId, string score, string feedback, string gradedBy)
        {
            var list = GetAssignmentSubmissions();
            var existing = list.FirstOrDefault(s => s.Id == submissionId);
            if (existing == null) return false;

            existing.Score = score;
            existing.Feedback = feedback;
            existing.GradedBy = gradedBy;
            existing.GradedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

            SaveAssignmentSubmissions(list);
            return true;
        }

        private void SaveAssignmentSubmissions(List<AssignmentSubmission> list)
        {
            var rows = new List<string[]>
            {
                new[] { "Id", "AssignmentId", "StudentCode", "StudentName", "FileName", "FilePath", "SubmittedAt", "Note", "Status", "Score", "Feedback", "GradedBy", "GradedAt" }
            };

            foreach (var s in list)
            {
                rows.Add(new[]
                {
                    s.Id.ToString(CultureInfo.InvariantCulture),
                    s.AssignmentId.ToString(CultureInfo.InvariantCulture),
                    s.StudentCode ?? "",
                    s.StudentName ?? "",
                    s.FileName ?? "",
                    s.FilePath ?? "",
                    s.SubmittedAt ?? "",
                    s.Note ?? "",
                    s.Status ?? "Submitted",
                    s.Score ?? "",
                    s.Feedback ?? "",
                    s.GradedBy ?? "",
                    s.GradedAt ?? ""
                });
            }

            WriteCsv("AssignmentSubmissions.csv", rows);
        }
    }
}
