using System.Text.RegularExpressions;

namespace MindAttic.Relay.Contracts;

/// <summary>
/// Builds and validates Relay subjects (design section 4):
/// <c>&lt;app&gt;.&lt;noun&gt;.&lt;event&gt;[.&lt;key&gt;]</c> for events, <c>&lt;app&gt;.cmd.&lt;verb&gt;</c> for commands and
/// <c>term.&lt;device&gt;.&lt;session&gt;.&lt;channel&gt;</c> for terminal byte streams.
/// Tokens are lowercase letters and digits with <c>-</c> inside; subjects never carry personal data such as email
/// addresses, because they show up in logs and monitoring.
/// </summary>
public static partial class Subjects
{
    /// <summary>The noun that marks a command subject.</summary>
    public const string CommandNoun = "cmd";

    /// <summary>The first token of every terminal subject.</summary>
    public const string TerminalPrefix = "term";

    /// <summary>Terminal output frames.</summary>
    public const string TerminalOut = "out";

    /// <summary>Terminal input.</summary>
    public const string TerminalIn = "in";

    /// <summary>Terminal control (resize, replay requests and the like).</summary>
    public const string TerminalControl = "ctl";

    private static readonly string[] TerminalChannels = [TerminalOut, TerminalIn, TerminalControl];

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex TokenPattern();

    [GeneratedRegex(@"[^\s@]+@[^\s@]+\.[^\s@]+")]
    private static partial Regex EmailPattern();

    /// <summary>An event subject: <c>&lt;app&gt;.&lt;noun&gt;.&lt;event&gt;[.&lt;key&gt;]</c>, e.g. <c>prose.book.published.my-book</c>.</summary>
    public static string Event(string app, string noun, string @event, string? key = null)
    {
        RequireApp(app, nameof(app));
        RequireToken(noun, nameof(noun));
        if (noun == CommandNoun)
        {
            throw new ArgumentException($"'{CommandNoun}' is reserved for command subjects; use Command.", nameof(noun));
        }

        RequireToken(@event, nameof(@event));
        if (key is null)
        {
            return $"{app}.{noun}.{@event}";
        }

        RequireToken(key, nameof(key));
        return $"{app}.{noun}.{@event}.{key}";
    }

    /// <summary>A command subject: <c>&lt;app&gt;.cmd.&lt;verb&gt;</c>, e.g. <c>orch.cmd.open-ticket</c>.</summary>
    public static string Command(string app, string verb)
    {
        RequireApp(app, nameof(app));
        RequireToken(verb, nameof(verb));
        return $"{app}.{CommandNoun}.{verb}";
    }

    /// <summary>A terminal subject: <c>term.&lt;device&gt;.&lt;session&gt;.&lt;channel&gt;</c>, e.g. <c>term.d7f3.s42.out</c>.</summary>
    public static string Terminal(string device, string session, string channel)
    {
        RequireToken(device, nameof(device));
        RequireToken(session, nameof(session));
        RequireChannel(channel, nameof(channel));
        return $"{TerminalPrefix}.{device}.{session}.{channel}";
    }

    /// <summary>True when <paramref name="token"/> is one valid subject token.</summary>
    public static bool IsValidToken(string? token) => TokenError(token) is null;

    /// <summary>True when <paramref name="subject"/> is a well-formed event, command or terminal subject.</summary>
    public static bool IsValid(string? subject) => SubjectError(subject) is null;

    /// <summary>Throws <see cref="ArgumentException"/> unless <paramref name="subject"/> is a well-formed subject.</summary>
    public static void Validate(string? subject)
    {
        var error = SubjectError(subject);
        if (error is not null)
        {
            throw new ArgumentException(error, nameof(subject));
        }
    }

    private static void RequireToken(string? token, string paramName)
    {
        var error = TokenError(token);
        if (error is not null)
        {
            throw new ArgumentException(error, paramName);
        }
    }

    private static void RequireApp(string? app, string paramName)
    {
        RequireToken(app, paramName);
        if (app == TerminalPrefix)
        {
            throw new ArgumentException($"'{TerminalPrefix}' is reserved for terminal subjects; use Terminal.", paramName);
        }
    }

    private static void RequireChannel(string? channel, string paramName)
    {
        RequireToken(channel, paramName);
        if (!TerminalChannels.Contains(channel))
        {
            throw new ArgumentException(
                $"'{channel}' is not a terminal channel; expected one of {string.Join(", ", TerminalChannels)}.", paramName);
        }
    }

    private static string? TokenError(string? token)
    {
        if (string.IsNullOrEmpty(token))
        {
            return "A subject token can't be empty.";
        }

        if (token.Contains('@'))
        {
            return $"'{token}' looks like an email address; subjects must not carry personal data.";
        }

        if (!TokenPattern().IsMatch(token))
        {
            return $"'{token}' is not a valid subject token: use lowercase letters and digits, with '-' inside a token.";
        }

        return null;
    }

    private static string? SubjectError(string? subject)
    {
        if (string.IsNullOrEmpty(subject))
        {
            return "A subject can't be empty.";
        }

        if (EmailPattern().IsMatch(subject))
        {
            return $"'{subject}' contains an email address; subjects must not carry personal data.";
        }

        var tokens = subject.Split('.');
        foreach (var token in tokens)
        {
            var error = TokenError(token);
            if (error is not null)
            {
                return $"'{subject}': {error}";
            }
        }

        if (tokens[0] == TerminalPrefix)
        {
            if (tokens.Length != 4)
            {
                return $"'{subject}' is not a terminal subject: expected term.<device>.<session>.<channel>.";
            }

            return TerminalChannels.Contains(tokens[3])
                ? null
                : $"'{subject}' has no terminal channel; expected one of {string.Join(", ", TerminalChannels)}.";
        }

        if (tokens.Length >= 2 && tokens[1] == CommandNoun)
        {
            return tokens.Length == 3
                ? null
                : $"'{subject}' is not a command subject: expected <app>.cmd.<verb>.";
        }

        return tokens.Length is 3 or 4
            ? null
            : $"'{subject}' is not an event subject: expected <app>.<noun>.<event>[.<key>].";
    }
}
