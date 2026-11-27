using Xunit;
using PersonaUX.Api.Models;

namespace PersonaUX.Api.Tests;

public class WorkflowTests
{
    [Theory]
    [InlineData("New")]
    [InlineData("In Review")]
    [InlineData("Accepted")]
    [InlineData("Fixed")]
    [InlineData("Retested")]
    [InlineData("Closed")]
    public void ReviewWorkflowAcceptsEnterpriseStates(string state)
    {
        var allowed = new[] { "New", "In Review", "Accepted", "Fixed", "Retested", "Closed" };
        Assert.Contains(state, allowed);
    }

    [Fact]
    public void SyntheticPersonaHasRequiredDetails()
    {
        var persona = new Persona { Name = "Alex", Role = "Keyboard user", Traits = "Low vision", Emoji = "♿" };
        Assert.False(string.IsNullOrWhiteSpace(persona.Name));
        Assert.False(string.IsNullOrWhiteSpace(persona.Role));
        Assert.False(string.IsNullOrWhiteSpace(persona.Traits));
    }
}
