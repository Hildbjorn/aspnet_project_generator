using Apg.Model;

namespace Apg.Tests;

public class PasswordPolicyTests
{
    [Theory]
    [InlineData("Str0ng!Pass")]
    [InlineData("Aa1!aaaa")]
    public void Strong_passwords_pass(string password) =>
        Assert.Empty(PasswordPolicy.Validate(password));

    [Fact]
    public void Empty_password_fails() =>
        Assert.Contains(PasswordPolicy.Validate(null), e => e.Contains("не задан"));

    [Theory]
    [InlineData("Aa1!aaa", "не короче")]
    [InlineData("Strong!Pass", "цифру")]
    [InlineData("STR0NG!PASS", "строчную")]
    [InlineData("str0ng!pass", "заглавную")]
    [InlineData("Str0ngPass1", "спецсимвол")]
    public void Weak_passwords_report_reason(string password, string reason)
    {
        var errors = PasswordPolicy.Validate(password);

        Assert.NotEmpty(errors);
        Assert.Contains(errors, e => e.Contains(reason));
    }
}
