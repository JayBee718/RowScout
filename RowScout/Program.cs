// Jerald Bradley | RowScout | Week 3 Class Implementation
namespace RowScout;

public static class Program
{
    public static void Main()
    {
        IProfileRepository repository = new InMemoryProfileRepository();
        var demo = new ValidationProfile("Sample location checks");
        demo.AddRule(new RequiredFieldRule("id"));
        demo.AddRule(new UniqueValueRule("id"));
        demo.AddRule(new NumericRangeRule("latitude", -90, 90));
        repository.Create(demo);
        new ConsoleApp(repository, new CsvScanner()).Run();
    }
}
