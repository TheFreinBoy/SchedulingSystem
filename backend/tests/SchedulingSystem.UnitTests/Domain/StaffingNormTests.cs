using SchedulingSystem.Domain.Entities;
using SchedulingSystem.UnitTests.Support;

namespace SchedulingSystem.UnitTests.Domain;

public class StaffingNormTests
{
    [Fact]
    public void Requirement_depends_on_the_weekday()
    {
        var shiftType = Build.ShiftType(1, staff: 4, weekendStaff: 1);

        Assert.Equal(4, shiftType.GetRequiredStaffCount(Build.Monday));
        Assert.Equal(1, shiftType.GetRequiredStaffCount(Build.Monday.AddDays(5)));
    }

    [Fact]
    public void Date_exception_overrides_the_weekday_norm_even_with_zero()
    {
        var shiftType = Build.ShiftType(1, staff: 4);
        shiftType.StaffingExceptions.Add(new ShiftStaffingException { Date = Build.Monday, RequiredStaffCount = 0 });

        Assert.Equal(0, shiftType.GetRequiredStaffCount(Build.Monday));
        Assert.Equal(4, shiftType.GetRequiredStaffCount(Build.Monday.AddDays(7)));
    }

    [Fact]
    public void Without_norms_nobody_is_required()
    {
        var shiftType = Build.ShiftType(1);
        shiftType.StaffingNorms.Clear();

        Assert.Equal(0, shiftType.GetRequiredStaffCount(Build.Monday));
    }
}
