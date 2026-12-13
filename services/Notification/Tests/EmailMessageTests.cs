using Notification.Core.Entities;
using Notification.Core.Exceptions;

namespace Notification.Tests;

public sealed class EmailMessageTests
{
    [Fact]
    public void Create_ValidValues_TrimsAddressAndSubject()
    {
        var message = EmailMessage.Create("  ana@example.com ", " Welcome ", "Body text");

        Assert.Equal("ana@example.com", message.To);
        Assert.Equal("Welcome", message.Subject);
        Assert.Equal("Body text", message.Body);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-address")]
    [InlineData("Ana <ana@example.com>")]
    [InlineData("ana@example.com, ivan@example.com")]
    public void Create_InvalidAddress_ReportsTo(string to)
    {
        var exception = Assert.Throws<BusinessRuleViolationException>(
            () => EmailMessage.Create(to, "Subject", "Body"));

        Assert.Equal(["To"], exception.Errors.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Line one\nLine two")]
    [InlineData("Bcc: x@example.com\r\nHi")]
    public void Create_InvalidSubject_ReportsSubject(string subject)
    {
        var exception = Assert.Throws<BusinessRuleViolationException>(
            () => EmailMessage.Create("ana@example.com", subject, "Body"));

        Assert.Equal(["Subject"], exception.Errors.Keys);
    }

    [Fact]
    public void Create_TooLongSubject_ReportsSubject()
    {
        var subject = new string('a', EmailMessage.MaxSubjectLength + 1);

        var exception = Assert.Throws<BusinessRuleViolationException>(
            () => EmailMessage.Create("ana@example.com", subject, "Body"));

        Assert.Contains("200", exception.Errors["Subject"][0]);
    }

    [Fact]
    public void Create_EmptyOrTooLongBody_ReportsBody()
    {
        Assert.Throws<BusinessRuleViolationException>(() => EmailMessage.Create("ana@example.com", "Hi", " "));

        var exception = Assert.Throws<BusinessRuleViolationException>(() => EmailMessage.Create(
            "ana@example.com",
            "Hi",
            new string('a', EmailMessage.MaxBodyLength + 1)));

        Assert.Equal(["Body"], exception.Errors.Keys);
    }

    [Fact]
    public void Create_SeveralBrokenRules_ReportsAllFields()
    {
        var exception = Assert.Throws<BusinessRuleViolationException>(() => EmailMessage.Create("x", "", ""));

        Assert.Equal(["Body", "Subject", "To"], exception.Errors.Keys.Order());
    }
}
