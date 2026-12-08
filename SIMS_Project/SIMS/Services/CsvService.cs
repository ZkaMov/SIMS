
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using SIMS.Models;

namespace SIMS.Services
{
    public partial class CsvService
    {
        private readonly string _dataPath;

        public CsvService(IWebHostEnvironment environment)
        {
            _dataPath = Path.Combine(
                environment.ContentRootPath, "Data");

            Directory.CreateDirectory(_dataPath);
        }

        // CSV HELPER FUNCTIONS

        private string GetFilePath(string fileName)
        {
            return Path.Combine(_dataPath, fileName);
        }

        private List<string[]> ReadCsv(string fileName)
        {
            string filePath = GetFilePath(fileName);
            var rows = new List<string[]>();

            if (!File.Exists(filePath))
                return rows;

            using var reader = new StreamReader(filePath, Encoding.UTF8);

            string? line;
            var fields = new List<string>();
            var field = new StringBuilder();
            bool inQuotes = false;
            bool fieldStarted = false;

            while ((line = reader.ReadLine()) != null)
            {
                if (inQuotes)
                    field.Append('\n');

                for (int i = 0; i < line.Length; i++)
                {
                    char current = line[i];

                    if (current == '"')
                    {
                        if (inQuotes &&
                            i + 1 < line.Length &&
                            line[i + 1] == '"')
                        {
                            field.Append('"');
                            i++;
                        }
                        else if (inQuotes)
                        {
                            inQuotes = false;
                        }
                        else if (!fieldStarted || field.Length == 0)
                        {
                            inQuotes = true;
                            fieldStarted = true;
                        }
                        else
                        {
                            field.Append(current);
                        }
                    }
                    else if (current == ',' && !inQuotes)
                    {
                        fields.Add(field.ToString());
                        field.Clear();
                        fieldStarted = false;
                    }
                    else
                    {
                        field.Append(current);
                        fieldStarted = true;
                    }
                }

                if (inQuotes)
                    continue;

                fields.Add(field.ToString());
                rows.Add(fields.ToArray());

                fields.Clear();
                field.Clear();
                fieldStarted = false;
            }

            if (inQuotes)
                throw new InvalidDataException(
                    $"The CSV file '{fileName}' contains an unclosed quoted field.");

            return rows;
        }

        private string EscapeCsv(string? value)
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

        private void WriteCsv(string fileName, List<string[]> rows)
        {
            string filePath = GetFilePath(fileName);

            var lines = rows.Select(row =>
                string.Join(",", row.Select(EscapeCsv)));

            File.WriteAllLines(filePath, lines, new UTF8Encoding(true));
        }

        private static string GetValue(string[] values, int index)
        {
            return index < values.Length ? values[index] : "";
        }

        private static int GetNextId(IEnumerable<int> ids)
        {
            return ids.DefaultIfEmpty(0).Max() + 1;
        }

        // STUDENT FUNCTIONS

        public List<Student> GetStudents()
        {
            string filePath = GetFilePath("Students.csv");

            var rows = ReadCsv("Students.csv");
            var students = new List<Student>();

            Console.WriteLine("================================");
            Console.WriteLine("STUDENT CSV PATH: " + filePath);
            Console.WriteLine("TOTAL CSV ROWS: " + rows.Count);

            for (int i = 1; i < rows.Count; i++)
            {
                var values = rows[i];

                // Skip empty rows
                if (values.Length == 0 ||
                    values.All(string.IsNullOrWhiteSpace))
                {
                    continue;
                }

                // Check CSV columns
                if (values.Length < 8)
                {
                    Console.WriteLine(
                        "INVALID ROW (NOT ENOUGH COLUMNS): " + (i + 1));
                    continue;
                }

                // Read Student ID
                if (!int.TryParse(
                    values[0].Trim(),
                    out int id))
                {
                    Console.WriteLine(
                        "INVALID STUDENT ID AT ROW: " + (i + 1));
                    continue;
                }

                // Read Course ID
                if (!int.TryParse(
                    values[7].Trim(),
                    out int courseId))
                {
                    Console.WriteLine(
                        "INVALID COURSE ID AT ROW: " + (i + 1));
                    continue;
                }

                Student student = new Student
                {
                    Id = id,
                    StudentCode = values[1].Trim(),
                    FullName = values[2].Trim(),
                    DateOfBirth = values[3].Trim(),
                    Email = values[4].Trim(),
                    Phone = values[5].Trim(),
                    AcademicRecord = values[6].Trim(),
                    CourseId = courseId,
                    Major = values.Length >= 9 ? values[8].Trim() : ""
                };

                students.Add(student);
            }

            Console.WriteLine("STUDENTS LOADED: " + students.Count);
            Console.WriteLine("================================");

            return students;
        }

        public void AddStudent(Student student)
        {
            var students = GetStudents();

            student.Id = GetNextId(students.Select(s => s.Id));

            students.Add(student);
            SaveStudents(students);
        }

        public void UpdateStudent(Student updatedStudent)
        {
            var students = GetStudents();

            var student = students.FirstOrDefault(
                s => s.Id == updatedStudent.Id);

            if (student == null)
                return;

            student.StudentCode = updatedStudent.StudentCode;
            student.FullName = updatedStudent.FullName;
            student.DateOfBirth = updatedStudent.DateOfBirth;
            student.Email = updatedStudent.Email;
            student.Phone = updatedStudent.Phone;
            student.AcademicRecord = updatedStudent.AcademicRecord;
            student.CourseId = updatedStudent.CourseId;
            student.Major = updatedStudent.Major;

            SaveStudents(students);
        }

        public void DeleteStudent(int id)
        {
            var students = GetStudents();

            var student = students.FirstOrDefault(
                s => s.Id == id);

            if (student == null)
                return;

            students.Remove(student);
            SaveStudents(students);
        }

        private void SaveStudents(List<Student> students)
        {
            var rows = new List<string[]>
            {
                new[]
                {
                    "Id", "StudentCode", "FullName", "DateOfBirth",
                    "Email", "Phone", "AcademicRecord", "CourseId", "Major"
                }
            };

            foreach (var student in students)
            {
                rows.Add(new[]
                {
                    student.Id.ToString(CultureInfo.InvariantCulture),
                    student.StudentCode ?? "",
                    student.FullName ?? "",
                    student.DateOfBirth ?? "",
                    student.Email ?? "",
                    student.Phone ?? "",
                    student.AcademicRecord ?? "",
                    student.CourseId.ToString(CultureInfo.InvariantCulture),
                    student.Major ?? ""
                });
            }

            WriteCsv("Students.csv", rows);
        }

        // COURSE FUNCTIONS

        public List<Course> GetCourses()
        {
            var rows = ReadCsv("Courses.csv");
            var courses = new List<Course>();

            for (int i = 1; i < rows.Count; i++)
            {
                var values = rows[i];

                if (values.Length < 5 ||
                    !int.TryParse(values[0], out int id) ||
                    !int.TryParse(values[4], out int maxStudents))
                {
                    continue;
                }

                courses.Add(new Course
                {
                    Id = id,
                    CourseCode = values[1],
                    CourseName = values[2],
                    Description = values[3],
                    MaxStudents = maxStudents
                });
            }

            return courses;
        }

        public void AddCourse(Course course)
        {
            var courses = GetCourses();

            course.Id = GetNextId(courses.Select(c => c.Id));

            courses.Add(course);
            SaveCourses(courses);
        }

        public void UpdateCourse(Course updatedCourse)
        {
            var courses = GetCourses();

            var course = courses.FirstOrDefault(
                c => c.Id == updatedCourse.Id);

            if (course == null)
                return;

            course.CourseCode = updatedCourse.CourseCode;
            course.CourseName = updatedCourse.CourseName;
            course.Description = updatedCourse.Description;
            course.MaxStudents = updatedCourse.MaxStudents;

            SaveCourses(courses);
        }

        public bool IsCourseInUse(int courseId)
        {
            return GetStudents().Any(s => s.CourseId == courseId);
        }

        public bool DeleteCourse(int id)
        {
            var courses = GetCourses();

            var course = courses.FirstOrDefault(c => c.Id == id);

            if (course == null)
                return false;

            if (IsCourseInUse(id))
                return false;

            courses.Remove(course);
            SaveCourses(courses);

            return true;
        }

        private void SaveCourses(List<Course> courses)
        {
            var rows = new List<string[]>
            {
                new[]
                {
                    "Id", "CourseCode", "CourseName",
                    "Description", "MaxStudents"
                }
            };

            foreach (var course in courses)
            {
                rows.Add(new[]
                {
                    course.Id.ToString(CultureInfo.InvariantCulture),
                    course.CourseCode ?? "",
                    course.CourseName ?? "",
                    course.Description ?? "",
                    course.MaxStudents.ToString(CultureInfo.InvariantCulture)
                });
            }

            WriteCsv("Courses.csv", rows);
        }

        // USER FUNCTIONS

        public List<User> GetUsers()
        {
            var rows = ReadCsv("Users.csv");
            var users = new List<User>();

            for (int i = 1; i < rows.Count; i++)
            {
                var values = rows[i];

                if (values.Length < 4 ||
                    !int.TryParse(values[0], out int id))
                {
                    continue;
                }

                users.Add(new User
                {
                    Id = id,
                    Username = values[1],
                    Password = values[2],
                    Role = values[3],
                    StudentCode = GetValue(values, 4),
                    FullName = GetValue(values, 5),
                    DateOfBirth = GetValue(values, 6),
                    Email = GetValue(values, 7),
                    Phone = GetValue(values, 8),
                    Position = GetValue(values, 9),
                    Department = GetValue(values, 10),
                    TeachingSubject = GetValue(values, 11)
                });
            }

            return users;
        }

        // SCHEDULE FUNCTIONS

        public List<ClassSchedule> GetSchedules()
        {
            string filePath = GetFilePath("Schedules.csv");

            if (!File.Exists(filePath))
            {
                var sampleSchedules = new List<ClassSchedule>
                {
                    new ClassSchedule
                    {
                        Id = 1,
                        CourseCode = "PRG",
                        Subject = "Programming",
                        ClassName = "SE1801",
                        Lecturer = "Mr. Nguyen",
                        Room = "Room A101",
                        StudyDate = "2026-11-16",
                        StartTime = "08:00",
                        EndTime = "10:00",
                        Semester = "Semester 1",
                        AcademicYear = "2026-2027"
                    },
                    new ClassSchedule
                    {
                        Id = 2,
                        CourseCode = "DBD",
                        Subject = "Database Design",
                        ClassName = "SE1801",
                        Lecturer = "Mr. Tran",
                        Room = "Room B202",
                        StudyDate = "2026-11-17",
                        StartTime = "13:00",
                        EndTime = "15:00",
                        Semester = "Semester 1",
                        AcademicYear = "2026-2027"
                    },
                    new ClassSchedule
                    {
                        Id = 3,
                        CourseCode = "NET",
                        Subject = "Networking",
                        ClassName = "SE1801",
                        Lecturer = "Mr. Le",
                        Room = "Lab 301",
                        StudyDate = "2026-11-18",
                        StartTime = "09:00",
                        EndTime = "11:00",
                        Semester = "Semester 1",
                        AcademicYear = "2026-2027"
                    }
                };

                SaveSchedules(sampleSchedules);
            }

            var rows = ReadCsv("Schedules.csv");
            var schedules = new List<ClassSchedule>();

            for (int i = 1; i < rows.Count; i++)
            {
                var values = rows[i];

                if (values.Length < 11 ||
                    !int.TryParse(values[0], out int id))
                {
                    continue;
                }

                bool restrictToAssigned = false;
                if (values.Length >= 12)
                {
                    bool.TryParse(GetValue(values, 11), out restrictToAssigned);
                }

                schedules.Add(new ClassSchedule
                {
                    Id = id,
                    CourseCode = values[1],
                    Subject = values[2],
                    ClassName = values[3],
                    Lecturer = values[4],
                    Room = values[5],
                    StudyDate = values[6],
                    StartTime = values[7],
                    EndTime = values[8],
                    Semester = values[9],
                    AcademicYear = values[10],
                    RestrictToAssigned = restrictToAssigned
                });
            }

            return schedules;
        }

        public void AddSchedule(ClassSchedule schedule)
        {
            var schedules = GetSchedules();

            schedule.Id = GetNextId(
                schedules.Select(s => s.Id));

            schedules.Add(schedule);

            SaveSchedules(schedules);
        }

        public void UpdateSchedule(ClassSchedule updatedSchedule)
        {
            var schedules = GetSchedules();

            var schedule = schedules.FirstOrDefault(
                s => s.Id == updatedSchedule.Id);

            if (schedule == null)
                return;

            schedule.CourseCode = updatedSchedule.CourseCode;
            schedule.Subject = updatedSchedule.Subject;
            schedule.ClassName = updatedSchedule.ClassName;
            schedule.Lecturer = updatedSchedule.Lecturer;
            schedule.Room = updatedSchedule.Room;
            schedule.StudyDate = updatedSchedule.StudyDate;
            schedule.StartTime = updatedSchedule.StartTime;
            schedule.EndTime = updatedSchedule.EndTime;
            schedule.Semester = updatedSchedule.Semester;
            schedule.AcademicYear = updatedSchedule.AcademicYear;
            schedule.RestrictToAssigned = updatedSchedule.RestrictToAssigned;

            SaveSchedules(schedules);
        }

        public void DeleteSchedule(int id)
        {
            var schedules = GetSchedules();

            var schedule = schedules.FirstOrDefault(
                s => s.Id == id);

            if (schedule == null)
                return;

            schedules.Remove(schedule);

            SaveSchedules(schedules);
            DeleteSchedulePermissionsForSchedule(id);
        }

        private void SaveSchedules(List<ClassSchedule> schedules)
        {
            var rows = new List<string[]>
            {
                new[]
                {
                    "Id",
                    "CourseCode",
                    "Subject",
                    "ClassName",
                    "Lecturer",
                    "Room",
                    "StudyDate",
                    "StartTime",
                    "EndTime",
                    "Semester",
                    "AcademicYear",
                    "RestrictToAssigned"
                }
            };

            foreach (var schedule in schedules)
            {
                rows.Add(new[]
                {
                    schedule.Id.ToString(CultureInfo.InvariantCulture),
                    schedule.CourseCode ?? "",
                    schedule.Subject ?? "",
                    schedule.ClassName ?? "",
                    schedule.Lecturer ?? "",
                    schedule.Room ?? "",
                    schedule.StudyDate ?? "",
                    schedule.StartTime ?? "",
                    schedule.EndTime ?? "",
                    schedule.Semester ?? "",
                    schedule.AcademicYear ?? "",
                    schedule.RestrictToAssigned.ToString()
                });
            }

            WriteCsv("Schedules.csv", rows);
        }

        // GRADE FUNCTIONS

        public List<Grade> GetGrades()
        {
            var rows = ReadCsv("Grades.csv");
            var grades = new List<Grade>();

            for (int i = 1; i < rows.Count; i++)
            {
                var values = rows[i];

                if (values.Length < 10 ||
                    !int.TryParse(values[0], out int id) ||
                    !double.TryParse(values[7], NumberStyles.Any,
                        CultureInfo.InvariantCulture, out double assignment) ||
                    !double.TryParse(values[8], NumberStyles.Any,
                        CultureInfo.InvariantCulture, out double midterm) ||
                    !double.TryParse(values[9], NumberStyles.Any,
                        CultureInfo.InvariantCulture, out double final))
                {
                    continue;
                }

                double total = Math.Round(
                    assignment * 0.2 +
                    midterm * 0.3 +
                    final * 0.5, 2);

                grades.Add(new Grade
                {
                    Id = id,
                    StudentCode = values[1],
                    StudentName = values[2],
                    CourseCode = values[3],
                    Subject = values[4],
                    Semester = values[5],
                    AcademicYear = values[6],
                    AssignmentScore = assignment,
                    MidtermScore = midterm,
                    FinalScore = final,
                    Result = total >= 5 ? "Pass" : "Fail"
                });
            }

            return grades;
        }

        public void AddGrade(Grade grade)
        {
            var grades = GetGrades();

            grade.Id = GetNextId(
                grades.Select(g => g.Id));

            grade.Result = grade.TotalScore >= 5 ? "Pass" : "Fail";

            grades.Add(grade);

            SaveGrades(grades);
        }

        public void UpdateGrade(Grade updatedGrade)
        {
            var grades = GetGrades();

            var grade = grades.FirstOrDefault(
                g => g.Id == updatedGrade.Id);

            if (grade == null)
                return;

            grade.StudentCode = updatedGrade.StudentCode;
            grade.StudentName = updatedGrade.StudentName;
            grade.CourseCode = updatedGrade.CourseCode;
            grade.Subject = updatedGrade.Subject;
            grade.Semester = updatedGrade.Semester;
            grade.AcademicYear = updatedGrade.AcademicYear;
            grade.AssignmentScore = updatedGrade.AssignmentScore;
            grade.MidtermScore = updatedGrade.MidtermScore;
            grade.FinalScore = updatedGrade.FinalScore;
            grade.Result = grade.TotalScore >= 5 ? "Pass" : "Fail";

            SaveGrades(grades);
        }

        public void DeleteGrade(int id)
        {
            var grades = GetGrades();

            var grade = grades.FirstOrDefault(
                g => g.Id == id);

            if (grade == null)
                return;

            grades.Remove(grade);

            SaveGrades(grades);
        }

        private void SaveGrades(List<Grade> grades)
        {
            var rows = new List<string[]>
            {
                new[]
                {
                    "Id",
                    "StudentCode",
                    "StudentName",
                    "CourseCode",
                    "Subject",
                    "Semester",
                    "AcademicYear",
                    "AssignmentScore",
                    "MidtermScore",
                    "FinalScore"
                }
            };

            foreach (var grade in grades)
            {
                rows.Add(new[]
                {
                    grade.Id.ToString(CultureInfo.InvariantCulture),
                    grade.StudentCode ?? "",
                    grade.StudentName ?? "",
                    grade.CourseCode ?? "",
                    grade.Subject ?? "",
                    grade.Semester ?? "",
                    grade.AcademicYear ?? "",
                    grade.AssignmentScore.ToString(CultureInfo.InvariantCulture),
                    grade.MidtermScore.ToString(CultureInfo.InvariantCulture),
                    grade.FinalScore.ToString(CultureInfo.InvariantCulture)
                });
            }

            WriteCsv("Grades.csv", rows);
        }
    }
}
