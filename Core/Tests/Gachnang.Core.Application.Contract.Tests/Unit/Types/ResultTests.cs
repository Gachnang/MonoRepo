using Gachnang.Core.Types;

namespace Gachnang.Core.Unit.Types;

/// <summary>Tests for <see cref="Result{TValue,TError}" />.</summary>
public class ResultTests
{
    private const int Value = 42;
    private const string Error = nameof(Error);

    /// <summary>Tests if a successful <see cref="Result{TValue, TError}" /> has the correct properties.</summary>
    [Fact(DisplayName = "SuccessfulResult_ShouldHaveCorrectProperties")]
    public void SuccessfulResult_ShouldHaveCorrectProperties()
    {
        // Arrange
        Result<int, string> result = new(Value);

        // Act & Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.IsFaulted);
        Assert.Equal(Value, result.Value);
        Assert.Throws<InvalidOperationException>(() => _ = result.Problem);
    }

    /// <summary>Tests if a faulted <see cref="Result{TValue, TError}" /> has the correct properties.</summary>
    [Fact(DisplayName = "FaultedResult_ShouldHaveCorrectProperties")]
    public void FaultedResult_ShouldHaveCorrectProperties()
    {
        // Arrange
        Result<int, string> result = new(Error);

        // Act & Assert
        Assert.False(result.IsSuccess);
        Assert.True(result.IsFaulted);
        Assert.Equal(Error, result.Problem);
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    /// <summary>Tests implicit conversion to a successful <see cref="Result{TValue, TError}" />.</summary>
    [Fact(DisplayName = "ImplicitConversion_ToSuccessfulResult_ShouldWork")]
    public void ImplicitConversion_ToSuccessfulResult_ShouldWork()
    {
        // Arrange
        Result<int, string> result = Value;

        // Act & Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(Value, result.Value);
    }

    /// <summary>Tests implicit conversion to a faulted <see cref="Result{TValue, TError}" />.</summary>
    [Fact(DisplayName = "ImplicitConversion_ToFaultedResult_ShouldWork")]
    public void ImplicitConversion_ToFaultedResult_ShouldWork()
    {
        // Arrange
        Result<int, string> result = Error;

        // Act & Assert
        Assert.True(result.IsFaulted);
        Assert.Equal(Error, result.Problem);
    }

    /// <summary>Tests equality checks between <see cref="Result{TValue, TError}" /> instances.</summary>
    [Fact(DisplayName = "EqualityChecks_ShouldWork")]
    public void EqualityChecks_ShouldWork()
    {
        // Arrange
        Result<int, string> result1 = new(Value);
        Result<int, string> result2 = new(Value);
        Result<int, string> result3 = new(Error);

        // Act & Assert
        Assert.Equal(result1, result2);
        Assert.NotEqual(result1, result3);
    }

    /// <summary>Tests comparison between <see cref="Result{TValue, TError}" /> instances.</summary>
    [Fact(DisplayName = "Comparison_ShouldWork")]
    public void Comparison_ShouldWork()
    {
        // Arrange
        Result<int, string> result1 = new(Value);
        Result<int, string> result2 = new(43);
        Result<int, string> result3 = new(Error);

        // Act & Assert
        Assert.True(result1.CompareTo(result2) < 0);
        Assert.True(result2.CompareTo(result1) > 0);
        Assert.True(result1.CompareTo(result3) > 0);
        Assert.True(result3.CompareTo(result1) < 0);
    }

    /// <summary>Tests the <see cref="Result{TValue, TError}.ToString" /> method.</summary>
    [Fact(DisplayName = "ToString_ShouldWork")]
    public void ToString_ShouldWork()
    {
        // Arrange
        Result<int, string> successResult = new(Value);
        Result<int, string> faultedResult = new(Error);

        // Act & Assert
        Assert.Equal($"Result Success: {Value}", successResult.ToString());
        Assert.Equal($"Result Faulted: {Error}", faultedResult.ToString());
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.Value" /> throws <see cref="InvalidOperationException" /> with
    ///     inner exception when faulted.
    /// </summary>
    [Fact(DisplayName = "Value_ShouldThrowInvalidOperationException_WithInnerException_WhenFaulted")]
    public void Value_ShouldThrowInvalidOperationException_WithInnerException_WhenFaulted()
    {
        // Arrange
        Exception error = new TestException(Error);
        Result<int, Exception> result = new(error);

        // Act & Assert
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => _ = result.Value);
        Assert.Equal(error, ex.InnerException);
    }

    /// <summary>Tests if <see cref="Result{TValue,TProblem}.Problem" /> returns the error when faulted.</summary>
    [Fact(DisplayName = "Error_ShouldReturnError_WhenFaulted")]
    public void Error_ShouldReturnError_WhenFaulted()
    {
        // Arrange
        Exception error = new TestException(Error);
        Result<int, Exception> result = new(error);

        Assert.Equal(error, result.Problem);
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.CompareTo" /> returns 1 when comparing a successful result to a
    ///     faulted result.
    /// </summary>
    [Fact(DisplayName = "CompareTo_ShouldReturnOne_WhenSuccessfulComparedToFaulted")]
    public void CompareTo_ShouldReturnOne_WhenSuccessfulComparedToFaulted()
    {
        // Arrange
        Result<int, Exception> successResult = new(Value);
        Result<int, Exception> faultedResult = new(new TestException(Error));

        Assert.Equal(1, successResult.CompareTo(faultedResult));
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.CompareTo" /> returns -1 when comparing a faulted result to a
    ///     successful result.
    /// </summary>
    [Fact(DisplayName = "CompareTo_ShouldReturnNegativeOne_WhenFaultedComparedToSuccessful")]
    public void CompareTo_ShouldReturnNegativeOne_WhenFaultedComparedToSuccessful()
    {
        // Arrange
        Result<int, Exception> successResult = Value;
        Result<int, Exception> faultedResult = new TestException(Error);

        Assert.Equal(-1, faultedResult.CompareTo(successResult));
    }

    /// <summary>Tests if <see cref="Result{TValue, TError}.GetHashCode()" /> returns the correct hash code.</summary>
    [Fact(DisplayName = "GetHashCode_ShouldReturnCorrectHashCode")]
    public void GetHashCode_ShouldReturnCorrectHashCode()
    {
        // Arrange
        Result<int, Exception> resultSuccessOne = Value;
        Result<int, Exception> resultSuccessTwo = Value;
        Result<int, Exception> resultFaulted = new TestException(Error);

        Assert.Equal(resultSuccessOne.GetHashCode(), resultSuccessTwo.GetHashCode());
        Assert.NotEqual(resultSuccessOne.GetHashCode(), resultFaulted.GetHashCode());
    }

    /// <summary>Tests if <see cref="Result{TValue, TError}.Equals(Result{TValue, TError})" /> returns true for equal results.</summary>
    [Fact(DisplayName = "Equals_ShouldReturnTrue_ForEqualResults")]
    public void Equals_ShouldReturnTrue_ForEqualResults()
    {
        // Arrange
        Result<int, Exception> result1 = new(Value);
        Result<int, Exception> result2 = new(Value);

        // Act & Assert
#pragma warning disable NUnit2010 // We are testing Equals(Result) here.
        Assert.True(result1.Equals(result2));
#pragma warning restore NUnit2010
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.Equals(Result{TValue, TError})" /> returns false for different
    ///     results.
    /// </summary>
    [Fact(DisplayName = "Equals_ShouldReturnFalse_ForDifferentResults")]
    public void Equals_ShouldReturnFalse_ForDifferentResults()
    {
        // Arrange
        Result<int, Exception> result1 = new(Value);
        Result<int, Exception> result2 = new(new TestException(Error));

        // Act & Assert
#pragma warning disable NUnit2010 // We are testing Equals(Result) here.
        Assert.False(result1.Equals(result2));
#pragma warning restore NUnit2010
    }

    /// <summary>Tests if <see cref="Result{TValue, TError}.op_Equality" /> returns true for equal results.</summary>
    [Fact(DisplayName = "OperatorEquality_ShouldReturnTrue_ForEqualResults")]
    public void OperatorEquality_ShouldReturnTrue_ForEqualResults()
    {
        // Arrange
        Result<int, Exception> result1 = new(Value);
        Result<int, Exception> result2 = new(Value);

        // Act & Assert
#pragma warning disable NUnit2010 //  We are testing Operator here.
        Assert.True(result1 == result2);
#pragma warning restore NUnit2010
    }

    /// <summary>Tests if <see cref="Result{TValue, TError}.op_Inequality" /> returns true for different results.</summary>
    [Fact(DisplayName = "OperatorInequality_ShouldReturnTrue_ForDifferentResults")]
    public void OperatorInequality_ShouldReturnTrue_ForDifferentResults()
    {
        // Arrange
        Result<int, Exception> result1 = new(Value);
        Result<int, Exception> result2 = new(new TestException(Error));

        // Act & Assert
#pragma warning disable NUnit2010 //  We are testing Operator here.
        Assert.True(result1 != result2);
#pragma warning restore NUnit2010
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.CompareTo" /> returns 0 when comparing two successful results with
    ///     equal values.
    /// </summary>
    [Fact(DisplayName = "CompareTo_ShouldReturnZero_WhenSuccessfulResultsAreEqual")]
    public void CompareTo_ShouldReturnZero_WhenSuccessfulResultsAreEqual()
    {
        // Arrange
        Result<int, Exception> result1 = new(Value);
        Result<int, Exception> result2 = new(Value);

        Assert.Equal(0, result1.CompareTo(result2));
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.GetHashCode()" /> returns different hash codes for different
    ///     results.
    /// </summary>
    [Fact(DisplayName = "GetHashCode_ShouldReturnDifferentHashCodes_ForDifferentResults")]
    public void GetHashCode_ShouldReturnDifferentHashCodes_ForDifferentResults()
    {
        // Arrange
        Result<int, Exception> result1 = new(Value);
        Result<int, Exception> result2 = new(Value + 1);

        Assert.NotEqual(result1.GetHashCode(), result2.GetHashCode());
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.Equals(object)" /> returns false when comparing a result to a
    ///     different type.
    /// </summary>
    [Fact(DisplayName = "Equals_ShouldReturnFalse_WhenComparingToDifferentType")]
    public void Equals_ShouldReturnFalse_WhenComparingToDifferentType()
    {
        // Arrange
        Result<int, Exception> result = new(Value);
        object differentType = "different type";

        // Act & Assert
#pragma warning disable NUnit2010 // We are testing Equals(object) here.
        Assert.False(result.Equals(differentType));
#pragma warning restore NUnit2010
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.op_LessThan" /> returns true when the left result is less than the
    ///     right result.
    /// </summary>
    [Fact(DisplayName = "OperatorLessThan_ShouldReturnTrue_WhenLeftIsLessThanRight")]
    public void OperatorLessThan_ShouldReturnTrue_WhenLeftIsLessThanRight()
    {
        // Arrange
        Result<int, Exception> result1 = new(Value);
        Result<int, Exception> result2 = new(Value + 1);

        // Act & Assert
#pragma warning disable NUnit2010 //  We are testing operator here.
        Assert.True(result1 < result2);
#pragma warning restore NUnit2010
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.op_GreaterThan" /> returns true when the left result is greater
    ///     than the right result.
    /// </summary>
    [Fact(DisplayName = "OperatorGreaterThan_ShouldReturnTrue_WhenLeftIsGreaterThanRight")]
    public void OperatorGreaterThan_ShouldReturnTrue_WhenLeftIsGreaterThanRight()
    {
        // Arrange
        Result<int, Exception> result1 = new(Value + 1);
        Result<int, Exception> result2 = new(Value);

        // Act & Assert
#pragma warning disable NUnit2010 //  We are testing operator here.
        Assert.True(result1 > result2);
#pragma warning restore NUnit2010
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.op_LessThan" /> returns false when the left result is not less than
    ///     the right result.
    /// </summary>
    [Fact(DisplayName = "OperatorLessThan_ShouldReturnFalse_WhenLeftIsNotLessThanRight")]
    public void OperatorLessThan_ShouldReturnFalse_WhenLeftIsNotLessThanRight()
    {
        // Arrange
        Result<int, Exception> result1 = new(Value + 1);
        Result<int, Exception> result2 = new(Value);

        // Act & Assert
#pragma warning disable NUnit2010 //  We are testing operator here.
        Assert.False(result1 < result2);
#pragma warning restore NUnit2010
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.op_GreaterThanOrEqual" /> returns true when the left result is
    ///     greater than or equal to the right result.
    /// </summary>
    [Fact(DisplayName = "OperatorGreaterThanOrEqual_ShouldReturnTrue_WhenLeftIsGreaterThanOrEqualToRight")]
    public void OperatorGreaterThanOrEqual_ShouldReturnTrue_WhenLeftIsGreaterThanOrEqualToRight()
    {
        // Arrange
        Result<int, Exception> result1 = new(Value + 1);
        Result<int, Exception> result2 = new(Value);
        Result<int, Exception> result3 = new(Value + 1);

        // Act & Assert
#pragma warning disable NUnit2010 //  We are testing operator here.
        Assert.True(result1 >= result2);
        Assert.True(result1 >= result3);
#pragma warning restore NUnit2010
    }

    /// <summary>
    ///     Tests if <see cref="Result{TValue, TError}.op_LessThanOrEqual" /> returns true when the left result is less
    ///     than or equal to the right result.
    /// </summary>
    [Fact(DisplayName = "OperatorLessThanOrEqual_ShouldReturnTrue_WhenLeftIsLessThanOrEqualToRight")]
    public void OperatorLessThanOrEqual_ShouldReturnTrue_WhenLeftIsLessThanOrEqualToRight()
    {
        // Arrange
        Result<int, Exception> result1 = new(Value);
        Result<int, Exception> result2 = new(Value + 1);
        Result<int, Exception> result3 = new(Value);

        // Act & Assert
#pragma warning disable NUnit2010 //  We are testing operator here.
        Assert.True(result1 <= result2);
        Assert.True(result1 <= result3);
#pragma warning restore NUnit2010
    }

    /// <summary>Test-Exception for testing purposes.</summary>
    // ReSharper disable once MemberCanBePrivate.Global Reason: Exception class should be public
    // ReSharper disable UnusedMember.Global Reason: Conflicting resharper rules
    public sealed class TestException : Exception
    {
        /// <summary>Initializes a new instance of the <see cref="TestException" /> class.</summary>
        public TestException() { }

        /// <summary>Initializes a new instance of the <see cref="TestException" /> class.</summary>
        /// <param name="message">The message that describes the error.</param>
        public TestException(string message) : base(message) { }

        /// <summary>
        ///     Initializes a new instance of the <see cref="TestException" /> class with a specified error message and a
        ///     reference to the inner exception that is the cause of this exception.
        /// </summary>
        /// <param name="message">The error message that explains the reason for the exception.</param>
        /// <param name="innerException">
        ///     The exception that is the cause of the current exception, or a null reference if no inner
        ///     exception is specified.
        /// </param>
        public TestException(string message, Exception innerException) : base(message, innerException) { }
    }
}
