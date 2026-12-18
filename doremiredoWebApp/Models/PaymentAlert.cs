namespace doremiredoWebApp.Models;

public class PaymentAlert
{
    public int PaymentId { get; set; }

    public string StudentName { get; set; }

    public string CourseName { get; set; }

    public decimal Amount { get; set; }

    public DateTime DueDate { get; set; }

    public string AlertType { get; set; } // "Overdue" or "Due Soon"

    public int DaysRemaining { get; set; }

}
