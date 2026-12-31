using EduHub.MiniApi.Rules;

namespace EduHub.MiniApi.Tests.Unit;

/// <summary>3.1: unit tests for the pure rules in RegistrationRules (no database, no HTTP).</summary>
public class RegistrationRulesTests
{
    // Example (given): one [Fact] written with the AAA pattern.
    [Fact]
    public void HasSeat_KhoaConCho_TraTrue()
    {
        // Arrange
        const int capacity = 30;
        const int active = 10;

        // Act
        var result = RegistrationRules.HasSeat(capacity, active);

        // Assert
        Assert.True(result);
    }

    // TODO(bt03-3.1): write at least 6 more cases, using both [Fact] and [Theory] + [InlineData]:
    //   - HasSeat at the boundaries (capacity - 1, capacity, more than capacity)
    //   - CanChangeStatus: allowed and forbidden transitions (a cancelled registration cannot change)
    //   - IsValidTargetStatus: valid values, wrong case, empty string, null
    //   Name tests as Method_Situation_Result, e.g. HasSeat_KhoaDaDay_TraFalse.
    [Fact]
    public void HasSeat_ConDungMotCho_TraTrue()
    {
        var result = RegistrationRules.HasSeat(capacity: 30, activeCount: 29);
        Assert.True(result);
    }

    [Theory]
    [InlineData(30, 30)]
    [InlineData(30, 31)]
    public void HasSeat_KhoaDaDayHoacVuotSucChua_TraFalse(int capacity, int activeCount)
    {
        var result = RegistrationRules.HasSeat(capacity, activeCount);
        Assert.False(result);
    }

    [Theory]
    [InlineData("pending", "confirmed")]
    [InlineData("pending", "cancelled")]
    [InlineData("confirmed", "cancelled")]
    public void CanChangeStatus_ChuyenHopLe_TraTrue(string from, string to)
    {
        var result = RegistrationRules.CanChangeStatus(from, to);
        Assert.True(result);
    }

    [Theory]
    [InlineData("cancelled", "confirmed")]
    [InlineData("cancelled", "pending")]
    [InlineData("confirmed", "confirmed")]
    [InlineData("confirmed", "pending")]
    [InlineData("pending", "pending")]
    public void CanChangeStatus_ChuyenKhongHopLe_TraFalse(string from, string to)
    {
        var result = RegistrationRules.CanChangeStatus(from, to);
        Assert.False(result);
    }

    [Theory]
    [InlineData("confirmed")]
    [InlineData("cancelled")]
    public void IsValidTargetStatus_GiaTriHopLe_TraTrue(string status)
    {
        var result = RegistrationRules.IsValidTargetStatus(status);
        Assert.True(result);
    }

    [Theory]
    [InlineData("Confirmed")]
    [InlineData("CANCELLED")]
    [InlineData("pending")]
    [InlineData("")]
    [InlineData(null)]
    public void IsValidTargetStatus_GiaTriKhongHopLe_TraFalse(string? status)
    {
        var result = RegistrationRules.IsValidTargetStatus(status);
        Assert.False(result);
    }
}
