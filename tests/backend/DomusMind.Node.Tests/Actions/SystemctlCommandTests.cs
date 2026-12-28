using DomusMind.Node.Actions;

namespace DomusMind.Node.Tests.Actions;

public sealed class SystemctlCommandTests
{
    [Theory]
    [InlineData("media-sync.service")]
    [InlineData("backup@weekly.service")]
    [InlineData("a_b-c.1.service")]
    public void Plain_service_names_are_valid(string unit) => SystemctlCommand.IsValidUnit(unit).Should().BeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("media-sync")]
    [InlineData("x.service; rm -rf /")]
    [InlineData("-x.service")]
    [InlineData("a b.service")]
    [InlineData("../x.service")]
    [InlineData("x.service\n")]
    [InlineData("$(id).service")]
    [InlineData("x.socket")]
    public void Anything_else_is_not_a_unit_name(string unit) => SystemctlCommand.IsValidUnit(unit).Should().BeFalse();

    [Fact]
    public void Restart_is_a_fixed_argument_vector_with_the_unit_after_a_separator()
    {
        SystemctlCommand.Restart("media-sync.service").Should().Equal("restart", "--", "media-sync.service");
    }

    [Fact]
    public void Show_asks_only_for_the_three_state_properties()
    {
        SystemctlCommand.Show("media-sync.service").Should().Equal("show", "--property=LoadState,ActiveState,SubState", "--", "media-sync.service");
    }

    [Fact]
    public void An_invalid_unit_never_reaches_an_argument_vector()
    {
        var restart = () => SystemctlCommand.Restart("x.service; reboot");
        var show = () => SystemctlCommand.Show("-x.service");

        restart.Should().Throw<ArgumentException>();
        show.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void The_process_start_has_no_shell_and_passes_each_argument_separately()
    {
        var info = SystemctlCommand.StartInfo("/usr/bin/systemctl", SystemctlCommand.Restart("media-sync.service"));

        info.UseShellExecute.Should().BeFalse();
        info.FileName.Should().Be("/usr/bin/systemctl");
        info.ArgumentList.Should().Equal("restart", "--", "media-sync.service");
        info.Arguments.Should().BeEmpty();
        info.RedirectStandardOutput.Should().BeTrue();
    }

    [Fact]
    public void The_manager_output_is_parsed_into_a_unit_state()
    {
        SystemctlCommand.ParseState("LoadState=loaded\nActiveState=active\nSubState=running\n")
            .Should().Be(new UnitState("loaded", "active", "running"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ActiveState=active\n")]
    [InlineData("garbage")]
    public void Incomplete_manager_output_gives_no_state(string output) => SystemctlCommand.ParseState(output).Should().BeNull();
}
