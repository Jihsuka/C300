using System;
using System.ComponentModel.DataAnnotations;

namespace C300.Models
{
    public class LeaveModel
    {
        public int LeaveID { get; set; }

        public string SubmittedBy { get; set; } = null!;

        [Required(ErrorMessage = "Start Date is required")]
        [DataType(DataType.Date)]
        public DateTime LeaveStartDate { get; set; }

        [Required(ErrorMessage = "End Date is required")]
        [DataType(DataType.Date)]
        public DateTime LeaveEndDate { get; set; }

        [Required(ErrorMessage = "Reason for Leave is required")]
        public string Reason { get; set; } = null!;
    }
}
