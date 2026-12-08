
namespace SIMS.Models
{
    public class Tuition
    {
        public int Id { get; set; }
        public string StudentCode { get; set; } = "";
        public string Semester { get; set; } = "";
        public string AcademicYear { get; set; } = "";
        public decimal TuitionFee { get; set; }
        public decimal AmountPaid { get; set; }
        public decimal OutstandingBalance =>
            TuitionFee - AmountPaid;
        public string PaymentStatus =>
            AmountPaid >= TuitionFee ? "Paid" : "Unpaid";
        public string PaymentDate { get; set; } = "";
    }
}
