using System.ComponentModel.DataAnnotations;

namespace EventEaseApp.Models;

/// <summary>Form model for registering an attendee to an event.</summary>
public sealed class Registration
{
    [Range(1, int.MaxValue, ErrorMessage = "Please choose an event.")]
    public int EventId { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Range(1, 10, ErrorMessage = "You can register between 1 and 10 attendees.")]
    public int Attendees { get; set; } = 1;
}
