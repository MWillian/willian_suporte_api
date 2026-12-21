using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WillianSuporte.Domain.CepValidation;
using WillianSuporte.Domain.Communication;
using WillianSuporte.Domain.PdfGenerator;
using WillianSuporte.Domain.Repositories;
using WillianSuporte.Domain.Security.Cryptography;
using WillianSuporte.Domain.Security.Tokens;
using WillianSuporte.Domain.TemplateRenderer;
using WillianSuporte.Infrastructure.CepValidation;
using WillianSuporte.Infrastructure.Communication;
using WillianSuporte.Infrastructure.Data;
using WillianSuporte.Infrastructure.PdfGenerator;
using WillianSuporte.Infrastructure.Repositories;
using WillianSuporte.Infrastructure.Security.Cryptography;
using WillianSuporte.Infrastructure.Security.Tokens;
using System.Net.NetworkInformation;

namespace WillianSuporte.Infrastructure
{
    public static class DependencyInjectionExtension
    {
        public static void AddInfrastructure(this IServiceCollection services, IConfiguration configuration, string connectionString)
        {
            AddDbConnection(services, connectionString);
            AddCepValidation(services, configuration);
            AddRepositories(services);
            AddPasswordEncrypter(services);
            AddToken(services, configuration);
            AddPdfGenerator(services);
            AddEmail(services);
        }

        private static void AddEmail(IServiceCollection services)
        {
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<ITemplateRenderer, TemplateRenderer>();
        }

        private static void AddDbConnection(IServiceCollection services, string connectionString)
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseNpgsql(connectionString));
        }
        private static void AddRepositories(IServiceCollection services)
        {
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IMaintenanceServiceRepository, MaintenanceServiceRepository>();
            services.AddScoped<IServiceRequestRepository, ServiceRequestRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        }
        private static void AddCepValidation(IServiceCollection services, IConfiguration configuration)
        {
            var baseUrl = configuration["ViaCep:BaseUrl"] ?? "https://viacep.com.br/ws/";

            services.AddHttpClient<ICepValidator, CepValidator>(client =>
            {
                client.BaseAddress = new Uri(baseUrl);
                client.Timeout = TimeSpan.FromSeconds(5);
            });
        }
        private static void AddPasswordEncrypter(IServiceCollection services)
        {
            services.AddScoped<IPasswordEncrypter, Bcrypter>();
        }
        private static void AddToken(IServiceCollection services, IConfiguration configuration)
        {
            var expireTimeMinutes = configuration.GetValue<uint>("Settings:Jwt:ExpireMinutes");
            var signingKey = configuration.GetValue<string>("Settings:Jwt:SigningKey");
            var issuer = configuration.GetValue<string>("Settings:Jwt:Issuer") ?? string.Empty;
            var audience = configuration.GetValue<string>("Settings:Jwt:Audience") ?? string.Empty;
            services.AddScoped<ITokenGenerator>(config => new TokenGenerator(expireTimeMinutes, signingKey!, issuer, audience));
        }
        private static void AddPdfGenerator(IServiceCollection services)
        {
            services.AddScoped<IOrderServiceReportGenerator, OrderServiceReportGenerator>();
            services.AddScoped<IReceiptReportGenerator, ReceiptReportGenerator>();
        }
    }
}
