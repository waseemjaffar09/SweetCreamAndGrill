namespace SweetCreamAndGrill.UnitTests.Domain;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    public static DateTimeOffset Later(int minutes) => Now.AddMinutes(minutes);
}
