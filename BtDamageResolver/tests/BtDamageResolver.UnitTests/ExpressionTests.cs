using System;
using AwesomeAssertions;
using Faemiyah.BtDamageResolver.Actors.Logic.ExpressionSolver;
using Faemiyah.BtDamageResolver.Api;
using Moq;
using NUnit.Framework;

namespace Faemiyah.BtDamageResolver.UnitTests;

/// <summary>
/// Tests for math expression solver.
/// </summary>
[TestFixture]
internal class ExpressionTests
{
    private const decimal Epsilon = 0.000000000001m;

    /// <summary>
    /// Test for true token validity.
    /// </summary>
    /// <param name="input">The token to test.</param>
    [Test]
    [TestCase('d')]
    [TestCase('^')]
    [TestCase('/')]
    [TestCase('*')]
    [TestCase('+')]
    [TestCase('-')]
    public void Test_Token_IsAToken_ReturnsTrue(char input)
    {
        // Arrange

        // Act
        var result = Expression.IsToken(input);

        // Assert
        result.Should().BeTrue();
    }

    /// <summary>
    /// Test for false token validity.
    /// </summary>
    /// <param name="input">The token to test.</param>
    [Test]
    [TestCase('C')]
    [TestCase('e')]
    [TestCase('i')]
    [TestCase('l')]
    [TestCase('6')]
    [TestCase('0')]
    public void Test_Token_IsNotAToken_ReturnsFalse(char input)
    {
        // Arrange

        // Act
        var result = Expression.IsToken(input);

        // Assert
        result.Should().BeFalse();
    }

    /// <summary>
    /// Test for expression correctness.
    /// </summary>
    /// <param name="input">The input expression.</param>
    /// <param name="output">The correct result.</param>
    [Test]
    [TestCase("6", "6")]
    [TestCase("6+5", "11")]
    [TestCase("6*5+4", "34")]
    [TestCase("6*4/60", "0.4")]
    [TestCase("4/60*6", "0.4")]
    [TestCase("(9*4)/60", "0.6")]
    [TestCase("Ceil((9*4)/60)", "1")]
    [TestCase("2*Ceil(65/10)", "14")]
    [TestCase("Floor((9*4)/60)", "0")]
    [TestCase("5+7+2^8+3+11", "282")]
    [TestCase("7/2^3*3+11-1", "12.625")]
    [TestCase("7/2^3*3-1+11", "12.625")]
    [TestCase("3-7/2*2/7+1", "3")]
    [TestCase("3^3-2*2*3-4^2", "-1")]
    [TestCase("-2", "-2")]
    [TestCase("+3", "3")]
    [TestCase("-1+3", "2")]
    [TestCase("2*(-3)", "-6")]
    [TestCase("Ceil(-1.5)", "-1")]
    public void ReturnsCorrectResult(string input, decimal output)
    {
        // Arrange
        var random = new ResolverRandom();
        var expression = new Expression(random, input);

        // Act
        var result = expression.Parse();

        // Assert
        Math.Abs(result - output).Should().BeLessThanOrEqualTo(Epsilon);
    }

    /// <summary>
    /// Test that malformed expressions are rejected with a format exception.
    /// </summary>
    /// <param name="input">The malformed input expression.</param>
    [Test]
    [TestCase("d6")]
    [TestCase("*2")]
    [TestCase("2*-3")]
    [TestCase("2+")]
    [TestCase("2(3)")]
    [TestCase("()")]
    [TestCase("(2")]
    [TestCase("Foo(3)")]
    [TestCase("Ceil3")]
    [TestCase("$tonnage/10")]
    [TestCase("$distance/2")]
    public void MalformedExpression_ThrowsFormatException(string input)
    {
        // Arrange
        var random = new ResolverRandom();

        // Act
        var act = () => new Expression(random, input).Parse();

        // Assert
        act.Should().Throw<FormatException>();
    }

    /// <summary>
    /// Integer parsing must round half-way results away from zero.
    /// </summary>
    /// <param name="input">The input expression.</param>
    /// <param name="output">The correctly rounded result.</param>
    [Test]
    [TestCase("5/2", 3)]
    [TestCase("-5/2", -3)]
    [TestCase("9/4", 2)]
    [TestCase("-9/4", -2)]
    [TestCase("7/4", 2)]
    public void MathExpressionParse_FractionalResult_RoundsHalfAwayFromZero(string input, int output)
    {
        // Arrange
        var mathExpression = new MathExpression(new ResolverRandom());

        // Act
        var result = mathExpression.Parse(input);

        // Assert
        result.Should().Be(output);
    }

    /// <summary>
    /// Dice expressions must be rolled every time instead of being served from the result cache.
    /// </summary>
    [Test]
    public void MathExpressionParse_DiceExpressionRepeated_RollsEachTime()
    {
        // Arrange
        var random = new Mock<IResolverRandom>(MockBehavior.Strict);
        random.SetupSequence(r => r.DX(6)).Returns(2).Returns(5);
        var mathExpression = new MathExpression(random.Object);

        // Act
        int[] results = [mathExpression.Parse("1d6"), mathExpression.Parse("1d6")];

        // Assert
        results.Should().Equal(2, 5);
    }

    /// <summary>
    /// Test that dice expressions stay within their possible range.
    /// </summary>
    /// <param name="input">The dice expression.</param>
    /// <param name="minimum">The minimum possible result.</param>
    /// <param name="maximum">The maximum possible result.</param>
    [Test]
    [TestCase("1d6", 1, 6)]
    [TestCase("2d6", 2, 12)]
    [TestCase("1d6/2", 0.5, 3)]
    public void DiceExpression_ReturnsResultWithinRange(string input, decimal minimum, decimal maximum)
    {
        // Arrange
        var random = new ResolverRandom();
        var expression = new Expression(random, input);

        // Act
        var result = expression.Parse();

        // Assert
        result.Should().BeInRange(minimum, maximum);
    }
}