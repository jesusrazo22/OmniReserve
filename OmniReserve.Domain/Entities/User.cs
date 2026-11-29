using OmniReserve.Domain.Enums;
using OmniReserve.Domain.ValueObjects;

namespace OmniReserve.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public EmailAddress Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public Role Role { get; private set; }

    public ICollection<Reservation> Reservations { get; private set; } = new List<Reservation>();

    // Constructor sin parámetros requerido por EF Core
    private User() { }

    public User(
        string firstName,
        string lastName,
        string email,
        string passwordHash,
        Role role = default)
    {
        if (string.IsNullOrWhiteSpace(firstName))
            throw new ArgumentException("First name is required.", nameof(firstName));

        if (string.IsNullOrWhiteSpace(lastName))
            throw new ArgumentException("Last name is required.", nameof(lastName));

        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));

        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));

        Id = Guid.NewGuid();
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = new EmailAddress(email);
        PasswordHash = passwordHash;
        Role = role;
    }

    public void PromoteToAdmin(Role adminRole)
    {
        Role = adminRole;
    }
}