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

public enum RunnerMode
{
    Production,
    Test
}

public enum RunnerStatus
{
    Online,
    Busy,
    Degraded,
    Offline
}

public enum RunnerActivationState
{
    Active,
    PendingActivation,
    Revoked
}

public enum ContributorRole
{
    Owner,
    Editor,
    Viewer
}

public enum InvitationStatus
{
    Pending,
    Expired,
    Revoked
}

public enum ApiDiffChangeType
{
    Added,
    Modified,
    Breaking,
    Unchanged
}

public enum AssetChangeDecision
{
    Pending,
    Approved,
    Skipped
}

public sealed class AssetFolderModel
{
    public string Id { get; set; } = string.Empty;
    public AssetKind Kind { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class StudioAsset
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public AssetKind Kind { get; set; }
    public string? FolderId { get; set; }
    public int PublishedVersionNumber { get; set; } = 1;
    public string Version { get; set; } = "v1";
    public string? DraftVersion { get; set; }
    public List<string> PublishedVersions { get; set; } = ["v1"];
    public AssetLifecycle Lifecycle { get; set; } = AssetLifecycle.Published;
    public string ModifiedBy { get; set; } = "Vahid R.";
    public string ModifiedAt { get; set; } = "Just now";
    public string Summary { get; set; } = string.Empty;
    public string SchemaNamespace { get; set; } = string.Empty;
    public string XmlContent { get; set; } = string.Empty;
    public string PublishedXmlContent { get; set; } = string.Empty;

    public string FileName => $"{Name}{Extension}";
    public bool SupportsMultipleVersions => Kind == AssetKind.Bpmn;
    // Publication lifecycle is separate from unsaved editor changes tracked by CommandManager.
    public bool IsDraft => Lifecycle != AssetLifecycle.Published;
    public string VersionBadge => Lifecycle switch
    {
        AssetLifecycle.DraftNew => "Draft",
        AssetLifecycle.Draft => Kind == AssetKind.Bpmn
            ? $"{Version} + Draft"
            : "v1 + Draft",
        _ => Version
    };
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
    public List<string> SchemaChanges { get; set; } = [];
    public bool SelectedForUpgrade { get; set; } = true;
}

public sealed class ApiParameterSpec
{
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = "Path";
    public string Type { get; set; } = "string";
    public bool Required { get; set; }
    public string Description { get; set; } = string.Empty;
}

public sealed class ApiOperationSpec
{
    public string OperationId { get; set; } = string.Empty;
    public string Method { get; set; } = "GET";
    public string Path { get; set; } = string.Empty;
    public string Tag { get; set; } = "General";
    public string Summary { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string AuthScheme { get; set; } = "OAuth2ClientCredentials";
    public string DefaultDcnName { get; set; } = string.Empty;
    public string DefaultUinName { get; set; } = string.Empty;
    public List<ApiParameterSpec> Parameters { get; set; } = [];
    public string RequestSchemaJson { get; set; } = string.Empty;
    public string ResponseSchemaJson { get; set; } = string.Empty;
    public List<string> LinkedAssets { get; set; } = [];
}

public sealed class ApiImpactedAssetChange
{
    public string Id { get; set; } = string.Empty;
    public string AssetFileName { get; set; } = string.Empty;
    public AssetKind Kind { get; set; } = AssetKind.Dcn;
    public string Severity { get; set; } = "Review Required";
    public string Summary { get; set; } = string.Empty;
    public string TriggeringEndpoint { get; set; } = string.Empty;
    public int AddedLines { get; set; }
    public int ModifiedLines { get; set; }
    public string BeforeXml { get; set; } = string.Empty;
    public string AfterXml { get; set; } = string.Empty;
    public AssetChangeDecision Decision { get; set; } = AssetChangeDecision.Pending;
}

public sealed class ApiUpgradeSummary
{
    public string IntegrationName { get; set; } = string.Empty;
    public string FromVersion { get; set; } = string.Empty;
    public string ToVersion { get; set; } = string.Empty;
    public string CompletedAt { get; set; } = DateTime.Now.ToString("HH:mm:ss");
    public List<string> UpdatedAssetFiles { get; set; } = [];
    public List<string> SkippedAssetFiles { get; set; } = [];
    public int BreakingChangesResolved { get; set; }
}

public sealed class ApiIntegrationModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string SourceUrl { get; set; } = string.Empty;
    public string AuthScheme { get; set; } = "OAuth2 Client Credentials";
    public string CurrentVersion { get; set; } = string.Empty;
    public string AvailableVersion { get; set; } = string.Empty;
    public bool HasPendingUpgrade { get; set; }
    public string SpecFormat { get; set; } = "OpenAPI 3.1";
    public string ImportedAt { get; set; } = "3 days ago";
    public string LastCheckedAt { get; set; } = "5 mins ago";
    public string SpecHash { get; set; } = "sha256:8f41c2...9a0d";
    public List<string> UpdateReleaseNotes { get; set; } = [];
    public List<ApiOperationSpec> Operations { get; set; } = [];
    public List<ApiEndpointDiff> Diffs { get; set; } = [];
    public List<ApiImpactedAssetChange> ImpactedAssets { get; set; } = [];
    public ApiUpgradeSummary? LastUpgradeSummary { get; set; }
}

public sealed class RunnerSyncEvent
{
    public string Timestamp { get; set; } = string.Empty;
    public string ProjectName { get; set; } = string.Empty;
    public string Status { get; set; } = "Synced";
    public int AssetsCount { get; set; }
    public int DurationMs { get; set; }
    public string Message { get; set; } = string.Empty;
}

public sealed class RunnerNodeModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public RunnerMode Mode { get; set; } = RunnerMode.Production;
    public string Environment { get; set; } = "Production Runner";
    public string Version { get; set; } = "2.8.4";
    public RunnerStatus Status { get; set; } = RunnerStatus.Online;
    public RunnerActivationState ActivationState { get; set; } = RunnerActivationState.Active;
    public string PrimaryEndpoint { get; set; } = string.Empty;
    public string ApiKeyPrefix { get; set; } = "puya_rk_live_9f2a";
    public string ApiKeyCreatedAt { get; set; } = "14 days ago";
    public string PublicKeyFingerprint { get; set; } = "SHA256:9f84:c2a1:4e7b:d011";
    public string SyncStatus { get; set; } = "Synced";
    public string LastSyncAt { get; set; } = "4 mins ago";
    public int ActiveFlows { get; set; }
    public int CpuPercent { get; set; }
    public int MemoryPercent { get; set; }
    public string LastHeartbeat { get; set; } = "2s ago";
    public List<string> AssignedProjects { get; set; } = [];
    public List<RunnerSyncEvent> SyncHistory { get; set; } = [];

    public string ModeLabel => Mode == RunnerMode.Production ? "Production Runner" : "Test Runner";
    public bool ReceivesDrafts => Mode == RunnerMode.Test;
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
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string PolicyName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string Permissions { get; set; } = string.Empty;
    public string Effect { get; set; } = "Allow";
    public string ConditionExpression { get; set; } = string.Empty;
    public bool Inherited { get; set; }
    public bool IsEnabled { get; set; } = true;
}

public sealed class DiscoveryCatalogEntry
{
    public string ServiceKey { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Category { get; set; } = "External Service";
    public string Protocol { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public string Visibility { get; set; } = "Authenticated";
    public string Version { get; set; } = "v1";
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Healthy";
}

public sealed class ProjectContributorModel
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public ContributorRole Role { get; set; } = ContributorRole.Editor;
    public string Department { get; set; } = string.Empty;
    public string JoinedAt { get; set; } = "2 months ago";
    public string LastActive { get; set; } = "Online now";
}

public sealed class ProjectInvitationModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public ContributorRole Role { get; set; } = ContributorRole.Editor;
    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
    public string InvitedBy { get; set; } = "A. Rahimi";
    public string SentAt { get; set; } = "Just now";
    public string ExpiresIn { get; set; } = "7 days";
}

public enum StudioAppSection
{
    Projects,
    Runners,
    Workspace,
    Invitation
}

public enum InvitationFlowState
{
    Landing,
    SignIn,
    CreateAccount,
    AuthenticatedConfirmation,
    Confirmed,
    Expired,
    Revoked,
    AlreadyAccepted,
    EmailMismatch
}

public sealed class UinControlInspectorModel
{
    [Category("Identity")]
    [DisplayName("Control ID")]
    [ReadOnly(true)]
    public string ControlId { get; set; } = string.Empty;

    [Category("Identity")]
    [DisplayName("Control Type")]
    [ReadOnly(true)]
    public string ControlType { get; set; } = "TextField";

    [Category("Identity")]
    [DisplayName("Section")]
    public string SectionTitle { get; set; } = "Request Metadata";

    [Category("Content")]
    [DisplayName("Label")]
    public string Label { get; set; } = string.Empty;

    [Category("Content")]
    [DisplayName("Placeholder")]
    public string Placeholder { get; set; } = string.Empty;

    [Category("Content")]
    [DisplayName("Options / Source")]
    public string OptionsOrSource { get; set; } = string.Empty;

    [Category("Data Binding")]
    [DisplayName("Binding Path")]
    public string BindingPath { get; set; } = string.Empty;

    [Category("Data Binding")]
    [DisplayName("Column Span (1-2)")]
    public int ColumnSpan { get; set; } = 1;

    [Category("Validation & State")]
    [DisplayName("Required")]
    public bool Required { get; set; }

    [Category("Validation & State")]
    [DisplayName("Read Only")]
    public bool ReadOnly { get; set; }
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
