using WillianSuporte.Domain.Enums;
using WillianSuporte.Domain.ValueObjects;
using WillianSuporte.Exception.ExceptionBase;
using WillianSuporte.Exception.ResouceErrors.DomainErrorMessages;
using System.Net.Mail;

namespace WillianSuporte.Domain.Entities
{
    public class User
    {
        private User() { }

        public User(string name, string email, string password, string phoneNumber, string cpf, int role, int accessLevel, Address address)
        {
            Validate(name, email, password, phoneNumber, cpf, role, accessLevel, address);
            Id = Guid.NewGuid();
            Name = name;
            Email = email;
            PasswordHash = password;
        }
        public Guid Id { get; private set; }

        public string Name { get; private set; } = string.Empty;

        public string Email { get; private set; } = string.Empty;

        public string PasswordHash { get; private set; } = string.Empty;

        public PhoneNumber PhoneNumber { get; private set; }

        public Cpf CPF { get; private set; }

        public UserRoles Role { get; private set; } = UserRoles.Cliente;

        public AccessLevels AccessLevel { get; private set; }

        public bool IsActive { get; private set; } = true;
        public ICollection<UserToken> Tokens { get; private set; } = [];

        public Address Address { get; private set; }
        public void Validate(string name, string email, string password, string phoneNumber, string cpf, int role, int accessLevel, Address address)
        {
            ValidateName(name);
            ValidateEmail(email);
            ValidatePassword(password);
            ValidatePhoneNumber(phoneNumber);
            ValidateCpf(cpf);
            ValidateRole(role);
            ValidateAddress(address);
            ValidateAccessLevel(accessLevel);
        }
        public UserToken GeneratePasswordResetToken(int expirationMinutes)
        {
            var token = new UserToken(Id, expirationMinutes: 15);
            Tokens.Add(token);
            return token;
        }

        // Validate Methods
        private void ValidateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length < 2)
            {
                throw new DomainException(UserErrorMessages.EMPTY_USERNAME);
            }
        }
        private void ValidateEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new DomainException(UserErrorMessages.EMPTY_EMAIL);
            }
            var isValidEmail = MailAddress.TryCreate(email, out var _);
            if (!isValidEmail)
            {
                throw new DomainException(UserErrorMessages.INVALID_EMAIL);
            }
        }
        private void ValidatePassword(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                throw new DomainException(UserErrorMessages.EMPTY_PASSWORD);
            }
        }
        private void ValidatePhoneNumber(string phoneNumber)
        {
            PhoneNumber = new PhoneNumber(phoneNumber);
        }
        private void ValidateCpf(string cpf)
        {
            CPF = new Cpf(cpf);
        }
        private void ValidateRole(int role)
        {
            if (!Enum.IsDefined(typeof(UserRoles), role))
            {
                throw new DomainException(UserErrorMessages.INVALID_ROLE);
            }

            Role = (UserRoles)role;
        }
        private void ValidateAddress(Address address)
        {
            if (address is null)
            {
                throw new DomainException("Endereço é obrigatório.");
            }

            Address = address;
        }

        private void ValidateAccessLevel(int accessLevel)
        {
            if (!Enum.IsDefined(typeof(AccessLevels), accessLevel))
            {
                throw new DomainException("Nível de acesso inválido.");
            }
            AccessLevel = (AccessLevels)accessLevel;
        }

        public void UpdateAccessLevel(int accessLevel)
        {
            AccessLevel = (AccessLevels)accessLevel;
        }

        // Helper Methods
        public void Deactivate(User user)
        {
            if (!user.IsActive)
            {
                throw new DomainException(UserErrorMessages.USER_ALREADY_INACTIVE);
            }
            user.IsActive = false;
        }
        public void Activate(User user)
        {
            if (user.IsActive)
            {
                throw new DomainException("Usuário já está ativo.");
            }
            user.IsActive = true;
        }
        public void UpdateUser(string name, string email, string phoneNumber, string cpf, int role, int accessLevel, Address address)
        {
            Validate(name, email, PasswordHash, phoneNumber, cpf, role, accessLevel, address);
            Name = name;
            Email = email;
            PhoneNumber = new PhoneNumber(phoneNumber);
            CPF = new Cpf(cpf);
            Role = (UserRoles)role;
            Address = address;
            AccessLevel = (AccessLevels)accessLevel;
        }
        public void UpdatePassword(string newPasswordHash)
        {
            if (string.IsNullOrWhiteSpace(newPasswordHash))
            {
                throw new DomainException(UserErrorMessages.EMPTY_PASSWORD);
            }
            PasswordHash = newPasswordHash;
        }
    }
}
