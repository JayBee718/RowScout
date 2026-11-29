// Jerald Bradley | RowScout | Week 3 Class Implementation
namespace RowScout;

// Week 3 session storage implements the interface until SQLite is added in Week 4.
public class InMemoryProfileRepository : IProfileRepository
{
    private readonly Dictionary<int, ValidationProfile> profiles = new();
    private int nextId = 1;

    private static ValidationProfile Copy(ValidationProfile source, int id)
    {
        var copy = new ValidationProfile(source.Name, id);
        // Rules are immutable, so sharing the rule objects preserves independent profile lists.
        foreach (var rule in source.Rules) copy.AddRule(rule);
        return copy;
    }

    public int Create(ValidationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        int id = nextId++;
        profiles.Add(id, Copy(profile, id));
        return id;
    }

    public ValidationProfile? Find(int id) =>
        profiles.TryGetValue(id, out var profile) ? Copy(profile, id) : null;

    public IReadOnlyList<ValidationProfile> List() =>
        profiles.OrderBy(pair => pair.Key).Select(pair => Copy(pair.Value, pair.Key)).ToList().AsReadOnly();

    public void Update(ValidationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        if (profile.Id is not int id || !profiles.ContainsKey(id))
            throw new ArgumentException("Profile does not exist.");
        profiles[id] = Copy(profile, id);
    }

    public void Delete(int id)
    {
        if (!profiles.Remove(id)) throw new ArgumentException("Profile does not exist.");
    }
}
