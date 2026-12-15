using System;

namespace IndiaWorks.Domain.E05;

/// <summary>
/// Structured shift timing, weekdays, night/rotational flags for a job posting.
/// </summary>
public sealed class JobSchedule
{
    public Guid Id { get; private set; }
    public Guid JobPostingId { get; private set; }
    public TimeOnly? ShiftStartTime { get; private set; }
    public TimeOnly? ShiftEndTime { get; private set; }
    public bool Monday { get; private set; }
    public bool Tuesday { get; private set; }
    public bool Wednesday { get; private set; }
    public bool Thursday { get; private set; }
    public bool Friday { get; private set; }
    public bool Saturday { get; private set; }
    public bool Sunday { get; private set; }
    public bool IsNightShift { get; private set; }
    public bool IsRotational { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    // Navigation
    public JobPosting? JobPosting { get; private set; }

    private JobSchedule()
    {
    }

    public static JobSchedule Create(
        Guid jobPostingId,
        TimeOnly? shiftStartTime = null,
        TimeOnly? shiftEndTime = null,
        bool monday = false,
        bool tuesday = false,
        bool wednesday = false,
        bool thursday = false,
        bool friday = false,
        bool saturday = false,
        bool sunday = false,
        bool isNightShift = false,
        bool isRotational = false)
    {
        var now = DateTime.UtcNow;
        return new JobSchedule
        {
            Id = Guid.NewGuid(),
            JobPostingId = jobPostingId,
            ShiftStartTime = shiftStartTime,
            ShiftEndTime = shiftEndTime,
            Monday = monday,
            Tuesday = tuesday,
            Wednesday = wednesday,
            Thursday = thursday,
            Friday = friday,
            Saturday = saturday,
            Sunday = sunday,
            IsNightShift = isNightShift,
            IsRotational = isRotational,
            CreatedAt = now,
            UpdatedAt = null
        };
    }

    public void Update(
        TimeOnly? shiftStartTime,
        TimeOnly? shiftEndTime,
        bool monday,
        bool tuesday,
        bool wednesday,
        bool thursday,
        bool friday,
        bool saturday,
        bool sunday,
        bool isNightShift,
        bool isRotational)
    {
        ShiftStartTime = shiftStartTime;
        ShiftEndTime = shiftEndTime;
        Monday = monday;
        Tuesday = tuesday;
        Wednesday = wednesday;
        Thursday = thursday;
        Friday = friday;
        Saturday = saturday;
        Sunday = sunday;
        IsNightShift = isNightShift;
        IsRotational = isRotational;
        UpdatedAt = DateTime.UtcNow;
    }
}