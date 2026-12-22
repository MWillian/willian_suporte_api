using Moq;
using System.Text.Json;
using WillianSuporte.Application.Services;
using WillianSuporte.Communication.Requests.MaintenanceService;
using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Enums;
using WillianSuporte.Domain.Repositories;
using MaintenanceServiceEntity = WillianSuporte.Domain.Entities.MaintenanceService;
using MaintenanceServiceApplicationService = WillianSuporte.Application.Services.MaintenanceService;

namespace WillianSuporte.Tests;

public class MaintenanceServiceAuditTests
{
    [Fact]
    public async Task CreateMaintenanceService_PersistsCreationSnapshotAndActor()
    {
        Guid? capturedActor = null;
        string? capturedAfterValues = null;
        var repository = new Mock<IMaintenanceServiceRepository>();
        repository.Setup(data => data.GetByName(It.IsAny<string>()))
            .ReturnsAsync((MaintenanceServiceEntity?)null);
        repository
            .Setup(data => data.AddWithAudit(
                It.IsAny<MaintenanceServiceEntity>(),
                It.IsAny<Guid>(),
                It.IsAny<string>()))
            .Callback<MaintenanceServiceEntity, Guid, string>((_, actor, afterValues) =>
            {
                capturedActor = actor;
                capturedAfterValues = afterValues;
            })
            .Returns(Task.CompletedTask);
        var applicationService = new MaintenanceServiceApplicationService(repository.Object);
        var actorId = Guid.NewGuid();

        await applicationService.CreateMaintenanceService(
            new RequestCreateMaintenanceService
            {
                Name = "Diagnóstico individual",
                Description = "Avaliação individual do equipamento",
                Price = 100,
                Category = MaintenanceServiceCategories.Diagnostico
            },
            actorId);

        Assert.Equal(actorId, capturedActor);
        Assert.Equal(
            "Diagnóstico individual",
            JsonDocument.Parse(Assert.IsType<string>(capturedAfterValues))
                .RootElement.GetProperty("Name").GetString());
    }

    [Fact]
    public async Task UpdateMaintenanceService_PersistsBeforeAndAfterValuesWithActor()
    {
        var service = new MaintenanceServiceEntity(
            "Manutenção preventiva",
            "Revisão periódica do equipamento",
            100,
            MaintenanceServiceCategories.ManutencaoPreventiva);
        typeof(MaintenanceServiceEntity)
            .GetProperty(nameof(MaintenanceServiceEntity.Id))!
            .SetValue(service, 7);
        MaintenanceServiceAuditLog? capturedAuditLog = null;
        var repository = new Mock<IMaintenanceServiceRepository>();
        repository
            .Setup(data => data.GetById(7))
            .ReturnsAsync(service);
        repository
            .Setup(data => data.GetByName(It.IsAny<string>()))
            .ReturnsAsync((MaintenanceServiceEntity?)null);
        repository
            .Setup(data => data.UpdateWithAudit(
                service,
                It.IsAny<MaintenanceServiceAuditLog>()))
            .Callback<MaintenanceServiceEntity, MaintenanceServiceAuditLog>(
                (_, auditLog) => capturedAuditLog = auditLog)
            .Returns(Task.CompletedTask);
        var applicationService = new MaintenanceServiceApplicationService(repository.Object);
        var changedByUserId = Guid.NewGuid();

        await applicationService.UpdateMaintenanceService(
            7,
            new RequestUpdateMaintenanceService
            {
                Name = "Manutenção corretiva",
                Description = "Correção de falhas do equipamento",
                Price = 150,
                Category = MaintenanceServiceCategories.ManutencaoCorretiva
            },
            changedByUserId);

        var auditLog = Assert.IsType<MaintenanceServiceAuditLog>(capturedAuditLog);
        Assert.Equal(changedByUserId, auditLog.ChangedByUserId);
        Assert.Equal("Updated", auditLog.Action);
        Assert.Equal(
            "Manutenção preventiva",
            JsonDocument.Parse(auditLog.BeforeValues).RootElement.GetProperty("Name").GetString());
        Assert.Equal(
            "Manutenção corretiva",
            JsonDocument.Parse(auditLog.AfterValues).RootElement.GetProperty("Name").GetString());
        repository.Verify(
            data => data.UpdateWithAudit(service, auditLog),
            Times.Once);
    }

    [Fact]
    public async Task DeactivateAndReactivateMaintenanceService_AreAudited()
    {
        var service = CreateService();
        var auditLogs = new List<MaintenanceServiceAuditLog>();
        var repository = new Mock<IMaintenanceServiceRepository>();
        repository.Setup(data => data.GetById(7)).ReturnsAsync(service);
        repository
            .Setup(data => data.UpdateWithAudit(service, It.IsAny<MaintenanceServiceAuditLog>()))
            .Callback<MaintenanceServiceEntity, MaintenanceServiceAuditLog>((_, log) => auditLogs.Add(log))
            .Returns(Task.CompletedTask);
        var applicationService = new MaintenanceServiceApplicationService(repository.Object);
        var actorId = Guid.NewGuid();

        await applicationService.DeactivateMaintenanceService(7, actorId);
        await applicationService.Reactivate(7, actorId);

        Assert.Equal(["Deactivated", "Reactivated"], auditLogs.Select(log => log.Action));
        Assert.All(auditLogs, log => Assert.Equal(actorId, log.ChangedByUserId));
        Assert.Equal("true", JsonDocument.Parse(auditLogs[0].BeforeValues).RootElement.GetProperty("IsActive").GetRawText());
        Assert.Equal("false", JsonDocument.Parse(auditLogs[0].AfterValues).RootElement.GetProperty("IsActive").GetRawText());
        Assert.Equal("false", JsonDocument.Parse(auditLogs[1].BeforeValues).RootElement.GetProperty("IsActive").GetRawText());
        Assert.Equal("true", JsonDocument.Parse(auditLogs[1].AfterValues).RootElement.GetProperty("IsActive").GetRawText());
    }

    [Fact]
    public async Task DeleteMaintenanceService_IsAuditedWithBeforeSnapshot()
    {
        var service = CreateService();
        MaintenanceServiceAuditLog? capturedLog = null;
        var repository = new Mock<IMaintenanceServiceRepository>();
        repository.Setup(data => data.GetById(7)).ReturnsAsync(service);
        repository
            .Setup(data => data.DeleteWithAudit(service, It.IsAny<MaintenanceServiceAuditLog>()))
            .Callback<MaintenanceServiceEntity, MaintenanceServiceAuditLog>((_, log) => capturedLog = log)
            .Returns(Task.CompletedTask);
        var actorId = Guid.NewGuid();

        await new MaintenanceServiceApplicationService(repository.Object)
            .DeleteMaintenanceService(7, actorId);

        var auditLog = Assert.IsType<MaintenanceServiceAuditLog>(capturedLog);
        Assert.Equal("Deleted", auditLog.Action);
        Assert.Equal(actorId, auditLog.ChangedByUserId);
        Assert.Equal(
            "Manutenção preventiva",
            JsonDocument.Parse(auditLog.BeforeValues).RootElement.GetProperty("Name").GetString());
        Assert.Equal("{}", auditLog.AfterValues);
    }

    private static MaintenanceServiceEntity CreateService()
    {
        var service = new MaintenanceServiceEntity(
            "Manutenção preventiva",
            "Revisão periódica do equipamento",
            100,
            MaintenanceServiceCategories.ManutencaoPreventiva);
        typeof(MaintenanceServiceEntity)
            .GetProperty(nameof(MaintenanceServiceEntity.Id))!
            .SetValue(service, 7);
        return service;
    }
}
