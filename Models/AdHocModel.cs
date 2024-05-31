using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;


namespace C300.Models
{
    public class AdHocModel
    {
        [Required(ErrorMessage = "Please enter a Title.")]
        public string Title { get; set; } = null!;

        [Required(ErrorMessage = "Please enter a Notification Description.")]
        public string NotifDesc { get; set; } = null!;

        [Required(ErrorMessage = "Please enter a Date.")]
        [DataType(DataType.Date)]
        public DateTime NotifDate { get; set; }




    }
}
