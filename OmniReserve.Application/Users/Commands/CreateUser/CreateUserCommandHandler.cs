using MediatR;
using OmniReserve.Application.Common.Interfaces;
using OmniReserve.Domain.Entities;
using OmniReserve.Domain.Enums;
using OmniReserve.Domain.ValueObjects;

namespace OmniReserve.Application.Users.Commands.CreateUser;

public record CreateUserCommand(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    Role Role
) : IRequest<Guid>;

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, Guid>
{
    private readonly IPasswordHasher _passwordHasher;

    public CreateUserCommandHandler(IPasswordHasher passwordHasher)
    {
        _passwordHasher = passwordHasher;
    }

    public Task<Guid> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        string secureHash = _passwordHasher.Hash(request.Password);
        var emailAddress = new EmailAddress(request.Email);
        var userRole = (User.Role)request.Role;

        var user = new User(
            request.FirstName,
            request.LastName,
            emailAddress,
            secureHash,
            userRole
        );

        return Task.FromResult(user.Id);
    }
}