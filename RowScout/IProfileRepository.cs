/*
 * Jerald Bradley | RowScout | Week 4 Database Implementation
 *
 * Defines the shared contract for profile CRUD operations.
 * The SQLite and in-memory repositories implement these methods,
 * allowing ConsoleApp to use either storage implementation.
 */
namespace RowScout;

public interface IProfileRepository
{
    // Save a new profile and its rules, then return the assigned ID.
    int Create(ValidationProfile profile);

    // Retrieve a profile by ID, including its validation rules.
    // The ? allows null to be returned when the profile does not exist.
    ValidationProfile? Find(int id);

    // Retrieve all profiles and their rules.
    // The read-only list prevents callers from adding or removing entries.
    IReadOnlyList<ValidationProfile> List();

    // Save changes to an existing profile's name and rule collection.
    void Update(ValidationProfile profile);

    // Remove the profile identified by the supplied ID.
    void Delete(int id);
}