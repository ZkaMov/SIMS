
using System.Globalization;
using System.Text;
using SIMS.Models;

namespace SIMS.Services
{
    public class SchoolDataService
    {
        private readonly string _dataPath;

        public SchoolDataService(IWebHostEnvironment environment)
        {
            _dataPath = Path.Combine(
                environment.ContentRootPath, "Data");

            Directory.CreateDirectory(_dataPath);

            EnsureFile("ClassSchedules.csv",
                "Id,CourseCode,Subject,ClassName,Lecturer,Room,StudyDate,StartTime,EndTime,Semester,AcademicYear");

            EnsureFile("Grades.csv",
                "Id,StudentCode,Subject,Semester,AcademicYear,AssignmentGrade,ExamGrade,FinalGrade,Result");

            EnsureFile("Tuitions.csv",
                "Id,StudentCode,Semester,AcademicYear,TuitionFee,AmountPaid,PaymentDate");
        }

        private string PathFor(string file)
            => Path.Combine(_dataPath, file);

        private void EnsureFile(string file, string header)
        {
            if (!File.Exists(PathFor(file)))
                File.WriteAllText(
                    PathFor(file),
                    header + Environment.NewLine,
                    new UTF8Encoding(true));
        }

        private string Escape(string value)
        {
            value ??= "";

            if (value.Contains(',') ||
                value.Contains('"') ||
                value.Contains('\n') ||
                value.Contains('\r'))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }

        private string[] ParseLine(string line)
        {
            var result = new List<string>();
            var value = new StringBuilder();
            bool quoted = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];

                if (c == '"')
                {
                    if (quoted && i + 1 < line.Length &&
                        line[i + 1] == '"')
                    {
                        value.Append('"');
                        i++;
                    }
                    else
                    {
                        quoted = !quoted;
                    }
                }
                else if (c == ',' && !quoted)
                {
                    result.Add(value.ToString());
                    value.Clear();
                }
                else
                {
                    value.Append(c);
                }
            }

            result.Add(value.ToString());
            return result.ToArray();
        }

        private List<string[]> Read(string file)
        {
            var rows = new List<string[]>();

            if (!File.Exists(PathFor(file)))
                return rows;

            var lines = File.ReadAllLines(
                PathFor(file), Encoding.UTF8);

            foreach (var line in lines)
            {
                if (!string.IsNullOrWhiteSpace(line))
                    rows.Add(ParseLine(line));
            }

            return rows;
        }

        private void Write(string file, List<string[]> rows)
        {
            var lines = rows.Select(row =>
                string.Join(",", row.Select(Escape)));

            File.WriteAllLines(
                PathFor(file),
                lines,
                new UTF8Encoding(true));
        }

        private int NextId(List<string[]> rows)
        {
            int max = 0;

            foreach (var row in rows.Skip(1))
            {
                if (row.Length > 0 &&
                    int.TryParse(row[0], out int id))
                    max = Math.Max(max, id);
            }

            return max + 1;
        }

        private static string Get(string[] row, int index)
            => index < row.Length ? row[index] : "";

        private static double Number(string value)
            => double.TryParse(value,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out double result) ? result : 0;

        private static decimal Money(string value)
            => decimal.TryParse(value,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out decimal result) ? result : 0;

        // ==========================================
        // CLASS SCHEDULE
        // ==========================================

        public List<ClassSchedule> GetSchedules()
        {
            var rows = Read("ClassSchedules.csv");
            var result = new List<ClassSchedule>();

            foreach (var r in rows.Skip(1))
            {
                if (r.Length < 11 ||
                    !int.TryParse(r[0], out int id))
                    continue;

                result.Add(new ClassSchedule
                {
                    Id = id,
                    CourseCode = r[1],
                    Subject = r[2],
                    ClassName = r[3],
                    Lecturer = r[4],
                    Room = r[5],
                    StudyDate = r[6],
                    StartTime = r[7],
                    EndTime = r[8],
                    Semester = r[9],
                    AcademicYear = r[10]
                });
            }

            return result;
        }

        public void AddSchedule(ClassSchedule item)
        {
            var items = GetSchedules();
            item.Id = items.Count == 0
                ? 1 : items.Max(x => x.Id) + 1;

            items.Add(item);
            SaveSchedules(items);
        }

        public void UpdateSchedule(ClassSchedule item)
        {
            var items = GetSchedules();
            var old = items.FirstOrDefault(x => x.Id == item.Id);

            if (old == null) return;

            old.CourseCode = item.CourseCode;
            old.Subject = item.Subject;
            old.ClassName = item.ClassName;
            old.Lecturer = item.Lecturer;
            old.Room = item.Room;
            old.StudyDate = item.StudyDate;
            old.StartTime = item.StartTime;
            old.EndTime = item.EndTime;
            old.Semester = item.Semester;
            old.AcademicYear = item.AcademicYear;

            SaveSchedules(items);
        }

        public void DeleteSchedule(int id)
        {
            var items = GetSchedules();
            items.RemoveAll(x => x.Id == id);
            SaveSchedules(items);
        }

        private void SaveSchedules(List<ClassSchedule> items)
        {
            var rows = new List<string[]>
            {
                new[] { "Id", "CourseCode", "Subject",
                    "ClassName", "Lecturer", "Room",
                    "StudyDate", "StartTime", "EndTime",
                    "Semester", "AcademicYear" }
            };

            rows.AddRange(items.Select(x => new[]
            {
                x.Id.ToString(),
                x.CourseCode, x.Subject, x.ClassName,
                x.Lecturer, x.Room, x.StudyDate,
                x.StartTime, x.EndTime, x.Semester,
                x.AcademicYear
            }));

            Write("ClassSchedules.csv", rows);
        }

        // ==========================================
        // GRADES
        // ==========================================

        public List<Grade> GetGrades()
        {
            var rows = Read("Grades.csv");
            var result = new List<Grade>();

            foreach (var r in rows.Skip(1))
            {
                if (r.Length < 9 ||
                    !int.TryParse(r[0], out int id))
                    continue;

                result.Add(new Grade
                {
                    Id = id,
                    StudentCode = r[1],
                    Subject = r[2],
                    Semester = r[3],
                    AcademicYear = r[4],
                    AssignmentGrade = Number(r[5]),
                    ExamGrade = Number(r[6]),
                    FinalGrade = Number(r[7]),
                    Result = r[8]
                });
            }

            return result;
        }

        public void AddGrade(Grade item)
        {
            var items = GetGrades();

            item.Id = items.Count == 0
                ? 1 : items.Max(x => x.Id) + 1;

            item.FinalGrade = Math.Round(
                item.AssignmentGrade * 0.4 +
                item.ExamGrade * 0.6, 2);

            item.Result = item.FinalGrade >= 5
                ? "Pass" : "Fail";

            items.Add(item);
            SaveGrades(items);
        }

        public void UpdateGrade(Grade item)
        {
            var items = GetGrades();
            var old = items.FirstOrDefault(x => x.Id == item.Id);

            if (old == null) return;

            old.StudentCode = item.StudentCode;
            old.Subject = item.Subject;
            old.Semester = item.Semester;
            old.AcademicYear = item.AcademicYear;
            old.AssignmentGrade = item.AssignmentGrade;
            old.ExamGrade = item.ExamGrade;

            old.FinalGrade = Math.Round(
                item.AssignmentGrade * 0.4 +
                item.ExamGrade * 0.6, 2);

            old.Result = old.FinalGrade >= 5
                ? "Pass" : "Fail";

            SaveGrades(items);
        }

        public void DeleteGrade(int id)
        {
            var items = GetGrades();
            items.RemoveAll(x => x.Id == id);
            SaveGrades(items);
        }

        private void SaveGrades(List<Grade> items)
        {
            var rows = new List<string[]>
            {
                new[] { "Id", "StudentCode", "Subject",
                    "Semester", "AcademicYear",
                    "AssignmentGrade", "ExamGrade",
                    "FinalGrade", "Result" }
            };

            rows.AddRange(items.Select(x => new[]
            {
                x.Id.ToString(),
                x.StudentCode, x.Subject, x.Semester,
                x.AcademicYear,
                x.AssignmentGrade.ToString(CultureInfo.InvariantCulture),
                x.ExamGrade.ToString(CultureInfo.InvariantCulture),
                x.FinalGrade.ToString(CultureInfo.InvariantCulture),
                x.Result
            }));

            Write("Grades.csv", rows);
        }

        // ==========================================
        // TUITION
        // ==========================================

        public List<Tuition> GetTuitions()
        {
            var rows = Read("Tuitions.csv");
            var result = new List<Tuition>();

            foreach (var r in rows.Skip(1))
            {
                if (r.Length < 7 ||
                    !int.TryParse(r[0], out int id))
                    continue;

                result.Add(new Tuition
                {
                    Id = id,
                    StudentCode = r[1],
                    Semester = r[2],
                    AcademicYear = r[3],
                    TuitionFee = Money(r[4]),
                    AmountPaid = Money(r[5]),
                    PaymentDate = r[6]
                });
            }

            return result;
        }

        public void AddTuition(Tuition item)
        {
            var items = GetTuitions();

            item.Id = items.Count == 0
                ? 1 : items.Max(x => x.Id) + 1;

            items.Add(item);
            SaveTuitions(items);
        }

        public void UpdateTuition(Tuition item)
        {
            var items = GetTuitions();
            var old = items.FirstOrDefault(x => x.Id == item.Id);

            if (old == null) return;

            old.StudentCode = item.StudentCode;
            old.Semester = item.Semester;
            old.AcademicYear = item.AcademicYear;
            old.TuitionFee = item.TuitionFee;
            old.AmountPaid = item.AmountPaid;
            old.PaymentDate = item.PaymentDate;

            SaveTuitions(items);
        }

        public void DeleteTuition(int id)
        {
            var items = GetTuitions();
            items.RemoveAll(x => x.Id == id);
            SaveTuitions(items);
        }

        private void SaveTuitions(List<Tuition> items)
        {
            var rows = new List<string[]>
            {
                new[] { "Id", "StudentCode", "Semester",
                    "AcademicYear", "TuitionFee",
                    "AmountPaid", "PaymentDate" }
            };

            rows.AddRange(items.Select(x => new[]
            {
                x.Id.ToString(),
                x.StudentCode, x.Semester, x.AcademicYear,
                x.TuitionFee.ToString(CultureInfo.InvariantCulture),
                x.AmountPaid.ToString(CultureInfo.InvariantCulture),
                x.PaymentDate
            }));

            Write("Tuitions.csv", rows);
        }

        // ==========================================
        // USER MANAGEMENT
        // Uses existing Users.csv
        // ==========================================

        public List<User> GetUsers()
        {
            var rows = Read("Users.csv");
            var result = new List<User>();

            foreach (var r in rows.Skip(1))
            {
                if (r.Length < 4 ||
                    !int.TryParse(r[0], out int id))
                    continue;

                result.Add(new User
                {
                    Id = id,
                    Username = Get(r, 1),
                    Password = Get(r, 2),
                    Role = Get(r, 3),
                    StudentCode = Get(r, 4)
                });
            }

            return result;
        }

        public void AddUser(User item)
        {
            var items = GetUsers();

            item.Id = items.Count == 0
                ? 1 : items.Max(x => x.Id) + 1;

            items.Add(item);
            SaveUsers(items);
        }

        public void UpdateUser(User item)
        {
            var items = GetUsers();
            var old = items.FirstOrDefault(x => x.Id == item.Id);

            if (old == null) return;

            old.Username = item.Username;
            old.Password = item.Password;
            old.Role = item.Role;
            old.StudentCode = item.StudentCode;

            SaveUsers(items);
        }

        public void DeleteUser(int id)
        {
            var items = GetUsers();
            items.RemoveAll(x => x.Id == id);
            SaveUsers(items);
        }

        private void SaveUsers(List<User> items)
        {
            var rows = new List<string[]>
            {
                new[] { "Id", "Username", "Password",
                    "Role", "StudentCode" }
            };

            rows.AddRange(items.Select(x => new[]
            {
                x.Id.ToString(),
                x.Username, x.Password, x.Role,
                x.StudentCode
            }));

            Write("Users.csv", rows);
        }
    }
}
