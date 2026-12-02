using MindAttic.Relay.Contracts;
using NUnit.Framework;

namespace MindAttic.Relay.Tests;

public class SubjectsTests
{
    [Test]
    public void Builds_an_event_subject_with_and_without_a_key()
    {
        Assert.That(Subjects.Event("prose", "book", "published"), Is.EqualTo("prose.book.published"));
        Assert.That(Subjects.Event("prose", "book", "published", "my-book-2"), Is.EqualTo("prose.book.published.my-book-2"));
    }

    [Test]
    public void Builds_a_command_subject()
    {
        Assert.That(Subjects.Command("orch", "open-ticket"), Is.EqualTo("orch.cmd.open-ticket"));
    }

    [TestCase("out")]
    [TestCase("in")]
    [TestCase("ctl")]
    public void Builds_a_terminal_subject(string channel)
    {
        Assert.That(Subjects.Terminal("d7f3", "s42", channel), Is.EqualTo($"term.d7f3.s42.{channel}"));
    }

    [TestCase("")]
    [TestCase("Prose")]
    [TestCase("pro se")]
    [TestCase("prose.book")]
    [TestCase("*")]
    [TestCase(">")]
    [TestCase("-prose")]
    [TestCase("prose-")]
    [TestCase("pro--se")]
    [TestCase("pro_se")]
    public void Rejects_a_bad_token(string token)
    {
        Assert.That(Subjects.IsValidToken(token), Is.False);
        Assert.Throws<ArgumentException>(() => Subjects.Event(token, "book", "published"));
        Assert.Throws<ArgumentException>(() => Subjects.Command("orch", token));
        Assert.Throws<ArgumentException>(() => Subjects.Terminal(token, "s42", "out"));
    }

    [Test]
    public void Rejects_an_email_as_a_key()
    {
        var ex = Assert.Throws<ArgumentException>(() => Subjects.Event("tix", "member", "joined", "ryan@example"));
        Assert.That(ex!.Message, Does.Contain("email"));
        Assert.That(ex.ParamName, Is.EqualTo("key"));
    }

    [TestCase("tix.member.joined.ryan@example.com")]
    [TestCase("tix.member.ryan@example.com")]
    [TestCase("orch.cmd.someone@example")]
    public void Rejects_a_subject_carrying_an_email(string subject)
    {
        Assert.That(Subjects.IsValid(subject), Is.False);
        var ex = Assert.Throws<ArgumentException>(() => Subjects.Validate(subject));
        Assert.That(ex!.Message, Does.Contain("email"));
    }

    [Test]
    public void Reserved_tokens_are_kept_for_their_own_schemes()
    {
        Assert.Throws<ArgumentException>(() => Subjects.Event("orch", "cmd", "open-ticket"));
        Assert.Throws<ArgumentException>(() => Subjects.Event("term", "d7f3", "s42", "out"));
        Assert.Throws<ArgumentException>(() => Subjects.Command("term", "resize"));
        Assert.Throws<ArgumentException>(() => Subjects.Terminal("d7f3", "s42", "err"));
    }

    [TestCase("prose.book.published")]
    [TestCase("prose.book.published.my-book")]
    [TestCase("tix.ticket.changed.m-rly-t50")]
    [TestCase("orch.cmd.open-ticket")]
    [TestCase("tix.cmd.claim")]
    [TestCase("term.d7f3.s42.out")]
    [TestCase("term.d7f3.s42.in")]
    [TestCase("term.d7f3.s42.ctl")]
    public void Accepts_well_formed_subjects(string subject)
    {
        Assert.That(Subjects.IsValid(subject), Is.True);
        Assert.DoesNotThrow(() => Subjects.Validate(subject));
    }

    [TestCase("")]
    [TestCase("prose")]
    [TestCase("prose.book")]
    [TestCase("prose.book.published.my-book.extra")]
    [TestCase("prose..published")]
    [TestCase("prose.book.published.")]
    [TestCase("Prose.book.published")]
    [TestCase("prose.book.>")]
    [TestCase("prose.*.published")]
    [TestCase("orch.cmd")]
    [TestCase("orch.cmd.open-ticket.now")]
    [TestCase("term.d7f3.s42")]
    [TestCase("term.d7f3.s42.err")]
    [TestCase("term.d7f3.s42.out.more")]
    public void Rejects_malformed_subjects(string subject)
    {
        Assert.That(Subjects.IsValid(subject), Is.False);
        Assert.Throws<ArgumentException>(() => Subjects.Validate(subject));
    }

    [Test]
    public void Everything_the_builders_make_validates()
    {
        Assert.That(Subjects.IsValid(Subjects.Event("kdp", "upload", "finished", "b-12")), Is.True);
        Assert.That(Subjects.IsValid(Subjects.Command("launcher", "show")), Is.True);
        Assert.That(Subjects.IsValid(Subjects.Terminal("pc-1", "s1", Subjects.TerminalControl)), Is.True);
    }
}
