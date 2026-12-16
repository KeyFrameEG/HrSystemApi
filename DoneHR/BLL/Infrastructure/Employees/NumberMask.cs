namespace BLL.Infrastructure.Employees
{
    /// <summary>Only the last characters of a number show, as the file shows numbers in part ("إخفاء جزئي").</summary>
    public static class NumberMask
    {
        private const int VisibleTail = 4;

        public static string? Partial(string? number) =>
            number == null || number.Length <= VisibleTail ? number : new string('•', number.Length - VisibleTail) + number[^VisibleTail..];
    }
}
