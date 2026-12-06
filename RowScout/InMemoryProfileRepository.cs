/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Implements IProfileRepository using an in-memory dictionary.
 * Retains the Phase 1 storage option, with profiles available during
 * the current session. Copies protect stored profiles during editing.
 */
namespace RowScout;

public class InMemoryProfileRepository : IProfileRepository
{
    // Store each profile under its unique integer ID.
    // readonly prevents reassignment of the dictionary while allowing edits.
    private readonly Dictionary<int, ValidationProfile> profiles = new();

    // Assign increasing IDs to newly created profiles.
    private int nextId = 1;

    // Create a separate profile and rule list so callers can edit their
    // copy without immediately changing the stored profile.
    private static ValidationProfile Copy(ValidationProfile source, int id)
    {
        var copy = new ValidationProfile(source.Name, id);

        // The supported rules have immutable settings, so their objects
        // can be shared between otherwise independent profile lists.
        foreach (var rule in source.Rules)
            copy.AddRule(rule);

        return copy;
    }

    // Store a copy of the supplied profile and return its assigned ID.
    public int Create(ValidationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        // Post-increment uses the current value, then advances nextId.
        int id = nextId++;
        profiles.Add(id, Copy(profile, id));

        return id;
    }

    // TryGetValue checks for the ID without throwing when it is absent.
    // Return a copy when found, or null so the caller can handle a missing ID.
    public ValidationProfile? Find(int id) =>
        profiles.TryGetValue(id, out var profile) ? Copy(profile, id) : null;

    // Return profiles in ascending ID order as a read-only collection.
    // Each entry is copied to protect the stored profiles from direct edits.
    public IReadOnlyList<ValidationProfile> List() =>
        profiles.OrderBy(pair => pair.Key)
            .Select(pair => Copy(pair.Value, pair.Key))
            .ToList()
            .AsReadOnly();

    // Replace an existing stored profile with a copy of the edited version.
    public void Update(ValidationProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        // The profile must have an assigned ID that exists in this repository.
        if (profile.Id is not int id || !profiles.ContainsKey(id))
            throw new ArgumentException("Profile does not exist.");

        profiles[id] = Copy(profile, id);
    }

    // Remove the selected profile and report an error if its ID was absent.
    public void Delete(int id)
    {
        if (!profiles.Remove(id))
            throw new ArgumentException("Profile does not exist.");
    }
}