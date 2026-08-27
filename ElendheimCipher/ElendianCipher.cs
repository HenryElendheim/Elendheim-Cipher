using System.Text;
using System.Text.RegularExpressions;

namespace ElendheimCipher;

/// <summary>One entry in the rule book: what triggers it and what it becomes.</summary>
public sealed record Rule(string Trigger, string Symbol, string Why);

/// <summary>A named batch of rules, listed in the order the cipher applies them.</summary>
public sealed record RuleGroup(string Title, string Note, IReadOnlyList<Rule> Rules)
{
    /// <summary>The rules in this group that need a word of explanation.</summary>
    public IReadOnlyList<string> Whys { get; } = Rules
        .Where(r => !string.IsNullOrEmpty(r.Why))
        .Select(r => $"{r.Trigger}  ·  {r.Why}")
        .ToList();
}

public static class ElendianCipher
{
    private const string EnglishLetters = "abcdefghijklmnopqrstuvwxyz";
    private const string HangulLower = "ㄱㄲㄴㄷㄹㅁㅂㅃㅄㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎㅏㅐㅑㅒㅓㅔㅕ";
    private const string HangulUpper = "ㅖㅗㅘㅙㅚㅝㅞㅟㅢㅣㅛㅥㅦㅧㅨㅩㅪㅫㅬㅭㅮㅯㅰㅱㅲㅳ";

    private static readonly IReadOnlyDictionary<char, char> Alphabet = BuildAlphabet();

    private static readonly Dictionary<char, char> ReverseAlphabet =
        Alphabet.ToDictionary(kv => kv.Value, kv => kv.Key);

    // JS \b and \w are ASCII-only, .NET's are unicode-aware. ECMAScript mode
    // keeps the word-boundary rules identical once hangul is in the string.
    private const RegexOptions Js = RegexOptions.ECMAScript;
    private const RegexOptions JsI = RegexOptions.ECMAScript | RegexOptions.IgnoreCase;
    private const RegexOptions I = RegexOptions.IgnoreCase;

    private enum Group { Words, Pairs, Position, Punctuation, Repeats, Numbers }

    /// <param name="Pattern">What the encoder searches for.</param>
    /// <param name="Source">The plain letters the symbol stands for, for decoding
    /// back. Empty means the rule is one-way.</param>
    /// <param name="Trigger">How the rule reads in the rule book.</param>
    private sealed record Step(string Pattern, string Source, string Symbol, RegexOptions Options,
                               string Trigger, string Why, Group Group);

    private static readonly (char Digit, char Greek)[] GreekDigits =
    {
        ('0', 'α'), ('1', 'β'), ('2', 'γ'), ('3', 'δ'), ('4', 'ε'),
        ('5', 'ζ'), ('6', 'η'), ('7', 'θ'), ('8', 'ι'), ('9', 'κ')
    };

    /// <summary>
    /// The order of this list IS the cipher -> an earlier step consumes letters a
    /// later one would otherwise have claimed.
    /// </summary>
    private static readonly Step[] Pipeline =
    {
        new(@"\bI\b", "I", "$", Js, "I",
            "the word \"I\" on its own, capital only", Group.Words),
        new(@"\byes\b", "yes", "人", JsI, "yes",
            "the whole word, any casing", Group.Words),
        new(@"\bno\b", "no", "天", JsI, "no",
            "the whole word, any casing", Group.Words),

        new("['`´‘’ʼ′]", "", "%", RegexOptions.None, "'  `  ´  ‘  ’",
            "one-way: the symbol doesn't record which kind of apostrophe it was", Group.Punctuation),

        new(@"\byou\b", "you", "@", JsI, "you",
            "has to run before the pair rules, or \"ou\" would eat it first", Group.Words),

        new("ya", "ya", "@\"", I, "ya",
            "runs straight after \"you\" so \"you\" survives intact", Group.Pairs),
        new("ea", "ea", "几", I, "ea", "", Group.Pairs),
        new("ie", "ie", "只", I, "ie", "", Group.Pairs),
        new("ee", "ee", "可", I, "ee", "", Group.Pairs),

        new("rge", "rge", "¥", I, "rge",
            "three-letter clusters go first, before their own pairs can split them", Group.Pairs),
        new("ght", "ght", "个", I, "ght", "", Group.Pairs),
        new("ing", "ing", "=", I, "ing",
            "claimed before \"ng\", otherwise every \"ing\" would come out as i + <", Group.Pairs),
        new("th", "th", "£", I, "th", "", Group.Pairs),
        new("wh", "wh", "§", I, "wh", "", Group.Pairs),
        new("ch", "ch", "&", I, "ch", "", Group.Pairs),
        new("mb", "mb", "•", I, "mb", "", Group.Pairs),
        new("ng", "ng", "<", I, "ng", "", Group.Pairs),
        new("sh", "sh", "#", I, "sh", "", Group.Pairs),
        new("gh", "gh", "»", I, "gh", "", Group.Pairs),
        new("bt", "bt", "₩", I, "bt", "", Group.Pairs),
        new("ou", "ou", "«", I, "ou", "", Group.Pairs),
        new("le", "le", "≈", I, "le", "", Group.Pairs),

        new(@"s\b", "s", "三", JsI, "s ending a word",
            "runs before the final-e rule, or a trailing \"e\" would block it", Group.Position),
        new(@"e\b", "e", "₽", JsI, "e ending a word", "", Group.Position)
    };

    // Longest symbol first, so @" is claimed before the bare @
    private static readonly Step[] Decoder = Pipeline
        .Where(s => s.Source.Length > 0)
        .OrderByDescending(s => s.Symbol.Length)
        .ToArray();

    private static readonly Rule[] RepeatRules =
    {
        new("any doubled letter", "全",
            "the letter is written once and 全 marks the repeat -> LL becomes L全")
    };

    /// <summary>Every rule the encoder applies, in the order it applies them.</summary>
    public static readonly IReadOnlyList<RuleGroup> RuleBook = BuildRuleBook();

    /// <summary>The plain letter-for-letter swaps, both cases.</summary>
    public static readonly IReadOnlyList<RuleGroup> AlphabetBook = BuildAlphabetBook();

    public static string EnglishToElendian(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        var processed = text;

        foreach (var (digit, greek) in GreekDigits)
            processed = processed.Replace(digit, greek);

        foreach (var step in Pipeline)
            processed = Regex.Replace(processed, step.Pattern, Literal(step.Symbol), step.Options);

        var result = new StringBuilder();
        for (var i = 0; i < processed.Length; i++)
        {
            var c = processed[i];
            var next = i + 1 < processed.Length ? processed[i + 1] : '\0';

            if (!IsAsciiLetter(c))
            {
                result.Append(c);
                continue;
            }

            result.Append(Eld(c));

            // Duplication letter.. it basically copies the letter behind it
            if (next != '\0' && char.ToLowerInvariant(c) == char.ToLowerInvariant(next))
            {
                result.Append('全');
                i++;
            }
        }

        return result.ToString();
    }

    public static string ElendianToEnglish(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        var processed = text;

        foreach (var (digit, greek) in GreekDigits)
            processed = processed.Replace(greek, digit);

        // Each symbol expands back into the elendian letters it stood for, which
        // the letter pass below then turns back into english
        foreach (var step in Decoder)
            processed = processed.Replace(step.Symbol, Eld(step.Source));

        var result = new StringBuilder();
        foreach (var c in processed)
        {
            if (c == '全' && result.Length > 0) result.Append(result[^1]);
            else if (ReverseAlphabet.TryGetValue(c, out var english)) result.Append(english);
            else result.Append(c);
        }

        return result.ToString();
    }

    private static Dictionary<char, char> BuildAlphabet()
    {
        if (HangulLower.Length != EnglishLetters.Length || HangulUpper.Length != EnglishLetters.Length)
            throw new InvalidOperationException("Every english letter needs exactly one elendian glyph per case.");

        var map = new Dictionary<char, char>();
        for (var i = 0; i < EnglishLetters.Length; i++)
        {
            map[EnglishLetters[i]] = HangulLower[i];
            map[char.ToUpperInvariant(EnglishLetters[i])] = HangulUpper[i];
        }

        // A glyph used twice would decode to whichever letter happened to win
        var clash = map.GroupBy(kv => kv.Value).FirstOrDefault(g => g.Count() > 1);
        if (clash is not null)
            throw new InvalidOperationException(
                $"Glyph '{clash.Key}' is shared by {string.Join(" and ", clash.Select(kv => kv.Key))}.");

        return map;
    }

    private static List<RuleGroup> BuildRuleBook()
    {
        List<Rule> FromPipeline(Group group) => Pipeline
            .Where(s => s.Group == group)
            .Select(s => new Rule(s.Trigger, s.Symbol, s.Why))
            .ToList();

        return new List<RuleGroup>
        {
            new("Whole words",
                "Checked first, so a word that has its own symbol never gets picked apart.",
                FromPipeline(Group.Words)),

            new("Punctuation", "", FromPipeline(Group.Punctuation)),

            new("Letter pairs and clusters",
                "Longest first. Each one eats its letters before the next rule sees them, which is why the order below is the whole trick.",
                FromPipeline(Group.Pairs)),

            new("Where the letter sits",
                "These only fire at the end of a word.",
                FromPipeline(Group.Position)),

            new("Repeats", "", RepeatRules),

            new("Numbers", "Digits swap for greek letters.",
                GreekDigits.Select(d => new Rule(d.Digit.ToString(), d.Greek.ToString(), "")).ToList())
        };
    }

    private static List<RuleGroup> BuildAlphabetBook()
    {
        RuleGroup Row(string title, Func<char, char> casing) => new(title, "",
            EnglishLetters.Select(casing)
                .Select(c => new Rule(c.ToString(), Eld(c).ToString(), ""))
                .ToList());

        return new List<RuleGroup>
        {
            Row("lowercase", char.ToLowerInvariant),
            Row("uppercase", char.ToUpperInvariant)
        };
    }

    private static char Eld(char english) => Alphabet.TryGetValue(english, out var c) ? c : english;

    private static string Eld(string english) => string.Concat(english.Select(Eld));

    /// <summary>Stops $ in a replacement from being read as a capture reference.</summary>
    private static string Literal(string replacement) => replacement.Replace("$", "$$");

    private static bool IsAsciiLetter(char c) => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z';
}
