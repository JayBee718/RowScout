// Jerald Bradley | RowScout | Week 3 Class Implementation
namespace RowScout;

public interface IProfileRepository
{
    int Create(ValidationProfile profile);
    ValidationProfile? Find(int id);
    IReadOnlyList<ValidationProfile> List();
    void Update(ValidationProfile profile);
    void Delete(int id);
}
