using System.Text.Json;
using System.Text.Json.Serialization;
using SagaAudit.Mcp;

var auditService = new SagaAuditService();
await auditService.StartAsync();
