using System.ComponentModel;

namespace Bluent.PuyaStudio.Models;

public enum AssetKind
{
    Bpmn,
    Uin,
    Dcn
}

public enum AssetLifecycle
{
    Published,
    Draft,
    DraftNew
}

public enum BpmnNodeKind
{
    StartEvent,
    UserTask,
    ServiceTask,
    ExclusiveGateway,
    EndEvent
}

public enum DcnAuthType
{
    BearerToken,
    OAuth2ClientCredentials,
    ApiKeyHeader,
    MutualTls
}

public enum RunnerStatus
{
    Online,
    Busy,
    Degraded,
    Offline
}

public enum ApiDiffChangeType
{
    Added,
    Modified,
    Breaking,
    Unchanged
}

public sealed class StudioAsset
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public AssetKind Kind { get; set; }
    public string Version { get; set; } = "v1";
    public string? DraftVersion { get; set; }
    public AssetLifecycle Lifecycle { get; set; } = AssetLifecycle.Published;
    public string ModifiedBy { get; set; } = "Vahid R.";
    public string ModifiedAt { get; set; } = "Just now";
    public string Summary { get; set; } = string.Empty;
    public string SchemaNamespace { get; set; } = string.Empty;
    public string XmlContent { get; set; } = string.Empty;
    public string PublishedXmlContent { get; set; } = string.Empty;

    public string FileName => $"{Name}{Extension}";
    // Publication lifecycle is separate from unsaved editor changes tracked by CommandManager.
    public bool IsDraft => Lifecycle != AssetLifecycle.Published;
    public string VersionBadge => DraftVersion is not null ? $"{Version} → {DraftVersion}" : Version;
}

public sealed class BpmnNodeInspectorModel
{
    [Category("Identity")]
    [DisplayName("Element ID")]
    [ReadOnly(true)]
    public string ElementId { get; set; } = string.Empty;

    [Category("Identity")]
    [DisplayName("Name")]
    public string Name { get; set; } = string.Empty;

    [Category("Identity")]
    [DisplayName("Element Type")]
    public BpmnNodeKind NodeKind { get; set; } = BpmnNodeKind.UserTask;

    [Category("Execution")]
    [DisplayName("Assignee / Role")]
    public string Assignee { get; set; } = "procurement.approvers";

    [Category("Execution")]
    [DisplayName("Bound Form (.uin)")]
    public string BoundForm { get; set; } = "PurchaseRequest.uin";

    [Category("Execution")]
    [DisplayName("Bound Connector (.dcn)")]
    public string BoundConnector { get; set; } = "SupplierApi.dcn";

    [Category("Execution")]
    [DisplayName("Timeout (Hours)")]
    public int TimeoutHours { get; set; } = 24;

    [Category("Execution")]
    [DisplayName("Async Continuation")]
    public bool AsyncBefore { get; set; } = true;

    [Category("Governance")]
    [DisplayName("Audit Trail")]
    public bool AuditEnabled { get; set; } = true;

    [Category("Governance")]
    [DisplayName("Documentation")]
    public string Documentation { get; set; } = string.Empty;
}

public sealed class DcnFieldInspectorModel
{
    [Category("Endpoint")]
    [DisplayName("Operation ID")]
    [ReadOnly(true)]
    public string OperationId { get; set; } = string.Empty;

    [Category("Endpoint")]
    [DisplayName("Name")]
    public string Name { get; set; } = string.Empty;

    [Category("Endpoint")]
    [DisplayName("HTTP Method")]
    public string HttpMethod { get; set; } = "GET";

    [Category("Endpoint")]
    [DisplayName("Path Template")]
    public string PathTemplate { get; set; } = "/v1/suppliers/{supplierId}";

    [Category("Security")]
    [DisplayName("Authentication")]
    public DcnAuthType AuthType { get; set; } = DcnAuthType.OAuth2ClientCredentials;

    [Category("Resilience")]
    [DisplayName("Timeout (ms)")]
    public int TimeoutMs { get; set; } = 5000;

    [Category("Resilience")]
    [DisplayName("Retry Count")]
    public int RetryCount { get; set; } = 3;

    [Category("Resilience")]
    [DisplayName("Cache Response")]
    public bool EnableCache { get; set; } = true;

    [Category("Mapping")]
    [DisplayName("Target Entity")]
    public string TargetEntity { get; set; } = "SupplierProfile";
}

public sealed class ProjectPropertiesModel
{
    [Category("General")]
    [DisplayName("Project Name")]
    public string ProjectName { get; set; } = "Procurement Portal";

    [Category("General")]
    [DisplayName("Project Slug")]
    [ReadOnly(true)]
    public string Slug { get; set; } = "procurement-portal";

    [Category("General")]
    [DisplayName("Release Channel")]
    public string ReleaseChannel { get; set; } = "Production";

    [Category("Runtime")]
    [DisplayName("Default Runner Pool")]
    public string DefaultRunnerPool { get; set; } = "Production Runner";

    [Category("Runtime")]
    [DisplayName("UI Schema Version")]
    [ReadOnly(true)]
    public string UiSchemaVersion { get; set; } = "2025/04 (Phase 1 XML)";

    [Category("Runtime")]
    [DisplayName("Strict Schema Validation")]
    public bool StrictValidation { get; set; } = true;

    [Category("Governance")]
    [DisplayName("Require Approval on Publish")]
    public bool RequirePublishApproval { get; set; } = false;

    [Category("Governance")]
    [DisplayName("Retention Days")]
    public int AuditRetentionDays { get; set; } = 90;
}

public sealed class ApiEndpointDiff
{
    public string Method { get; set; } = "GET";
    public string Path { get; set; } = string.Empty;
    public ApiDiffChangeType ChangeType { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string ImpactedAsset { get; set; } = string.Empty;
    public bool SelectedForUpgrade { get; set; } = true;
}

public sealed class ApiIntegrationModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string CurrentVersion { get; set; } = string.Empty;
    public string AvailableVersion { get; set; } = string.Empty;
    public bool HasPendingUpgrade { get; set; }
    public string SpecFormat { get; set; } = "OpenAPI 3.1";
    public List<ApiEndpointDiff> Diffs { get; set; } = [];
}

public sealed class RunnerNodeModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string Environment { get; set; } = string.Empty;
    public string Version { get; set; } = "2.8.4";
    public RunnerStatus Status { get; set; } = RunnerStatus.Online;
    public int ActiveFlows { get; set; }
    public int CpuPercent { get; set; }
    public int MemoryPercent { get; set; }
    public string LastHeartbeat { get; set; } = "2s ago";
}

public sealed class WorkbenchProblem
{
    public string Severity { get; set; } = "Warning";
    public string Code { get; set; } = string.Empty;
    public string AssetFile { get; set; } = string.Empty;
    public int Line { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class ConsoleLogEntry
{
    public string Timestamp { get; set; } = DateTime.Now.ToString("HH:mm:ss");
    public string Source { get; set; } = "Studio";
    public string Level { get; set; } = "INFO";
    public string Message { get; set; } = string.Empty;
}

public sealed class AccessPolicyRule
{
    public string Role { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string Permissions { get; set; } = string.Empty;
    public bool Inherited { get; set; }
}

public sealed class DiscoveryCatalogEntry
{
    public string ServiceKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Protocol { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public string Status { get; set; } = "Healthy";
}
public enum StudioAppSection
{
    Projects,
    Runners,
    Workspace
}

public sealed class StudioProjectModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Owner { get; set; } = "A. Rahimi";
    public string LastModified { get; set; } = "Just now";
    public int Members { get; set; } = 1;
    public bool IsStarred { get; set; }
    public bool RecentlyOpened { get; set; }
}
