using System.Globalization;
using System.Text;

namespace Fractals.Core.Formulas;

/// <summary>Turns the text of a formula into a tree, or finds the first thing that is wrong with it.</summary>
/// <remarks>
/// The text can come from a stranger, by a link. Nothing of it is passed on but numbers and the few known words, and the limits keep both the
/// reader and the graphics card from having too much to do.
/// <code>
/// sum      = product { ("+" | "-") product }
/// product  = signed { ("*" | "/") signed | power }     without a sign, but never before a number
/// signed   = "-" signed | power                         but no "+", because in "c* + z" something is missing
/// power    = single [ "^" signed ]                     so -z^2 is -(z^2), and 2^3^z is 2^(3^z)
/// single   = number | letter | function "(" sum ")" | "(" sum ")"
/// </code>
/// </remarks>
internal sealed class FormulaReader
{
    private static readonly Dictionary<string, Term> s_letters = new()
    {
        ["z"] = new LetterTerm(Letter.Z), ["c"] = new LetterTerm(Letter.C), ["a"] = new LetterTerm(Letter.A), ["b"] = new LetterTerm(Letter.B),
        ["i"] = new ConstantTerm(Constant.I), ["pi"] = new ConstantTerm(Constant.Pi), ["e"] = new ConstantTerm(Constant.E),
    };

    private static readonly Dictionary<string, Function> s_functions = new(
        Enum.GetValues<Function>().Select(function => KeyValuePair.Create(Formula.NameOf(function), function)).Append(new("ln", Function.Log)));

    // The longest ones first: "abs" is not a and b and an s.
    private static readonly string[] s_words = [.. s_functions.Keys.Concat(s_letters.Keys).OrderByDescending(word => word.Length)];

    private readonly string _text;
    private readonly int[] _places; // for every character the place where it stands in the text of the visitor
    private int _next;
    private Token _token; // the one that is looked at
    private Token? _last; // the one before it
    private int _operations;
    private int _brackets;

    private FormulaReader(string text, int[] places) => (_text, _places) = (text, places);

    private enum TokenKind { Number, Letter, Function, Sign, End }

    /// <summary>Reads a formula as somebody has typed it.</summary>
    public static Reading Read(string typed)
    {
        (string text, int[] places) = Clean(typed);
        if (string.IsNullOrWhiteSpace(text))
        {
            return new Reading(null, new Mistake(MistakeKind.Empty, 0, 0, ""));
        }

        if (text.Length > Formula.LongestText)
        {
            return new Reading(null, new Mistake(MistakeKind.TooLong, places[Formula.LongestText], typed.Length - places[Formula.LongestText], ""));
        }

        try
        {
            return new Reading(new Formula(text.Trim(), new FormulaReader(text, places).ReadAll()), null);
        }
        catch (MistakeException found)
        {
            return new Reading(null, found.Mistake);
        }
    }

    /// <summary>
    /// The same with nothing but the characters that a link may have. Phones begin with a capital letter, and copied texts have signs for typesetting.
    /// </summary>
    private static (string Text, int[] Places) Clean(string typed)
    {
        const string Raised = "⁰¹²³⁴⁵⁶⁷⁸⁹";
        StringBuilder text = new();
        List<int> places = [];
        bool isRaised = false;
        for (int i = 0; i < typed.Length; i++)
        {
            int digit = Raised.IndexOf(typed[i]);
            string plain = typed[i] switch
            {
                _ when digit >= 0 => isRaised ? $"{digit}" : $"^{digit}",
                '·' or '⋅' or '∙' or '×' => "*",
                '÷' or '∕' or '⁄' => "/",
                '−' or '–' or '\u2010' or '\u2011' => "-",
                'π' => "pi",
                var sign when char.IsWhiteSpace(sign) => " ",
                var sign => char.IsAsciiLetterUpper(sign) ? $"{char.ToLowerInvariant(sign)}" : $"{sign}",
            };
            isRaised = digit >= 0;
            text.Append(plain);
            places.AddRange(Enumerable.Repeat(i, plain.Length));
        }

        return (text.ToString(), [.. places]);
    }

    private Term ReadAll()
    {
        Step();
        Term term = Sum();
        return _token.Kind == TokenKind.End ? term
            : _token.Is(')') ? throw Wrong(MistakeKind.NotOpened, _token)
            : throw Wrong(MistakeKind.NoSignBefore, _token);
    }

    private Term Sum()
    {
        Term sum = Product();
        while (_token.Is('+') || _token.Is('-'))
        {
            Operation operation = _token.Is('+') ? Operation.Plus : Operation.Minus;
            Count(_token);
            Step();
            sum = new PairTerm(operation, sum, Product());
        }

        return sum;
    }

    private Term Product()
    {
        Term product = Signed();
        while (true)
        {
            Operation operation = _token.Is('/') ? Operation.DividedBy : Operation.Times;
            bool hasSign = _token.Is('*') || _token.Is('/');
            if (!hasSign && !(_token.Kind is TokenKind.Letter or TokenKind.Function || _token.Is('(')))
            {
                return product;
            }

            Count(_token);
            if (hasSign)
            {
                Step();
            }

            product = new PairTerm(operation, product, hasSign ? Signed() : Power());
        }
    }

    private Term Signed()
    {
        if (_token.Is('-'))
        {
            Count(_token);
            Step();
            return new NegativeTerm(Signed());
        }

        return Power();
    }

    private Term Power()
    {
        Term power = Single();
        if (!_token.Is('^'))
        {
            return power;
        }

        Count(_token);
        Step();
        return new PairTerm(Operation.Power, power, Signed());
    }

    private Term Single()
    {
        Token token = _token;
        switch (token.Kind)
        {
            case TokenKind.Number:
                Step();
                return new NumberTerm(token.Value);
            case TokenKind.Letter:
                Step();
                return s_letters[token.Word];
            case TokenKind.Function:
                Count(token);
                Step();
                return _token.Is('(') ? new CallTerm(s_functions[token.Word], InBrackets()) : throw Wrong(MistakeKind.NoBracketAfterFunction, token);
            case TokenKind.Sign when token.Is('('):
                return InBrackets();
            default:
                throw _last switch
                {
                    null => Wrong(token.Is(')') ? MistakeKind.NotOpened : MistakeKind.NothingBefore, token),
                    { } last when last.Is('(') && token.Is(')') => WrongFrom(last, token),
                    { } last => new MistakeException(new Mistake(MistakeKind.NothingAfter, PlaceOf(last.Place) + LengthOf(last.Place, last), 0, last.Word)),
                };
        }
    }

    private Term InBrackets()
    {
        Token open = _token;
        if (++_brackets > Formula.MostBrackets)
        {
            throw Wrong(MistakeKind.TooManyBrackets, open);
        }

        Step();
        Term term = Sum();
        if (!_token.Is(')'))
        {
            throw _token.Kind == TokenKind.End ? Wrong(MistakeKind.NotClosed, open) : Wrong(MistakeKind.NoSignBefore, _token);
        }

        _brackets--;
        Step();
        return term;
    }

    private void Count(Token token)
    {
        if (++_operations > Formula.MostOperations)
        {
            throw Wrong(MistakeKind.TooManyOperations, token);
        }
    }

    // ---------------------------------------------------------------- from characters to words

    private void Step()
    {
        _last = _token.Word is null ? null : _token;
        while (_next < _text.Length && _text[_next] == ' ')
        {
            _next++;
        }

        int place = _next;
        if (place == _text.Length)
        {
            _token = new Token(TokenKind.End, place, "");
            return;
        }

        char sign = _text[place];
        _token = char.IsAsciiLetter(sign) ? Word(place)
            : char.IsAsciiDigit(sign) || sign is '.' or ',' ? Number(place)
            : "+-*/^()".Contains(sign) ? new Token(TokenKind.Sign, place, $"{sign}")
            : throw Wrong(MistakeKind.UnknownSign, new Token(TokenKind.Sign, place, Whole(place)));
        _next = place + _token.Word.Length;
    }

    // Many pictures that a phone offers as signs consist of two characters. Half of one cannot be shown.
    private string Whole(int place) => char.IsSurrogatePair(_text, place) ? _text.Substring(place, 2) : $"{_text[place]}";

    private Token Word(int place)
    {
        int end = place;
        while (end < _text.Length && char.IsAsciiLetter(_text[end]))
        {
            end++;
        }

        // "cz" and "2pi" need no sign, so several words can follow each other. But something has to become of the rest, too: "absin" is not
        // "abs" and "in", but a, b and "sin".
        var words = new string?[end - place + 1];
        words[^1] = "";
        for (int i = end - 1; i >= place; i--)
        {
            words[i - place] = Array.Find(s_words, word =>
                word.Length <= end - i && words[i + word.Length - place] is not null && string.CompareOrdinal(_text, i, word, 0, word.Length) == 0);
        }

        return words[0] is { } known
            ? new Token(s_functions.ContainsKey(known) ? TokenKind.Function : TokenKind.Letter, place, known)
            : throw Wrong(MistakeKind.UnknownWord, new Token(TokenKind.Letter, place, _text[place..end]));
    }

    private Token Number(int place)
    {
        int end = place;
        while (end < _text.Length && (char.IsAsciiDigit(_text[end]) || _text[end] is '.' or ','))
        {
            end++;
        }

        string word = _text[place..end];
        Token token = new(TokenKind.Number, place, word);
        if (word.Count(sign => !char.IsAsciiDigit(sign)) > 1 || word.Length == 1 && !char.IsAsciiDigit(word[0]))
        {
            throw Wrong(MistakeKind.NoNumber, token);
        }

        double value = double.Parse(word.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
        return value <= Formula.LargestNumber ? token with { Value = value } : throw Wrong(MistakeKind.NumberTooLarge, token);
    }

    // ---------------------------------------------------------------- what is wrong

    private int PlaceOf(int index) => index < _places.Length ? _places[index] : _places[^1] + 1;

    private MistakeException Wrong(MistakeKind kind, Token token) => new(new Mistake(kind, PlaceOf(token.Place), LengthOf(token.Place, token), token.Word));

    private MistakeException WrongFrom(Token first, Token last) =>
        new(new Mistake(MistakeKind.NothingBetween, PlaceOf(first.Place), LengthOf(first.Place, last), "()"));

    private int LengthOf(int place, Token last) => PlaceOf(last.Place + last.Word.Length - 1) + 1 - PlaceOf(place);

    private readonly record struct Token(TokenKind Kind, int Place, string Word, double Value = 0)
    {
        public bool Is(char sign) => Kind == TokenKind.Sign && Word[0] == sign;
    }

    /// <summary>Leads from any depth back to the beginning. Nobody outside of the reader sees it.</summary>
    private sealed class MistakeException(Mistake mistake) : Exception
    {
        public Mistake Mistake { get; } = mistake;
    }
}
