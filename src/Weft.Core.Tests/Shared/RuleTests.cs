using Weft.Contracts;
using Weft.Utilities;

namespace Weft.Core.Tests.Shared;

public class RuleTests
{
    private const string Message = "Something is wrong. Fix it and try again.";

    [Test]
    public async Task Require_throws_a_rule_violation_when_the_condition_fails()
    {
        var thrown = Assert.Throws<RuleViolationException>(() => Rule.Require(false, Message));

        await Assert.That(thrown.Message).IsEqualTo(Message);
        Rule.Require(true, Message);
    }

    [Test]
    public async Task Allowed_throws_not_allowed_when_the_condition_fails()
    {
        var thrown = Assert.Throws<NotAllowedException>(() => Rule.Allowed(false, Message));

        await Assert.That(thrown.Message).IsEqualTo(Message);
        Rule.Allowed(true, Message);
    }

    [Test]
    public async Task NoConflict_throws_a_conflict_when_there_is_one()
    {
        var thrown = Assert.Throws<ConflictException>(() => Rule.NoConflict(true, Message));

        await Assert.That(thrown.Message).IsEqualTo(Message);
        Rule.NoConflict(false, Message);
    }

    [Test]
    public async Task Found_throws_not_found_when_the_condition_fails()
    {
        var thrown = Assert.Throws<NotFoundException>(() => Rule.Found(false, Message));

        await Assert.That(thrown.Message).IsEqualTo(Message);
        Rule.Found(true, Message);
    }

    [Test]
    public async Task Violation_is_a_rule_violation_with_the_message()
    {
        await Assert.That(Rule.Violation(Message).Message).IsEqualTo(Message);
    }

    [Test]
    public async Task OrNotFound_passes_a_value_through_and_throws_for_none()
    {
        string? text = "soup";
        int? number = 3;

        await Assert.That(text.OrNotFound(Message)).IsEqualTo("soup");
        await Assert.That(number.OrNotFound(Message)).IsEqualTo(3);
        await Assert.That(Assert.Throws<NotFoundException>(() => ((string?)null).OrNotFound(Message)).Message).IsEqualTo(Message);
        await Assert.That(Assert.Throws<NotFoundException>(() => ((int?)null).OrNotFound(Message)).Message).IsEqualTo(Message);
    }

    [Test]
    public async Task OrRuleViolation_passes_a_value_through_and_throws_for_none()
    {
        string? text = "soup";
        int? number = 3;

        await Assert.That(text.OrRuleViolation(Message)).IsEqualTo("soup");
        await Assert.That(number.OrRuleViolation(Message)).IsEqualTo(3);
        await Assert.That(Assert.Throws<RuleViolationException>(() => ((string?)null).OrRuleViolation(Message)).Message).IsEqualTo(Message);
        await Assert.That(Assert.Throws<RuleViolationException>(() => ((int?)null).OrRuleViolation(Message)).Message).IsEqualTo(Message);
    }
}
