using WillianSuporte.Application.Interfaces;
using WillianSuporte.Application.Mappers;
using WillianSuporte.Communication.Requests.User;
using WillianSuporte.Communication.Responses.User;
using Microsoft.Extensions.Configuration;
using WillianSuporte.Domain.CepValidation;
using WillianSuporte.Domain.Communication;
using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Repositories;
using WillianSuporte.Domain.Security.Cryptography;
using WillianSuporte.Domain.ValueObjects;
using WillianSuporte.Exception.ExceptionBase;
using WillianSuporte.Exception.ResouceErrors.UseCaseErrorMessages;
using System.ComponentModel.DataAnnotations;
using WillianSuporte.Communication.Interfaces;


namespace WillianSuporte.Application.Services
{
    public class UserService : IUserService
    {
        private readonly IUserRepository _userRepository;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IPasswordEncrypter _passwordEncrypter;
        private readonly ICepValidator _cepValidator;
        private readonly IEmailService _emailService;
        private readonly string _frontendBaseUrl;

        public UserService(
            IUserRepository userRepository,
            IRefreshTokenRepository refreshTokenRepository,
            IPasswordEncrypter passwordEncrypter,
            ICepValidator cepValidator,
            IEmailService emailService,
            IConfiguration configuration)
        {
            _userRepository = userRepository;
            _refreshTokenRepository = refreshTokenRepository;
            _passwordEncrypter = passwordEncrypter;
            _cepValidator = cepValidator;
            _emailService = emailService;
            _frontendBaseUrl = configuration["Frontend:BaseUrl"]
                ?? throw new InvalidOperationException("A configuração Frontend:BaseUrl é obrigatória.");
        }

        //Main methods
        public async Task<ResponseRegisterUser> RegisterUser(RequestRegisterUser request)
        {
            await ValidateExistingUser(request);
            if (!string.IsNullOrWhiteSpace(request.Cep))
            {
                await ValidateCep(request.Cep);
            }
            var passwordHash = _passwordEncrypter.Encrypt(request.Password);

            var user = UserMapper.ToUser(request, passwordHash);
            var confirmationToken = user.GenerateEmailConfirmationToken();

            await _userRepository.Add(user);

            var confirmationLink = $"{_frontendBaseUrl.TrimEnd('/')}/confirmar-email?token={Uri.EscapeDataString(confirmationToken.Token)}";
            await _emailService.SendWelcomeConfirmationAsync(user.Email, user.Name, confirmationLink);

            return UserMapper.ToResponseRegisterUser(user);
        }

        public async Task<ResponseUpdateUser> UpdateUser(Guid id, RequestUpdateUser request)
        {
            var user = await _userRepository.GetById(id);
            if (user is null) throw new NotFoundException("Usuário não encontrado.");

            await ValidateUniqueProfileData(request, id);
            if (!string.IsNullOrWhiteSpace(request.Cep))
            {
                await ValidateCep(request.Cep);
            }
            ValidateId(user.Id);

            UpdateUserFields(user, request);
            await _userRepository.Update(user);
            return UserMapper.ToResponseUpdateUser(user);
        }

        public async Task<Communication.Responses.PagedResult<ResponseGetUser>> GetUserList(UserFilters filters)
        {
            var repositoryFilters = UserMapper.MapToDomainFilters(filters);

            var users = await _userRepository.GetAll(repositoryFilters);
            var result = UserMapper.ToResponseGetUsers(users);
            return result;
        }

        public async Task DeactivateUser(Guid id)
        {
            ValidateId(id);
            var user = await _userRepository.GetById(id) ?? throw new NotFoundException(GetUsersErrorMessages.USER_NOT_FOUND);
            user.Deactivate(user);
            await _userRepository.Update(user);
            await _refreshTokenRepository.RevokeAllByUserId(user.Id);
            return;
        }

        public async Task ActivateUser(Guid id)
        {
            ValidateId(id);
            var user = await _userRepository.GetById(id) ?? throw new NotFoundException(GetUsersErrorMessages.USER_NOT_FOUND);
            user.Activate(user);
            await _userRepository.Update(user);
            return;
        }

        // Helper Methods
        private void UpdateUserFields(Domain.Entities.User user, RequestUpdateUser request)
        {
            Address? address = user.Address;
            if (request.ClearAddress)
            {
                address = null;
            }
            else if (HasAnyAddressField(request))
            {
                var existing = user.Address;
                var logradouro = request.Logradouro ?? existing?.Logradouro;
                var numero = request.Numero ?? existing?.Numero;
                var bairro = request.Bairro ?? existing?.Bairro;
                var cidade = request.Cidade ?? existing?.Cidade;
                var estado = request.Estado ?? existing?.Estado;
                var cep = request.Cep ?? existing?.Cep;

                if (string.IsNullOrWhiteSpace(logradouro)
                    || string.IsNullOrWhiteSpace(numero)
                    || string.IsNullOrWhiteSpace(bairro)
                    || string.IsNullOrWhiteSpace(cidade)
                    || string.IsNullOrWhiteSpace(estado)
                    || string.IsNullOrWhiteSpace(cep))
                {
                    throw new ErrorOnValidationException(
                        "Para cadastrar um endereço, informe todos os campos; para atualizar parcialmente, o usuário já deve possuir um endereço completo.");
                }

                address = new Address(
                    logradouro,
                    numero,
                    bairro,
                    cidade,
                    estado,
                    cep);
            }

            var name = request.Name?.Trim() ?? user.Name;
            var phoneNumber = request.ClearPhoneNumber
                ? null
                : request.PhoneNumber ?? user.PhoneNumber?.Number;
            var cpf = request.ClearCpf
                ? null
                : request.Cpf ?? user.CPF?.Number;
            user.UpdateUser(name, phoneNumber, cpf, address);
        }

        private static bool HasAnyAddressField(RequestUpdateUser request) =>
            !string.IsNullOrWhiteSpace(request.Logradouro)
            || !string.IsNullOrWhiteSpace(request.Numero)
            || !string.IsNullOrWhiteSpace(request.Bairro)
            || !string.IsNullOrWhiteSpace(request.Cidade)
            || !string.IsNullOrWhiteSpace(request.Estado)
            || !string.IsNullOrWhiteSpace(request.Cep);

        private async Task ValidateExistingUser(IUniqueUserData request, Guid? currentUserId = null)
        {
            if (await _userRepository.ExistUserWithEmail(request.Email, currentUserId))
                throw new RequestConflictException("Email já cadastrado.");
            if (!string.IsNullOrWhiteSpace(request.PhoneNumber)
                && await _userRepository.ExistUserWithPhoneNumber(new PhoneNumber(request.PhoneNumber).Number, currentUserId))
                throw new RequestConflictException("Telefone já cadastrado.");
            if (!string.IsNullOrWhiteSpace(request.Cpf)
                && await _userRepository.ExistUserByCpf(new Cpf(request.Cpf).Number, currentUserId))
                throw new RequestConflictException("CPF já cadastrado.");
        }

        private async Task ValidateUniqueProfileData(RequestUpdateUser request, Guid currentUserId)
        {
            if (!request.ClearPhoneNumber
                && !string.IsNullOrWhiteSpace(request.PhoneNumber)
                && await _userRepository.ExistUserWithPhoneNumber(new PhoneNumber(request.PhoneNumber).Number, currentUserId))
                throw new RequestConflictException("Telefone já cadastrado.");
            if (!request.ClearCpf
                && !string.IsNullOrWhiteSpace(request.Cpf)
                && await _userRepository.ExistUserByCpf(new Cpf(request.Cpf).Number, currentUserId))
                throw new RequestConflictException("CPF já cadastrado.");
        }
        private async Task ValidateCep(string cep)
        {
            var cepValidationResult = await _cepValidator.IsValidCepAsync(cep);
            if (cepValidationResult == false) throw new RequestConflictException(RegisterUserErrorMessages.INVALID_CEP);
        }

        private void ValidateId(Guid id)
        {
            if (id == Guid.Empty) throw new ValidationException(GetUsersErrorMessages.INVALID_USER_ID);
        }

        public async Task<ResponseGetUser> GetUserById(Guid id)
        {
            var user = await _userRepository.GetById(id) ?? throw new NotFoundException(GetUsersErrorMessages.USER_NOT_FOUND);
            return UserMapper.ToResponseGetUser(user);
        }
    }
}