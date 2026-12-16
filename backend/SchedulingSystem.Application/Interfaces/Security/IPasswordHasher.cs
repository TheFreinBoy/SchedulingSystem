namespace SchedulingSystem.Application.Interfaces.Security;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string passwordHash, string password);

    /// <summary>Випадковий тимчасовий пароль без схожих між собою символів.</summary>
    string GenerateTemporaryPassword();
}
