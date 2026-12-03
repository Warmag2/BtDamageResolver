using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Faemiyah.BtDamageResolver.Api;

namespace Faemiyah.BtDamageResolver.Actors.Logic.ExpressionSolver;

/// <summary>
/// A mathematical expression.
/// </summary>
public class Expression
{
    private static readonly HashSet<char> _tokenChars = [.. Enum.GetValues<Token>().Select(x => (char)x)];
    private static readonly string[] _functionNames = Enum.GetNames<ExpressionFunction>();
    private readonly List<Expression> _expressions;
    private readonly ExpressionFunction _outerFunction;
    private readonly IResolverRandom _random;
    private readonly List<Token> _tokens;
    private readonly decimal? _value;

    /// <summary>
    /// Initializes a new instance of the <see cref="Expression"/> class.
    /// </summary>
    /// <param name="random">The random number generator.</param>
    /// <param name="input">The input text to generate from.</param>
    /// <param name="functionType">The function type to apply.</param>
    /// <exception cref="FormatException">Thrown when the input is not a well-formed expression.</exception>
    public Expression(IResolverRandom random, string input, ExpressionFunction functionType = ExpressionFunction.None)
    {
        _outerFunction = functionType;
        _random = random;
        _expressions = [];
        _tokens = [];
        Construct(input);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Expression"/> class.
    /// </summary>
    /// <param name="input">The input text to generate from.</param>
    public Expression(decimal input)
    {
        _outerFunction = ExpressionFunction.None;
        _value = input;
    }

    /// <summary>
    /// Is the given character a token.
    /// </summary>
    /// <param name="input">The character to test.</param>
    /// <returns><b>True</b> if the character is a token, <b>false</b> otherwise.</returns>
    public static bool IsToken(char input)
    {
        return _tokenChars.Contains(input);
    }

    /// <summary>
    /// Parses the expression.
    /// </summary>
    /// <returns>The decimal result of the expression.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when unrecognized tokens are encountered.</exception>
    public decimal Parse()
    {
        // Nothing to parse, finished here
        if (_value.HasValue)
        {
            return ExecuteFunction(_value.Value, _outerFunction);
        }

        while (_tokens.Count > 0)
        {
            var restart = false;

            foreach (var token in new[] { Token.Dice, Token.Exponent, Token.Divide, Token.Multiply })
            {
                for (var ii = 0; ii < _tokens.Count; ii++)
                {
                    if (_tokens[ii] == token)
                    {
                        // All tokens which have a specific order.
                        CollapseOneStage(ii);
                        restart = true;
                        break;
                    }
                }

                if (restart)
                {
                    break;
                }
            }

            if (restart)
            {
                continue;
            }

            // Rest of tokens, which are the same value in ordering.
            CollapseOneStage(0);
        }

        return ExecuteFunction(_expressions[0].Parse(), _outerFunction);
    }

    private static (string Expression, string Remaining) ExtractSubExpression(string input)
    {
        if (input[0] != '(')
        {
            throw new FormatException($"Invalid subexpression '{input}', no opening parenthesis available.");
        }

        string subExpression = null;
        string remaining = null;

        var depth = 1;
        for (var ii = 1; ii < input.Length; ii++)
        {
            if (input[ii] == '(')
            {
                depth++;
            }

            if (input[ii] == ')')
            {
                depth--;
            }

            if (depth == 0)
            {
                subExpression = input[1..ii];
                remaining = input[(ii + 1)..];
                break;
            }
        }

        if (subExpression == null)
        {
            throw new FormatException($"Invalid subexpression '{input}', no closing parenthesis available.");
        }

        return (subExpression, remaining);
    }

    private static (string SubExpression, ExpressionFunction FunctionType, string Remaining) ExtractFunctionType(string input, string originalInput)
    {
        var functionName = Array.Find(_functionNames, n => input.StartsWith(n + "(", StringComparison.Ordinal));

        if (functionName == null)
        {
            var identifier = new string(input.TakeWhile(c => char.IsLetterOrDigit(c) || c is '$' or '_').ToArray());
            throw new FormatException($"Unknown identifier '{identifier}' in expression '{originalInput}'.");
        }

        var (subExpression, remaining) = ExtractSubExpression(input[functionName.Length..]);

        return (subExpression, Enum.Parse<ExpressionFunction>(functionName), remaining);
    }

    private static Expression ParseNumber(string text, string originalInput)
    {
        if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
        {
            throw new FormatException($"Invalid number '{text}' in expression '{originalInput}'.");
        }

        return new Expression(value);
    }

    private static decimal ExecuteFunction(decimal input, ExpressionFunction functionType)
    {
        return functionType switch
        {
            ExpressionFunction.None => input,
            ExpressionFunction.Round => Math.Round(input, MidpointRounding.AwayFromZero),
            ExpressionFunction.Ceil => Math.Ceiling(input),
            ExpressionFunction.Floor => Math.Floor(input),
            _ => throw new ArgumentOutOfRangeException(nameof(functionType), functionType, null),
        };
    }

    private void CollapseOneStage(int position)
    {
        var value = 0m;

        switch (_tokens[position])
        {
            case Token.Dice:
                var numDice = decimal.ToInt32(_expressions[position].Parse());
                var diceSize = decimal.ToInt32(_expressions[position + 1].Parse());

                for (var diceIndex = 0; diceIndex < numDice; diceIndex++)
                {
                    value += _random.DX(diceSize);
                }

                break;
            case Token.Exponent:
                value = (decimal)Math.Pow(decimal.ToDouble(_expressions[position].Parse()), decimal.ToDouble(_expressions[position + 1].Parse()));
                break;
            case Token.Divide:
                value = _expressions[position].Parse() / _expressions[position + 1].Parse();
                break;
            case Token.Multiply:
                value = _expressions[position].Parse() * _expressions[position + 1].Parse();
                break;
            case Token.Plus:
                value = _expressions[position].Parse() + _expressions[position + 1].Parse();
                break;
            case Token.Minus:
                value = _expressions[position].Parse() - _expressions[position + 1].Parse();
                break;
            default:
                throw new ArgumentOutOfRangeException(_tokens[position].ToString());
        }

        _expressions[position] = new Expression(value);
        _expressions.RemoveAt(position + 1);
        _tokens.RemoveAt(position);
    }

    private void Construct(string input)
    {
        var originalInput = input;

        if (string.IsNullOrWhiteSpace(input))
        {
            throw new FormatException("Empty expression or subexpression.");
        }

        // If we start with a sign, put 0 before it so that it can be resolved as a binary operation
        if (Expression.IsToken(input[0]))
        {
            if ((Token)input[0] is not (Token.Minus or Token.Plus))
            {
                throw new FormatException($"Expression '{originalInput}' cannot start with operator '{input[0]}'. Dice rolls need an explicit count, e.g. 1d6.");
            }

            _expressions.Add(new Expression(0m));
            _tokens.Add((Token)input[0]);
            input = input[1..];
        }

        while (input.Length > 0)
        {
            var nothingFound = true;

            for (var ii = 0; ii < input.Length; ii++)
            {
                if (Expression.IsToken(input[ii]))
                {
                    _tokens.Add((Token)input[ii]);

                    if (ii != 0)
                    {
                        _expressions.Add(ParseNumber(input[..ii], originalInput));
                    }

                    input = input[(ii + 1)..];
                    nothingFound = false;
                    break;
                }

                if (input[ii] == '(')
                {
                    var (expression, remaining) = ExtractSubExpression(input);
                    _expressions.Add(new Expression(_random, expression));
                    input = remaining;
                    nothingFound = false;
                    break;
                }

                if (char.IsLetter(input[ii]))
                {
                    var (expression, functionType, remaining) = ExtractFunctionType(input, originalInput);
                    _expressions.Add(new Expression(_random, expression, functionType));
                    input = remaining;
                    nothingFound = false;
                    break;
                }
            }

            if (nothingFound)
            {
                _expressions.Add(ParseNumber(input, originalInput));
                input = string.Empty;
            }
        }

        // Every operator must sit between two operands, otherwise collapsing would run off the operand list
        if (_tokens.Count != _expressions.Count - 1)
        {
            throw new FormatException($"Malformed expression '{originalInput}'. Operators and operands do not alternate.");
        }
    }
}