using Aklena.Domain.Taste;

namespace Aklena.Domain.Tests.Taste;

public class UserSettingsTests
{
    [Fact]
    public void DefaultCooldown_Is7() => Assert.Equal(7, new UserSettings { UserId = Guid.NewGuid() }.CooldownDays);
}
