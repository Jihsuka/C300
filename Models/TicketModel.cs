using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace C300.Models;

public class TicketModel
{
    public int PID { get; set; }

   
    [Required(ErrorMessage = "Please enter Title")]
    [StringLength(50, MinimumLength = 5, ErrorMessage = "Title must be between 5-50 chars")]
    public string Title { get; set; } = null!;

    [Required(ErrorMessage = "Please enter Description")]
    [StringLength(200, ErrorMessage = "Max 200 chars")]
    public string Reason { get; set; } = null!;

    [Required(ErrorMessage = "Select a category")]
    public string Category { get; set; } = null!;


    [Required(ErrorMessage = "Select a priority")]
    public string Threat { get; set; } = null!;

    public string Submission { get; set; } = null!;

    public string Condition { get; set; } = null!;

    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd HH:mm:ss}", ApplyFormatInEditMode = true)]
    public DateTime DateTime { get; set; }

    public string? Assigned { get; set; }

    [StringLength(2000, MinimumLength = 5, ErrorMessage = "Solution must be more than 5 character long and less than 2000 characters long, if above 2000 characters, please send the user an email")]
    public string Solution { get; set; } = null!;
}

