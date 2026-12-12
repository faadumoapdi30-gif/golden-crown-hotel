using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GoldenCrownHotel.Models;

public class HousekeepingTask
{
    public int Id { get; set; }

    [Display(Name = "Room")]
    public int RoomId { get; set; }

    public Room? Room { get; set; }

    [Display(Name = "Task type")]
    public HousekeepingTaskType TaskType { get; set; } = HousekeepingTaskType.DepartureClean;

    public HousekeepingPriority Priority { get; set; } = HousekeepingPriority.Normal;

    public HousekeepingStatus Status { get; set; } = HousekeepingStatus.Pending;

    [StringLength(120)]
    [Display(Name = "Assigned to")]
    public string? AssignedTo { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Scheduled for")]
    public DateOnly ScheduledFor { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [StringLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Completed at")]
    public DateTime? CompletedAt { get; set; }

    [NotMapped]
    public bool IsOverdue => Status != HousekeepingStatus.Completed
        && Status != HousekeepingStatus.Inspected
        && ScheduledFor < DateOnly.FromDateTime(DateTime.Today);
}
