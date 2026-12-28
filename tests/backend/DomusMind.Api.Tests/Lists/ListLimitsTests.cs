using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Modules.Lists.Contracts;
using FluentAssertions;

namespace DomusMind.Api.Tests.Lists;

public sealed class ListLimitsTests
{
    [Fact]
    public void Published_limits_match_the_domain_limits()
    {
        ListLimits.NameMaxLength.Should().Be(ListName.MaxLength);
        ListLimits.ItemNameMaxLength.Should().Be(ListItemName.MaxLength);
    }
}
