namespace WillianSuporte.Domain.Entities
{
    public class MaintenanceServiceAuditLog
    {
        private MaintenanceServiceAuditLog() { }

        public int Id { get; private set; }
        public int MaintenanceServiceId { get; private set; }
        public Guid ChangedByUserId { get; private set; }
        public string Action { get; private set; } = string.Empty;
        public string BeforeValues { get; private set; } = string.Empty;
        public string AfterValues { get; private set; } = string.Empty;
        public DateTime ChangedAt { get; private set; }

        public MaintenanceServiceAuditLog(
            int maintenanceServiceId,
            Guid changedByUserId,
            string action,
            string beforeValues,
            string afterValues)
        {
            MaintenanceServiceId = maintenanceServiceId;
            ChangedByUserId = changedByUserId;
            Action = action;
            BeforeValues = beforeValues;
            AfterValues = afterValues;
            ChangedAt = DateTime.UtcNow;
        }
    }
}
