using Bluent.Core;
using Bluent.PuyaStudio.Models;

namespace Bluent.PuyaStudio.Services;

public sealed class StudioStateService
{
    public event Action? StateChanged;

    public string CurrentUserId { get; set; } = "a-rahimi";
    public string CurrentUserDisplayName { get; set; } = "A. Rahimi";

    public ProjectPropertiesModel ProjectProperties { get; } = new();
    public List<StudioProjectModel> Projects { get; } = [];
    public StudioAppSection CurrentSection { get; private set; } = StudioAppSection.Projects;
    public StudioProjectModel? ActiveProject { get; private set; }
    public string? SelectedRunnerId { get; private set; }
    public InvitationFlowState ActiveInvitationState { get; private set; } = InvitationFlowState.Landing;
    public string ActiveInvitationEmail { get; private set; } = "m.hosseini@puyastudio.dev";
    public ContributorRole ActiveInvitationRole { get; private set; } = ContributorRole.Editor;
    public string ActiveInvitationProjectName { get; private set; } = "Order Management";
    public List<AssetFolderModel> Folders { get; } = [];
    public List<StudioAsset> Assets { get; } = [];
    public List<RunnerNodeModel> Runners { get; } = [];
    public List<ApiIntegrationModel> ApiIntegrations { get; } = [];
    public List<WorkbenchProblem> Problems { get; } = [];
    public List<ConsoleLogEntry> ConsoleLogs { get; } = [];
    public List<AccessPolicyRule> AccessPolicies { get; } = [];
    public List<DiscoveryCatalogEntry> DiscoveryCatalog { get; } = [];
    public List<ProjectContributorModel> Contributors { get; } = [];
    public List<ProjectInvitationModel> Invitations { get; } = [];

    public string? ActiveAssetId { get; private set; }
    public object? SelectedInspectorObject { get; private set; }
    public string InspectorTitle { get; private set; } = "Project Properties";
    public string InspectorSubtitle { get; private set; } = "procurement-portal";
    public CommandManager? ActiveInspectorCommandManager { get; private set; }
    public bool IsDarkTheme { get; set; }

    public StudioStateService()
    {
        SeedData();
        SelectedInspectorObject = ProjectProperties;
    }

    public IEnumerable<StudioAsset> PendingAssets => Assets.Where(a => a.IsDraft);
    public int PendingCount => Assets.Count(a => a.IsDraft);
    public int OnlineRunnerCount => Runners.Count(r => r.Status is RunnerStatus.Online or RunnerStatus.Busy);
    public RunnerNodeModel? SelectedRunner => SelectedRunnerId is null ? null : Runners.FirstOrDefault(r => r.Id == SelectedRunnerId);

    public StudioAsset? GetAsset(string id) => Assets.FirstOrDefault(a => a.Id == id);
    public RunnerNodeModel? GetRunner(string id) => Runners.FirstOrDefault(r => r.Id == id);

    public void NavigateToSection(StudioAppSection section)
    {
        CurrentSection = section;
        if (section == StudioAppSection.Projects)
        {
            ActiveAssetId = null;
            SelectedRunnerId = null;
        }
        else if (section != StudioAppSection.Runners)
        {
            SelectedRunnerId = null;
        }
        NotifyChanged();
    }

    public void OpenInvitationFlow(InvitationFlowState state = InvitationFlowState.Landing, string? email = null, ContributorRole? role = null, string? projectName = null)
    {
        ActiveInvitationState = state;
        if (!string.IsNullOrWhiteSpace(email)) ActiveInvitationEmail = email.Trim();
        if (role.HasValue) ActiveInvitationRole = role.Value;
        if (!string.IsNullOrWhiteSpace(projectName)) ActiveInvitationProjectName = projectName.Trim();
        else ActiveInvitationProjectName = ActiveProject?.Name ?? "Order Management";
        CurrentSection = StudioAppSection.Invitation;
        NotifyChanged();
    }

    public void SetInvitationFlowState(InvitationFlowState state)
    {
        ActiveInvitationState = state;
        NotifyChanged();
    }

    public void CompleteInvitationAcceptance(string displayName, string email, ContributorRole role)
    {
        var cleanEmail = email.Trim();
        if (!Contributors.Any(c => string.Equals(c.Email, cleanEmail, StringComparison.OrdinalIgnoreCase)))
        {
            Contributors.Add(new ProjectContributorModel
            {
                Id = $"contrib-{Guid.NewGuid().ToString("N")[..6]}",
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? cleanEmail.Split('@')[0] : displayName.Trim(),
                Email = cleanEmail,
                Role = role,
                Department = "Collaborator",
                JoinedAt = "Just now",
                LastActive = "Online now"
            });
            if (ActiveProject is not null) ActiveProject.Members++;
        }

        Invitations.RemoveAll(i => string.Equals(i.Email, cleanEmail, StringComparison.OrdinalIgnoreCase));
        ActiveInvitationState = InvitationFlowState.Confirmed;
        AddConsoleLog("Contributors", "INFO", $"{displayName} ({cleanEmail}) accepted invitation as {role} for '{ActiveInvitationProjectName}'.");
        NotifyChanged();
    }

    public void SelectRunner(string? runnerId)
    {
        SelectedRunnerId = runnerId;
        if (runnerId is not null)
        {
            CurrentSection = StudioAppSection.Runners;
        }
        NotifyChanged();
    }

    public void OpenProject(StudioProjectModel project)
    {
        ActiveProject = project;
        project.RecentlyOpened = true;
        project.LastModified = "Just now";
        ProjectProperties.ProjectName = project.Name;
        ProjectProperties.Slug = project.Slug;
        CurrentSection = StudioAppSection.Workspace;
        SelectedRunnerId = null;
        AddConsoleLog("Workspace", "INFO", $"Opened project '{project.Name}' ({project.Slug}).");
        NotifyChanged();
    }

    public StudioProjectModel CreateProject(string name, string description)
    {
        var trimmed = name.Trim();
        var slug = new string(trimmed.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        while (slug.Contains("--", StringComparison.Ordinal))
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        if (string.IsNullOrWhiteSpace(slug))
            slug = $"project-{Guid.NewGuid().ToString("N")[..6]}";

        var project = new StudioProjectModel
        {
            Id = $"proj-{Guid.NewGuid().ToString("N")[..6]}",
            Name = trimmed,
            Slug = slug,
            Description = string.IsNullOrWhiteSpace(description)
                ? "BPMN flows, user interfaces, and data connectors workspace."
                : description.Trim(),
            Owner = CurrentUserDisplayName,
            LastModified = "Just now",
            Members = 1,
            IsStarred = false,
            RecentlyOpened = true
        };

        Projects.Insert(0, project);
        AddConsoleLog("Projects", "INFO", $"Created project '{project.Name}' ({project.Slug}).");
        NotifyChanged();
        return project;
    }

    public void ToggleProjectStar(string projectId)
    {
        var project = Projects.FirstOrDefault(p => p.Id == projectId);
        if (project is null) return;
        project.IsStarred = !project.IsStarred;
        NotifyChanged();
    }

    public void SetActiveAsset(string? assetId)
    {
        ActiveAssetId = assetId;
        NotifyChanged();
    }

    public void SelectInspector(object? model, string title, string subtitle, CommandManager? commandManager = null)
    {
        SelectedInspectorObject = model ?? ProjectProperties;
        InspectorTitle = model is null ? "Project Properties" : title;
        InspectorSubtitle = model is null ? ProjectProperties.Slug : subtitle;
        ActiveInspectorCommandManager = commandManager;
        NotifyChanged();
    }

    public void UpdateAssetXml(string assetId, string newXml)
    {
        var asset = GetAsset(assetId);
        if (asset is null) return;

        asset.XmlContent = newXml;
        if (asset.Lifecycle == AssetLifecycle.Published)
        {
            asset.Lifecycle = AssetLifecycle.Draft;
            asset.DraftVersion = asset.Kind == AssetKind.Bpmn
                ? IncrementVersion(asset.Version)
                : "Draft";
        }

        asset.ModifiedAt = "Just now";
        AddConsoleLog("Editor", "INFO", $"Updated draft buffer for {asset.FileName}.");
        NotifyChanged();
    }

    public void PublishAsset(string assetId)
    {
        var asset = GetAsset(assetId);
        if (asset is null) return;

        ApplyPublishToAsset(asset);
        AddConsoleLog("Publish", "INFO", $"Published {asset.FileName} ({asset.Version}). Production runners will sync published versions; Test runners sync all versions + drafts.");
        NotifyChanged();
    }

    public void RevertAsset(string assetId)
    {
        var asset = GetAsset(assetId);
        if (asset is null) return;

        if (asset.Lifecycle == AssetLifecycle.DraftNew)
        {
            Assets.Remove(asset);
            AddConsoleLog("Drafts", "WARN", $"Discarded new draft asset {asset.FileName}.");
        }
        else
        {
            asset.XmlContent = asset.PublishedXmlContent;
            asset.DraftVersion = null;
            asset.Lifecycle = AssetLifecycle.Published;
            asset.ModifiedAt = "Reverted";
            AddConsoleLog("Drafts", "WARN", $"Reverted {asset.FileName} back to published {asset.Version}.");
        }

        NotifyChanged();
    }

    public void PublishAllDrafts()
    {
        var drafts = PendingAssets.ToList();
        foreach (var asset in drafts)
        {
            ApplyPublishToAsset(asset);
        }

        AddConsoleLog("Publish", "INFO", $"Published {drafts.Count} pending asset(s) to {ProjectProperties.DefaultRunnerPool}.");
        NotifyChanged();
    }

    public (bool Success, string? Error) RenameAsset(string assetId, string newName)
    {
        var asset = GetAsset(assetId);
        if (asset is null) return (false, "Asset not found.");

        var cleanName = new string(newName.Trim().Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-').ToArray());
        if (string.IsNullOrWhiteSpace(cleanName))
            return (false, "Enter a valid asset name using letters, numbers, underscores, or hyphens.");

        var candidateFileName = $"{cleanName}{asset.Extension}";
        if (Assets.Any(a => a.Id != asset.Id && string.Equals(a.FileName, candidateFileName, StringComparison.OrdinalIgnoreCase)))
            return (false, $"An asset named '{candidateFileName}' already exists in this project.");

        var oldFileName = asset.FileName;
        asset.Name = cleanName;
        asset.ModifiedAt = "Renamed just now";
        foreach (var problem in Problems.Where(p => string.Equals(p.AssetFile, oldFileName, StringComparison.OrdinalIgnoreCase)))
        {
            problem.AssetFile = asset.FileName;
        }

        AddConsoleLog("Explorer", "INFO", $"Renamed asset '{oldFileName}' to '{asset.FileName}'.");
        NotifyChanged();
        return (true, null);
    }

    public void DeleteAsset(string assetId)
    {
        var asset = GetAsset(assetId);
        if (asset is null) return;

        var fileName = asset.FileName;
        Assets.Remove(asset);
        Problems.RemoveAll(p => string.Equals(p.AssetFile, fileName, StringComparison.OrdinalIgnoreCase));
        if (ActiveAssetId == assetId)
            ActiveAssetId = null;

        AddConsoleLog("Explorer", "WARN", $"Deleted asset '{fileName}' from {ProjectProperties.ProjectName}.");
        NotifyChanged();
    }

    public AssetFolderModel? GetFolder(string? folderId) =>
        string.IsNullOrWhiteSpace(folderId) ? null : Folders.FirstOrDefault(f => f.Id == folderId);

    public IReadOnlyList<AssetFolderModel> GetFolders(AssetKind kind) =>
        Folders.Where(f => f.Kind == kind).OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase).ToList();

    public (AssetFolderModel? Folder, string? Error) CreateFolder(AssetKind kind, string name)
    {
        var trimmed = name.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return (null, "Folder name is required.");

        if (Folders.Any(f => f.Kind == kind && string.Equals(f.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
            return (null, $"A folder named '{trimmed}' already exists in this category.");

        var folder = new AssetFolderModel
        {
            Id = $"folder-{kind.ToString().ToLowerInvariant()}-{Guid.NewGuid().ToString("N")[..6]}",
            Kind = kind,
            Name = trimmed
        };

        Folders.Add(folder);
        AddConsoleLog("Explorer", "INFO", $"Created folder '{folder.Name}' under {kind.ToString().ToUpperInvariant()} assets.");
        NotifyChanged();
        return (folder, null);
    }

    public (bool Success, string? Error) RenameFolder(string folderId, string newName)
    {
        var folder = GetFolder(folderId);
        if (folder is null) return (false, "Folder not found.");

        var trimmed = newName.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return (false, "Folder name is required.");

        if (Folders.Any(f => f.Id != folder.Id && f.Kind == folder.Kind && string.Equals(f.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
            return (false, $"A folder named '{trimmed}' already exists in this category.");

        var oldName = folder.Name;
        folder.Name = trimmed;
        AddConsoleLog("Explorer", "INFO", $"Renamed folder '{oldName}' to '{folder.Name}'.");
        NotifyChanged();
        return (true, null);
    }

    public void DeleteFolder(string folderId)
    {
        var folder = GetFolder(folderId);
        if (folder is null) return;

        var movedCount = 0;
        foreach (var asset in Assets.Where(a => a.FolderId == folder.Id))
        {
            asset.FolderId = null;
            movedCount++;
        }

        Folders.Remove(folder);
        AddConsoleLog("Explorer", "WARN", $"Removed folder '{folder.Name}' ({movedCount} asset(s) moved to category root).");
        NotifyChanged();
    }

    public (bool Success, string? Error, string TargetName) MoveAssetToFolder(string assetId, string? targetFolderId)
    {
        var asset = GetAsset(assetId);
        if (asset is null) return (false, "Asset not found.", string.Empty);

        if (string.IsNullOrWhiteSpace(targetFolderId))
        {
            if (asset.FolderId is null) return (false, "Asset is already in the category root.", "Root");
            asset.FolderId = null;
            AddConsoleLog("Explorer", "INFO", $"Moved '{asset.FileName}' to {asset.Kind.ToString().ToUpperInvariant()} root.");
            NotifyChanged();
            return (true, null, $"{asset.Kind.ToString().ToUpperInvariant()} root");
        }

        var folder = GetFolder(targetFolderId);
        if (folder is null) return (false, "Target folder not found.", string.Empty);
        if (folder.Kind != asset.Kind)
            return (false, $"Cannot move a {asset.Extension} file into a {folder.Kind.ToString().ToUpperInvariant()} folder.", string.Empty);
        if (asset.FolderId == folder.Id)
            return (false, $"'{asset.FileName}' is already inside '{folder.Name}'.", folder.Name);

        asset.FolderId = folder.Id;
        AddConsoleLog("Explorer", "INFO", $"Moved '{asset.FileName}' to folder '{folder.Name}'.");
        NotifyChanged();
        return (true, null, folder.Name);
    }

    private static void ApplyPublishToAsset(StudioAsset asset)
    {
        if (asset.Kind == AssetKind.Bpmn)
        {
            asset.PublishedVersionNumber = asset.Lifecycle == AssetLifecycle.DraftNew
                ? 1
                : Math.Max(1, asset.PublishedVersionNumber + 1);
            asset.Version = $"v{asset.PublishedVersionNumber}";
            if (!asset.PublishedVersions.Contains(asset.Version))
                asset.PublishedVersions.Add(asset.Version);
        }
        else
        {
            // Non-BPMN assets (.uin, .dcn) have only v1 (published) + Draft.
            asset.PublishedVersionNumber = 1;
            asset.Version = "v1";
            asset.PublishedVersions = ["v1"];
        }

        asset.DraftVersion = null;
        asset.PublishedXmlContent = asset.XmlContent;
        asset.Lifecycle = AssetLifecycle.Published;
        asset.ModifiedAt = "Published just now";
    }

    public StudioAsset CreateAsset(string name, AssetKind kind, string summary, string? folderId = null)
    {
        var cleanName = new string(name.Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-').ToArray());
        if (string.IsNullOrWhiteSpace(cleanName))
            cleanName = kind switch { AssetKind.Bpmn => "NewProcess", AssetKind.Uin => "NewForm", _ => "NewConnector" };

        var ext = kind switch
        {
            AssetKind.Bpmn => ".bpmn",
            AssetKind.Uin => ".uin",
            _ => ".dcn"
        };

        var id = $"{kind.ToString().ToLowerInvariant()}-{cleanName.ToLowerInvariant()}-{Guid.NewGuid().ToString("N")[..4]}";
        var xml = kind switch
        {
            AssetKind.Bpmn => $"""
<?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" id="Defs_{cleanName}">
  <bpmn:process id="Process_{cleanName}" name="{cleanName}" isExecutable="true">
    <bpmn:startEvent id="Start_1" name="Triggered" />
    <bpmn:userTask id="Task_1" name="Review Request" />
    <bpmn:endEvent id="End_1" name="Completed" />
    <bpmn:sequenceFlow id="Flow_1" sourceRef="Start_1" targetRef="Task_1" />
    <bpmn:sequenceFlow id="Flow_2" sourceRef="Task_1" targetRef="End_1" />
  </bpmn:process>
</bpmn:definitions>
""",
            AssetKind.Uin => $"""
<?xml version="1.0" encoding="UTF-8"?>
<Page xmlns="http://schemas.puya.studio/ui/2025/04" Title="{cleanName}">
  <Section Title="Details">
    <TextField Binding="RequestTitle" Label="Title" Required="true" />
    <NumericField Binding="Amount" Label="Amount (USD)" Min="0" />
  </Section>
  <Actions>
    <Button Text="Submit" Appearance="Primary" Action="CompleteTask" />
  </Actions>
</Page>
""",
            _ => $$"""
<?xml version="1.0" encoding="UTF-8"?>
<DataConnector xmlns="http://schemas.puya.studio/dcn/2025/04" Name="{{cleanName}}" Protocol="REST">
  <Connection BaseUrl="https://api.internal.example.com" Auth="OAuth2ClientCredentials" />
  <Operation Id="GetItem" Method="GET" Path="/v1/items/{id}" TimeoutMs="5000" />
</DataConnector>
"""
        };

        var asset = new StudioAsset
        {
            Id = id,
            Name = cleanName,
            Extension = ext,
            Kind = kind,
            FolderId = (!string.IsNullOrWhiteSpace(folderId) && GetFolder(folderId)?.Kind == kind) ? folderId : null,
            PublishedVersionNumber = 0,
            Version = "Draft",
            DraftVersion = "Draft",
            PublishedVersions = [],
            Lifecycle = AssetLifecycle.DraftNew,
            ModifiedBy = "Vahid R.",
            ModifiedAt = "Created just now",
            Summary = string.IsNullOrWhiteSpace(summary) ? $"Draft {ext} asset" : summary,
            SchemaNamespace = kind == AssetKind.Uin ? "http://schemas.puya.studio/ui/2025/04" : "http://schemas.puya.studio/2025/04",
            XmlContent = xml,
            PublishedXmlContent = xml
        };

        Assets.Add(asset);
        AddConsoleLog("Explorer", "INFO", $"Created new draft asset {asset.FileName}.");
        NotifyChanged();
        return asset;
    }

    public RunnerNodeModel RegisterRunner(string name, string region, RunnerMode mode, string? primaryEndpoint = null)
    {
        var keySuffix = Guid.NewGuid().ToString("N")[..4];
        var modeTag = mode == RunnerMode.Production ? "prod" : "test";
        var modeLabel = mode == RunnerMode.Production ? "Production Runner" : "Test Runner";
        var runner = new RunnerNodeModel
        {
            Id = $"runner-{Guid.NewGuid().ToString("N")[..6]}",
            Name = string.IsNullOrWhiteSpace(name) ? "Custom Runner" : name.Trim(),
            Region = string.IsNullOrWhiteSpace(region) ? "us-west-2" : region.Trim(),
            Mode = mode,
            Environment = modeLabel,
            Version = "2.8.4",
            Status = RunnerStatus.Online,
            ActivationState = RunnerActivationState.PendingActivation,
            PrimaryEndpoint = primaryEndpoint?.Trim() ?? string.Empty,
            ApiKeyPrefix = $"puya_rk_{modeTag}_{keySuffix}",
            ApiKeyCreatedAt = "Just now",
            PublicKeyFingerprint = "Pending first activation",
            SyncStatus = "Awaiting activation",
            LastSyncAt = "Never",
            ActiveFlows = 0,
            CpuPercent = 12,
            MemoryPercent = 28,
            LastHeartbeat = "1s ago",
            AssignedProjects = [ProjectProperties.ProjectName],
            SyncHistory =
            [
                new RunnerSyncEvent
                {
                    Timestamp = DateTime.Now.ToString("HH:mm:ss"),
                    ProjectName = ProjectProperties.ProjectName,
                    Status = "Queued",
                    AssetsCount = Assets.Count,
                    DurationMs = 0,
                    Message = mode == RunnerMode.Production
                        ? "Registered Production Runner. Will sync all published versions (drafts excluded) on activation."
                        : "Registered Test Runner. Will sync all published versions + unpublished drafts on activation."
                }
            ]
        };

        Runners.Add(runner);
        AddConsoleLog("Runners", "INFO", $"Registered {modeLabel} '{runner.Name}' ({runner.Region}).");
        NotifyChanged();
        return runner;
    }

    public void ToggleRunnerStatus(string runnerId)
    {
        var runner = Runners.FirstOrDefault(r => r.Id == runnerId);
        if (runner is null) return;

        runner.Status = runner.Status == RunnerStatus.Offline ? RunnerStatus.Online : RunnerStatus.Offline;
        runner.LastHeartbeat = runner.Status == RunnerStatus.Online ? "Just now" : "Paused by operator";
        AddConsoleLog("Runners", "INFO", $"Runner '{runner.Name}' is now {runner.Status}.");
        NotifyChanged();
    }

    public (bool Success, string? Error) UpdateRunnerEndpoint(string runnerId, string endpoint)
    {
        var runner = GetRunner(runnerId);
        if (runner is null) return (false, "Runner not found.");

        var trimmed = endpoint.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            runner.PrimaryEndpoint = string.Empty;
            AddConsoleLog("Runners", "INFO", $"Cleared primary endpoint for '{runner.Name}'.");
            NotifyChanged();
            return (true, null);
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
            return (false, "Endpoint must be an absolute URL (e.g. https://runner.corp.internal).");

        if (!string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            return (false, "Credentials, query strings, and fragments are not allowed.");

        var isHttps = string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        var isHttpLoopback = string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) && uri.IsLoopback;
        if (!isHttps && !isHttpLoopback)
            return (false, "HTTPS is required for network endpoints; HTTP is accepted only for loopback addresses.");

        runner.PrimaryEndpoint = trimmed.TrimEnd('/');
        AddConsoleLog("Runners", "INFO", $"Updated primary endpoint for '{runner.Name}' to {runner.PrimaryEndpoint}.");
        NotifyChanged();
        return (true, null);
    }

    public string RotateRunnerApiKey(string runnerId)
    {
        var runner = GetRunner(runnerId);
        if (runner is null) return string.Empty;

        var prefix = $"puya_rk_live_{Guid.NewGuid().ToString("N")[..4]}";
        var fullKey = $"{prefix}_{Guid.NewGuid().ToString("N")[..16]}";
        runner.ApiKeyPrefix = prefix;
        runner.ApiKeyCreatedAt = "Just now";
        runner.ActivationState = RunnerActivationState.Active;
        runner.PublicKeyFingerprint = $"SHA256:{Guid.NewGuid().ToString("N")[..4]}:{Guid.NewGuid().ToString("N")[..4]}:{Guid.NewGuid().ToString("N")[..4]}";
        AddConsoleLog("Runners", "WARN", $"Rotated API key & signing material for '{runner.Name}'.");
        NotifyChanged();
        return fullKey;
    }

    public void TriggerRunnerSync(string runnerId)
    {
        var runner = GetRunner(runnerId);
        if (runner is null) return;

        var projectName = runner.AssignedProjects.FirstOrDefault() ?? ProjectProperties.ProjectName;
        var publishedVersionTotal = Assets.Sum(a => a.PublishedVersions.Count);
        var draftCount = PendingCount;
        runner.ActivationState = RunnerActivationState.Active;
        runner.SyncStatus = runner.ReceivesDrafts ? "Synced (All Versions + Drafts)" : "Synced (Published Only)";
        runner.LastSyncAt = "Just now";
        runner.LastHeartbeat = "1s ago";
        if (runner.Status == RunnerStatus.Degraded)
            runner.Status = RunnerStatus.Online;

        var syncMessage = runner.ReceivesDrafts
            ? $"Synced all {publishedVersionTotal} published version(s) + {draftCount} unpublished draft(s). Runs latest/draft by default."
            : $"Synced all {publishedVersionTotal} published version(s) (latest executed by default). {draftCount} unpublished draft(s) excluded.";

        runner.SyncHistory.Insert(0, new RunnerSyncEvent
        {
            Timestamp = DateTime.Now.ToString("HH:mm:ss"),
            ProjectName = projectName,
            Status = "Synced",
            AssetsCount = runner.ReceivesDrafts ? Assets.Count : Assets.Count(a => a.PublishedVersions.Count > 0),
            DurationMs = 148,
            Message = syncMessage
        });

        AddConsoleLog("Runners", "INFO", $"Re-sync completed on {runner.ModeLabel} '{runner.Name}': {syncMessage}");
        NotifyChanged();
    }

    public void ToggleRunnerProjectAssignment(string runnerId, string projectName)
    {
        var runner = GetRunner(runnerId);
        if (runner is null) return;

        if (runner.AssignedProjects.Contains(projectName))
        {
            runner.AssignedProjects.Remove(projectName);
            AddConsoleLog("Runners", "INFO", $"Unassigned '{projectName}' from runner '{runner.Name}'.");
        }
        else
        {
            runner.AssignedProjects.Add(projectName);
            AddConsoleLog("Runners", "INFO", $"Assigned '{projectName}' to runner '{runner.Name}'.");
        }

        NotifyChanged();
    }

    public void DeleteRunner(string runnerId)
    {
        var runner = GetRunner(runnerId);
        if (runner is null) return;

        Runners.Remove(runner);
        if (SelectedRunnerId == runnerId)
            SelectedRunnerId = null;

        AddConsoleLog("Runners", "WARN", $"Removed runner '{runner.Name}'.");
        NotifyChanged();
    }

    public ProjectInvitationModel InviteContributor(string email, ContributorRole role)
    {
        var invitation = new ProjectInvitationModel
        {
            Id = $"inv-{Guid.NewGuid().ToString("N")[..6]}",
            Email = email.Trim(),
            Role = role,
            Status = InvitationStatus.Pending,
            InvitedBy = CurrentUserDisplayName,
            SentAt = "Just now",
            ExpiresIn = "7 days"
        };

        Invitations.Insert(0, invitation);
        AddConsoleLog("Contributors", "INFO", $"Sent {role} invitation to {invitation.Email}.");
        NotifyChanged();
        return invitation;
    }

    public void UpdateContributorRole(string contributorId, ContributorRole newRole)
    {
        var member = Contributors.FirstOrDefault(c => c.Id == contributorId);
        if (member is null) return;

        member.Role = newRole;
        AddConsoleLog("Contributors", "INFO", $"Changed role for {member.DisplayName} to {newRole}.");
        NotifyChanged();
    }

    public void RemoveContributor(string contributorId)
    {
        var member = Contributors.FirstOrDefault(c => c.Id == contributorId);
        if (member is null) return;

        Contributors.Remove(member);
        if (ActiveProject is not null && ActiveProject.Members > 1)
            ActiveProject.Members--;

        AddConsoleLog("Contributors", "WARN", $"Removed {member.DisplayName} ({member.Email}) from {ProjectProperties.ProjectName}.");
        NotifyChanged();
    }

    public void ResendInvitation(string invitationId)
    {
        var inv = Invitations.FirstOrDefault(i => i.Id == invitationId);
        if (inv is null) return;

        inv.Status = InvitationStatus.Pending;
        inv.SentAt = "Resent just now";
        inv.ExpiresIn = "7 days";
        AddConsoleLog("Contributors", "INFO", $"Resent invitation email to {inv.Email}.");
        NotifyChanged();
    }

    public void RevokeInvitation(string invitationId)
    {
        var inv = Invitations.FirstOrDefault(i => i.Id == invitationId);
        if (inv is null) return;

        inv.Status = InvitationStatus.Revoked;
        inv.ExpiresIn = "Revoked";
        AddConsoleLog("Contributors", "WARN", $"Revoked invitation for {inv.Email}.");
        NotifyChanged();
    }

    public DiscoveryCatalogEntry AddDiscoveryEntry(string serviceKey, string displayName, string category, string protocol, string endpoint, string visibility, string description)
    {
        var entry = new DiscoveryCatalogEntry
        {
            ServiceKey = serviceKey.Trim(),
            DisplayName = displayName.Trim(),
            Category = string.IsNullOrWhiteSpace(category) ? "External Service" : category.Trim(),
            Protocol = string.IsNullOrWhiteSpace(protocol) ? "REST / OpenAPI 3.1" : protocol.Trim(),
            Endpoint = endpoint.Trim(),
            Visibility = string.IsNullOrWhiteSpace(visibility) ? "Authenticated" : visibility.Trim(),
            Version = "v1",
            Description = description.Trim(),
            Status = "Healthy"
        };

        DiscoveryCatalog.Insert(0, entry);
        AddConsoleLog("Discovery", "INFO", $"Registered '{entry.DisplayName}' ({entry.ServiceKey}) in Discovery Catalog.");
        NotifyChanged();
        return entry;
    }

    public void RemoveDiscoveryEntry(string serviceKey)
    {
        var entry = DiscoveryCatalog.FirstOrDefault(e => e.ServiceKey == serviceKey);
        if (entry is null) return;

        DiscoveryCatalog.Remove(entry);
        AddConsoleLog("Discovery", "WARN", $"Removed '{entry.DisplayName}' from Discovery Catalog.");
        NotifyChanged();
    }

    public AccessPolicyRule AddAccessPolicy(string policyName, string role, string scope, string permissions, string effect, string conditionExpression)
    {
        var rule = new AccessPolicyRule
        {
            Id = $"pol-{Guid.NewGuid().ToString("N")[..6]}",
            PolicyName = policyName.Trim(),
            Role = role.Trim(),
            Scope = scope.Trim(),
            Permissions = permissions.Trim(),
            Effect = string.IsNullOrWhiteSpace(effect) ? "Allow" : effect.Trim(),
            ConditionExpression = conditionExpression.Trim(),
            Inherited = false,
            IsEnabled = true
        };

        AccessPolicies.Insert(0, rule);
        AddConsoleLog("Policies", "INFO", $"Added access policy '{rule.PolicyName}' for {rule.Role}.");
        NotifyChanged();
        return rule;
    }

    public void ToggleAccessPolicy(string policyId)
    {
        var rule = AccessPolicies.FirstOrDefault(p => p.Id == policyId);
        if (rule is null) return;

        rule.IsEnabled = !rule.IsEnabled;
        AddConsoleLog("Policies", "INFO", $"Policy '{rule.PolicyName}' is now {(rule.IsEnabled ? "enabled" : "disabled")}.");
        NotifyChanged();
    }

    public void RemoveAccessPolicy(string policyId)
    {
        var rule = AccessPolicies.FirstOrDefault(p => p.Id == policyId);
        if (rule is null || rule.Inherited) return;

        AccessPolicies.Remove(rule);
        AddConsoleLog("Policies", "WARN", $"Deleted project override policy '{rule.PolicyName}'.");
        NotifyChanged();
    }

    public ApiIntegrationModel? GetApiIntegration(string id) => ApiIntegrations.FirstOrDefault(a => a.Id == id);

    public ApiIntegrationModel ImportWarehouseApi()
    {
        var existing = ApiIntegrations.FirstOrDefault(a => a.Id == "api-warehouse");
        if (existing is not null)
        {
            existing.LastCheckedAt = "Just now";
            NotifyChanged();
            return existing;
        }

        var warehouse = ApiIntegrationCatalogFactory.CreateWarehouseApi();
        ApiIntegrations.Add(warehouse);
        if (!DiscoveryCatalog.Any(d => d.ServiceKey == "warehouse-api"))
        {
            DiscoveryCatalog.Insert(0, new DiscoveryCatalogEntry
            {
                ServiceKey = "warehouse-api",
                DisplayName = "Warehouse Inventory API",
                Category = "OpenAPI Integration",
                Protocol = "REST / OpenAPI 3.1",
                Endpoint = warehouse.BaseUrl,
                Visibility = "Authenticated",
                Version = warehouse.CurrentVersion,
                Description = warehouse.Description,
                Status = "Healthy"
            });
        }
        AddConsoleLog("API Sync", "INFO", $"Imported OpenAPI 3.1 spec '{warehouse.Name}' v{warehouse.CurrentVersion} ({warehouse.Operations.Count} operations).");
        NotifyChanged();
        return warehouse;
    }

    public ApiIntegrationModel ImportCustomOpenApi(string name, string version, string baseUrl, string sourceUrl, string authScheme)
    {
        var api = ApiIntegrationCatalogFactory.CreateCustomApi(name, version, baseUrl, sourceUrl, authScheme);
        ApiIntegrations.RemoveAll(a => a.Id == api.Id);
        ApiIntegrations.Add(api);
        AddConsoleLog("API Sync", "INFO", $"Imported OpenAPI 3.1 spec '{api.Name}' v{api.CurrentVersion} ({api.Operations.Count} operations).");
        NotifyChanged();
        return api;
    }

    public void RemoveApiIntegration(string integrationId)
    {
        var api = GetApiIntegration(integrationId);
        if (api is null) return;
        ApiIntegrations.Remove(api);
        AddConsoleLog("API Sync", "WARN", $"Removed API integration '{api.Name}'.");
        NotifyChanged();
    }

    public List<StudioAsset> GenerateAssetsFromApi(string integrationId, IEnumerable<(ApiOperationSpec Operation, AssetKind Kind, string AssetName)> selections)
    {
        var api = GetApiIntegration(integrationId);
        var created = new List<StudioAsset>();
        if (api is null) return created;

        foreach (var (op, kind, rawName) in selections)
        {
            var cleanName = new string(rawName.Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-').ToArray());
            if (string.IsNullOrWhiteSpace(cleanName))
                cleanName = kind == AssetKind.Dcn ? op.DefaultDcnName : op.DefaultUinName;

            var ext = kind == AssetKind.Dcn ? ".dcn" : ".uin";
            var fileName = $"{cleanName}{ext}";
            var xml = kind == AssetKind.Dcn
                ? ApiIntegrationCatalogFactory.GenerateDcnXml(api, op, cleanName)
                : ApiIntegrationCatalogFactory.GenerateUinXml(api, op, cleanName);

            var existing = Assets.FirstOrDefault(a => string.Equals(a.FileName, fileName, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                existing.XmlContent = xml;
                if (existing.Lifecycle == AssetLifecycle.Published)
                {
                    existing.Lifecycle = AssetLifecycle.Draft;
                    existing.DraftVersion = existing.Kind == AssetKind.Bpmn ? IncrementVersion(existing.Version) : "Draft";
                }
                existing.ModifiedAt = "Regenerated just now";
                created.Add(existing);
            }
            else
            {
                var asset = new StudioAsset
                {
                    Id = $"{kind.ToString().ToLowerInvariant()}-{cleanName.ToLowerInvariant()}-{Guid.NewGuid().ToString("N")[..4]}",
                    Name = cleanName,
                    Extension = ext,
                    Kind = kind,
                    Version = "v1",
                    DraftVersion = "v1",
                    Lifecycle = AssetLifecycle.DraftNew,
                    ModifiedBy = CurrentUserDisplayName,
                    ModifiedAt = "Generated just now",
                    Summary = $"Generated from {api.Name} {op.Method} {op.Path}.",
                    SchemaNamespace = kind == AssetKind.Uin ? "http://schemas.puya.studio/ui/2025/04" : "http://schemas.puya.studio/dcn/2025/04",
                    XmlContent = xml,
                    PublishedXmlContent = xml
                };
                Assets.Add(asset);
                created.Add(asset);
            }

            if (!op.LinkedAssets.Contains(fileName))
                op.LinkedAssets.Add(fileName);
        }

        if (created.Count > 0)
        {
            AddConsoleLog("CodeGen", "INFO", $"Generated {created.Count} draft asset(s) from {api.Name}: {string.Join(", ", created.Select(a => a.FileName))}.");
            NotifyChanged();
        }

        return created;
    }

    public bool CheckForApiUpdates(string integrationId)
    {
        var api = GetApiIntegration(integrationId);
        if (api is null) return false;
        api.LastCheckedAt = "Just now";
        AddConsoleLog("API Sync", "INFO", api.HasPendingUpgrade
            ? $"Update available for {api.Name}: v{api.CurrentVersion} → v{api.AvailableVersion}."
            : $"{api.Name} v{api.CurrentVersion} is already up to date.");
        NotifyChanged();
        return api.HasPendingUpgrade;
    }

    public void ResetSupplierApiUpdateState()
    {
        var idx = ApiIntegrations.FindIndex(a => a.Id == "api-supplier");
        var fresh = ApiIntegrationCatalogFactory.CreateSupplierApi(hasPendingUpgrade: true);
        if (idx >= 0) ApiIntegrations[idx] = fresh;
        else ApiIntegrations.Insert(0, fresh);

        if (!Problems.Any(p => p.Code == "DCN-204"))
        {
            Problems.Insert(0, new WorkbenchProblem
            {
                Severity = "Warning",
                Code = "DCN-204",
                AssetFile = "SupplierApi.dcn",
                Line = 4,
                Message = "OpenAPI source 'Supplier API' has a newer contract (2.4.0 → 2.5.0) ready for review."
            });
        }
        NotifyChanged();
    }

    public ApiUpgradeSummary? ApplyApiUpgrade(string integrationId)
    {
        var api = ApiIntegrations.FirstOrDefault(a => a.Id == integrationId);
        if (api is null) return null;

        var fromVersion = api.CurrentVersion;
        var toVersion = string.IsNullOrWhiteSpace(api.AvailableVersion) ? api.CurrentVersion : api.AvailableVersion;

        var updatedFiles = new List<string>();
        var skippedFiles = new List<string>();

        foreach (var impact in api.ImpactedAssets)
        {
            if (impact.Decision == AssetChangeDecision.Skipped)
            {
                skippedFiles.Add(impact.AssetFileName);
                continue;
            }

            impact.Decision = AssetChangeDecision.Approved;
            updatedFiles.Add(impact.AssetFileName);

            var existing = Assets.FirstOrDefault(a => string.Equals(a.FileName, impact.AssetFileName, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                existing.XmlContent = impact.AfterXml;
                if (existing.Lifecycle == AssetLifecycle.Published)
                {
                    existing.Lifecycle = AssetLifecycle.Draft;
                    existing.DraftVersion = existing.Kind == AssetKind.Bpmn ? IncrementVersion(existing.Version) : "Draft";
                }
                existing.ModifiedAt = $"Synced to {toVersion}";
            }
            else
            {
                var nameWithoutExt = Path.GetFileNameWithoutExtension(impact.AssetFileName);
                var ext = Path.GetExtension(impact.AssetFileName);
                Assets.Add(new StudioAsset
                {
                    Id = $"{impact.Kind.ToString().ToLowerInvariant()}-{nameWithoutExt.ToLowerInvariant()}",
                    Name = nameWithoutExt,
                    Extension = ext,
                    Kind = impact.Kind,
                    Version = "v1",
                    DraftVersion = "v1",
                    Lifecycle = AssetLifecycle.DraftNew,
                    ModifiedBy = CurrentUserDisplayName,
                    ModifiedAt = $"Updated for {api.Name} {toVersion}",
                    Summary = impact.Summary,
                    SchemaNamespace = impact.Kind == AssetKind.Uin ? "http://schemas.puya.studio/ui/2025/04" : "http://schemas.puya.studio/dcn/2025/04",
                    XmlContent = impact.AfterXml,
                    PublishedXmlContent = impact.BeforeXml
                });
            }
        }

        api.CurrentVersion = toVersion;
        api.HasPendingUpgrade = false;
        api.LastCheckedAt = "Just now";
        api.SpecHash = "sha256:9c20b8...4e11";

        var summary = new ApiUpgradeSummary
        {
            IntegrationName = api.Name,
            FromVersion = fromVersion,
            ToVersion = toVersion,
            CompletedAt = DateTime.Now.ToString("HH:mm:ss"),
            UpdatedAssetFiles = updatedFiles,
            SkippedAssetFiles = skippedFiles,
            BreakingChangesResolved = api.Diffs.Count(d => d.ChangeType == ApiDiffChangeType.Breaking)
        };
        api.LastUpgradeSummary = summary;

        Problems.RemoveAll(p => p.Code == "DCN-204");
        var catEntry = DiscoveryCatalog.FirstOrDefault(d => d.ServiceKey == "supplier-api");
        if (catEntry is not null)
        {
            catEntry.Version = toVersion;
            catEntry.Status = "Healthy";
        }

        AddConsoleLog("API Sync", "INFO", $"Upgraded {api.Name} ({fromVersion} → {toVersion}). Updated {updatedFiles.Count} asset(s), skipped {skippedFiles.Count}.");
        NotifyChanged();
        return summary;
    }

    public void AddConsoleLog(string source, string level, string message)
    {
        ConsoleLogs.Insert(0, new ConsoleLogEntry
        {
            Timestamp = DateTime.Now.ToString("HH:mm:ss"),
            Source = source,
            Level = level,
            Message = message
        });

        if (ConsoleLogs.Count > 60)
            ConsoleLogs.RemoveAt(ConsoleLogs.Count - 1);
    }

    public void NotifyChanged() => StateChanged?.Invoke();

    private static string IncrementVersion(string version)
    {
        if (version.StartsWith('v') && int.TryParse(version[1..], out var num))
            return $"v{num + 1}";
        return "v2";
    }

    private void SeedData()
    {
        Projects.AddRange(
        [
            new StudioProjectModel
            {
                Id = "proj-procurement-portal",
                Name = "Procurement Portal",
                Slug = "procurement-portal",
                Description = "Supplier onboarding, purchase request intake, and order fulfillment definitions.",
                Owner = "A. Rahimi",
                LastModified = "8m ago",
                Members = 4,
                IsStarred = true,
                RecentlyOpened = true
            },
            new StudioProjectModel
            {
                Id = "proj-order-management",
                Name = "Order Management",
                Slug = "order-management",
                Description = "End-to-end sales order processing, fulfillment routing, and customer notifications.",
                Owner = "M. Karimi",
                LastModified = "2h ago",
                Members = 6,
                IsStarred = true,
                RecentlyOpened = true
            },
            new StudioProjectModel
            {
                Id = "proj-supplier-portal",
                Name = "Supplier Portal",
                Slug = "supplier-portal",
                Description = "Vendor registration workflows, compliance review forms, and REST connector bindings.",
                Owner = "S. Nouri",
                LastModified = "Yesterday",
                Members = 5,
                IsStarred = false,
                RecentlyOpened = false
            },
            new StudioProjectModel
            {
                Id = "proj-water-services",
                Name = "Water Services",
                Slug = "water-services",
                Description = "Municipal utility service requests, field inspection flows, and billing connectors.",
                Owner = "R. Tehrani",
                LastModified = "3d ago",
                Members = 8,
                IsStarred = false,
                RecentlyOpened = false
            },
            new StudioProjectModel
            {
                Id = "proj-customer-onboarding",
                Name = "Customer Onboarding",
                Slug = "customer-onboarding",
                Description = "KYC intake forms, approval orchestration, and CRM REST integration definitions.",
                Owner = "A. Rahimi",
                LastModified = "5d ago",
                Members = 3,
                IsStarred = false,
                RecentlyOpened = true
            }
        ]);

        var orderBpmnXml = """
<?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL"
                  xmlns:puya="http://schemas.puya.studio/bpmn/2025/04"
                  id="Defs_OrderFulfillment">
  <bpmn:process id="OrderFulfillment" name="Order Fulfillment" isExecutable="true">
    <bpmn:startEvent id="Start_PO" name="PO Submitted" />
    <bpmn:userTask id="Task_ReviewPO" name="Review Purchase Request" puya:form="PurchaseRequest.uin" puya:assignee="procurement.buyers" />
    <bpmn:serviceTask id="Task_VerifySupplier" name="Verify Supplier Tier" puya:connector="SupplierApi.dcn" puya:operation="GetSupplierById" />
    <bpmn:exclusiveGateway id="Gateway_Budget" name="Amount > $25,000?" />
    <bpmn:userTask id="Task_VPApproval" name="VP Finance Approval" puya:assignee="finance.vp" />
    <bpmn:serviceTask id="Task_ReserveStock" name="Reserve ERP Inventory" puya:connector="ErpInventoryDb.dcn" />
    <bpmn:endEvent id="End_Dispatched" name="Order Dispatched" />
    <bpmn:sequenceFlow id="Flow_1" sourceRef="Start_PO" targetRef="Task_ReviewPO" />
    <bpmn:sequenceFlow id="Flow_2" sourceRef="Task_ReviewPO" targetRef="Task_VerifySupplier" />
    <bpmn:sequenceFlow id="Flow_3" sourceRef="Task_VerifySupplier" targetRef="Gateway_Budget" />
    <bpmn:sequenceFlow id="Flow_4" name="Yes" sourceRef="Gateway_Budget" targetRef="Task_VPApproval" />
    <bpmn:sequenceFlow id="Flow_5" name="No" sourceRef="Gateway_Budget" targetRef="Task_ReserveStock" />
    <bpmn:sequenceFlow id="Flow_6" sourceRef="Task_VPApproval" targetRef="Task_ReserveStock" />
    <bpmn:sequenceFlow id="Flow_7" sourceRef="Task_ReserveStock" targetRef="End_Dispatched" />
  </bpmn:process>
</bpmn:definitions>
""";

        var invoiceBpmnXml = """
<?xml version="1.0" encoding="UTF-8"?>
<bpmn:definitions xmlns:bpmn="http://www.omg.org/spec/BPMN/20100524/MODEL" id="Defs_InvoiceApproval">
  <bpmn:process id="InvoiceApproval" name="Invoice Approval" isExecutable="true">
    <bpmn:startEvent id="Start_Invoice" name="Invoice Received" />
    <bpmn:serviceTask id="Task_ThreeWayMatch" name="3-Way PO Match" />
    <bpmn:userTask id="Task_APApprove" name="AP Specialist Approval" />
    <bpmn:endEvent id="End_Paid" name="Scheduled for Payment" />
  </bpmn:process>
</bpmn:definitions>
""";

        var purchaseUinXml = """
<?xml version="1.0" encoding="UTF-8"?>
<Page xmlns="http://schemas.puya.studio/ui/2025/04"
      Id="PurchaseRequestPage"
      Title="Purchase Request"
      Subtitle="Procurement Portal · Phase 1 XML Form">
  <Header>
    <Badge Text="Cost Center Required" Color="Informative" />
  </Header>
  <Section Title="Request Metadata" Columns="2">
    <TextField Binding="RequestTitle" Label="Request Title" Placeholder="Q4 Hardware Refresh" Required="true" />
    <SelectField Binding="Department" Label="Department" Options="Engineering,Operations,Finance,Facilities" />
    <SelectField Binding="SupplierCode" Label="Preferred Supplier" Source="SupplierApi.dcn#GetSupplierById" />
    <NumericField Binding="EstimatedTotal" Label="Estimated Total (USD)" Min="0" Step="100" />
  </Section>
  <Section Title="Justification &amp; Delivery">
    <TextField Binding="BusinessJustification" Label="Business Justification" Rows="3" />
    <Checkbox Binding="ExpediteShipping" Label="Request expedited air freight (+$450)" />
  </Section>
  <Actions>
    <Button Text="Save Draft" Appearance="Secondary" Action="SaveDraft" />
    <Button Text="Submit for Approval" Appearance="Primary" Action="CompleteTask" />
  </Actions>
</Page>
""";

        var supplierUinXml = """
<?xml version="1.0" encoding="UTF-8"?>
<Page xmlns="http://schemas.puya.studio/ui/2025/04"
      Id="SupplierDetailsPage"
      Title="Supplier Profile">
  <Section Title="Vendor Summary" Columns="2">
    <TextField Binding="LegalName" Label="Legal Entity Name" ReadOnly="true" />
    <TextField Binding="TaxId" Label="Tax Identifier" ReadOnly="true" />
    <TextField Binding="Tier" Label="Compliance Tier" ReadOnly="true" />
    <TextField Binding="PaymentTerms" Label="Payment Terms" ReadOnly="true" />
  </Section>
</Page>
""";

        var supplierDcnXml = """
<?xml version="1.0" encoding="UTF-8"?>
<DataConnector xmlns="http://schemas.puya.studio/dcn/2025/04"
               Name="SupplierApi"
               Protocol="REST"
               OpenApiRef="supplier-api@2.4.0">
  <Connection BaseUrl="https://api.suppliers.puya.internal" Auth="OAuth2ClientCredentials" TimeoutMs="5000" />
  <Operations>
    <Operation Id="GetSupplierById" Method="GET" Path="/v1/suppliers/{supplierId}" CacheTtlSeconds="300">
      <Parameters>
        <Param Name="supplierId" In="Path" Type="string" Required="true" />
      </Parameters>
      <Response Entity="SupplierProfile">
        <Map Source="$.id" Target="SupplierId" />
        <Map Source="$.legalName" Target="LegalName" />
        <Map Source="$.riskScore" Target="RiskScore" />
        <Map Source="$.tier" Target="ComplianceTier" />
      </Response>
    </Operation>
  </Operations>
</DataConnector>
""";

        var erpDcnXml = """
<?xml version="1.0" encoding="UTF-8"?>
<DataConnector xmlns="http://schemas.puya.studio/dcn/2025/04"
               Name="ErpInventoryDb"
               Protocol="SQL">
  <Connection Provider="SqlServer" Pool="erp-ro-pool" TimeoutMs="8000" />
  <Operations>
    <Operation Id="ReserveStock" Method="EXEC" Path="dbo.usp_ReservePurchaseStock" />
  </Operations>
</DataConnector>
""";

        Folders.AddRange(
        [
            new AssetFolderModel { Id = "folder-bpmn-procurement", Kind = AssetKind.Bpmn, Name = "Core Procurement" },
            new AssetFolderModel { Id = "folder-bpmn-finance", Kind = AssetKind.Bpmn, Name = "Finance & AP" },
            new AssetFolderModel { Id = "folder-uin-procurement", Kind = AssetKind.Uin, Name = "Procurement Forms" },
            new AssetFolderModel { Id = "folder-uin-vendors", Kind = AssetKind.Uin, Name = "Vendor Views" },
            new AssetFolderModel { Id = "folder-dcn-external", Kind = AssetKind.Dcn, Name = "External APIs" },
            new AssetFolderModel { Id = "folder-dcn-internal", Kind = AssetKind.Dcn, Name = "Internal Databases" }
        ]);

        Assets.AddRange(
        [
            new StudioAsset
            {
                Id = "bpmn-order-fulfillment",
                FolderId = "folder-bpmn-procurement",
                Name = "OrderFulfillment",
                Extension = ".bpmn",
                Kind = AssetKind.Bpmn,
                PublishedVersionNumber = 3,
                Version = "v3",
                DraftVersion = "v4",
                PublishedVersions = ["v1", "v2", "v3"],
                Lifecycle = AssetLifecycle.Draft,
                ModifiedBy = "Vahid R.",
                ModifiedAt = "12 mins ago",
                Summary = "End-to-end PO verification, VP threshold routing, and ERP reservation.",
                SchemaNamespace = "http://www.omg.org/spec/BPMN/20100524/MODEL",
                XmlContent = orderBpmnXml,
                PublishedXmlContent = orderBpmnXml
            },
            new StudioAsset
            {
                Id = "bpmn-invoice-approval",
                FolderId = "folder-bpmn-finance",
                Name = "InvoiceApproval",
                Extension = ".bpmn",
                Kind = AssetKind.Bpmn,
                PublishedVersionNumber = 2,
                Version = "v2",
                PublishedVersions = ["v1", "v2"],
                Lifecycle = AssetLifecycle.Published,
                ModifiedBy = "Sara K.",
                ModifiedAt = "2 days ago",
                Summary = "3-way PO invoice match and accounts payable sign-off.",
                SchemaNamespace = "http://www.omg.org/spec/BPMN/20100524/MODEL",
                XmlContent = invoiceBpmnXml,
                PublishedXmlContent = invoiceBpmnXml
            },
            new StudioAsset
            {
                Id = "uin-purchase-request",
                FolderId = "folder-uin-procurement",
                Name = "PurchaseRequest",
                Extension = ".uin",
                Kind = AssetKind.Uin,
                PublishedVersionNumber = 1,
                Version = "v1",
                DraftVersion = "Draft",
                PublishedVersions = ["v1"],
                Lifecycle = AssetLifecycle.Draft,
                ModifiedBy = "Vahid R.",
                ModifiedAt = "28 mins ago",
                Summary = "Phase 1 XML declarative UI form with live runtime preview.",
                SchemaNamespace = "http://schemas.puya.studio/ui/2025/04",
                XmlContent = purchaseUinXml,
                PublishedXmlContent = purchaseUinXml
            },
            new StudioAsset
            {
                Id = "uin-supplier-details",
                FolderId = "folder-uin-vendors",
                Name = "SupplierDetails",
                Extension = ".uin",
                Kind = AssetKind.Uin,
                PublishedVersionNumber = 1,
                Version = "v1",
                PublishedVersions = ["v1"],
                Lifecycle = AssetLifecycle.Published,
                ModifiedBy = "Ali M.",
                ModifiedAt = "5 days ago",
                Summary = "Read-only vendor compliance summary card.",
                SchemaNamespace = "http://schemas.puya.studio/ui/2025/04",
                XmlContent = supplierUinXml,
                PublishedXmlContent = supplierUinXml
            },
            new StudioAsset
            {
                Id = "dcn-supplier-api",
                FolderId = "folder-dcn-external",
                Name = "SupplierApi",
                Extension = ".dcn",
                Kind = AssetKind.Dcn,
                PublishedVersionNumber = 0,
                Version = "Draft",
                DraftVersion = "Draft",
                PublishedVersions = [],
                Lifecycle = AssetLifecycle.DraftNew,
                ModifiedBy = "Vahid R.",
                ModifiedAt = "5 mins ago",
                Summary = "REST connector for GET /v1/suppliers/{supplierId} with OAuth2.",
                SchemaNamespace = "http://schemas.puya.studio/dcn/2025/04",
                XmlContent = supplierDcnXml,
                PublishedXmlContent = supplierDcnXml
            },
            new StudioAsset
            {
                Id = "dcn-erp-inventory",
                FolderId = "folder-dcn-internal",
                Name = "ErpInventoryDb",
                Extension = ".dcn",
                Kind = AssetKind.Dcn,
                PublishedVersionNumber = 1,
                Version = "v1",
                PublishedVersions = ["v1"],
                Lifecycle = AssetLifecycle.Published,
                ModifiedBy = "Sara K.",
                ModifiedAt = "1 week ago",
                Summary = "SQL Server connector for ERP stock reservation procedures.",
                SchemaNamespace = "http://schemas.puya.studio/dcn/2025/04",
                XmlContent = erpDcnXml,
                PublishedXmlContent = erpDcnXml
            }
        ]);

        Runners.AddRange(
        [
            new RunnerNodeModel
            {
                Id = "runner-prod-01",
                Name = "Production Runner",
                Region = "us-east-1",
                Mode = RunnerMode.Production,
                Environment = "Production Runner",
                Version = "2.8.4",
                Status = RunnerStatus.Online,
                ActivationState = RunnerActivationState.Active,
                PrimaryEndpoint = "https://prod-runner.puya.internal",
                ApiKeyPrefix = "puya_rk_prod_9f2a",
                ApiKeyCreatedAt = "14 days ago",
                PublicKeyFingerprint = "SHA256:9f84:c2a1:4e7b:d011",
                SyncStatus = "Synced (Published Only)",
                LastSyncAt = "4 mins ago",
                ActiveFlows = 42,
                CpuPercent = 34,
                MemoryPercent = 58,
                LastHeartbeat = "1s ago",
                AssignedProjects = ["Procurement Portal", "Order Management", "Supplier Portal"],
                SyncHistory =
                [
                    new RunnerSyncEvent { Timestamp = "09:34:02", ProjectName = "Procurement Portal", Status = "Synced", AssetsCount = 5, DurationMs = 132, Message = "Synced all published versions (BPMN v1–v3, UI/DCN v1). Latest executed by default; drafts excluded." },
                    new RunnerSyncEvent { Timestamp = "08:15:41", ProjectName = "Order Management", Status = "Synced", AssetsCount = 9, DurationMs = 184, Message = "Synced all published versions and policies.xml (drafts excluded)." },
                    new RunnerSyncEvent { Timestamp = "Yesterday", ProjectName = "Supplier Portal", Status = "Synced", AssetsCount = 4, DurationMs = 96, Message = "Scheduled drift check passed with 0 changes." }
                ]
            },
            new RunnerNodeModel
            {
                Id = "runner-stage-01",
                Name = "QA Test Runner",
                Region = "us-west-2",
                Mode = RunnerMode.Test,
                Environment = "Test Runner",
                Version = "2.8.4",
                Status = RunnerStatus.Busy,
                ActivationState = RunnerActivationState.Active,
                PrimaryEndpoint = "https://test-runner.puya.internal",
                ApiKeyPrefix = "puya_rk_test_4c8e",
                ApiKeyCreatedAt = "6 days ago",
                PublicKeyFingerprint = "SHA256:4c8e:7b12:0a91:f334",
                SyncStatus = "Synced (All Versions + Drafts)",
                LastSyncAt = "12 mins ago",
                ActiveFlows = 11,
                CpuPercent = 67,
                MemoryPercent = 62,
                LastHeartbeat = "2s ago",
                AssignedProjects = ["Procurement Portal", "Order Management"],
                SyncHistory =
                [
                    new RunnerSyncEvent { Timestamp = "09:26:19", ProjectName = "Procurement Portal", Status = "Synced", AssetsCount = 6, DurationMs = 165, Message = "Synced all published versions + 3 unpublished draft(s) for live draft testing." },
                    new RunnerSyncEvent { Timestamp = "07:50:00", ProjectName = "Order Management", Status = "Synced", AssetsCount = 9, DurationMs = 204, Message = "Startup activation & full asset/draft sync completed." }
                ]
            },
            new RunnerNodeModel
            {
                Id = "runner-eu-01",
                Name = "EU-West DR Runner",
                Region = "eu-west-1",
                Mode = RunnerMode.Production,
                Environment = "Production Runner",
                Version = "2.8.3",
                Status = RunnerStatus.Degraded,
                ActivationState = RunnerActivationState.Active,
                PrimaryEndpoint = "https://eu-dr-runner.puya.internal",
                ApiKeyPrefix = "puya_rk_prod_71b0",
                ApiKeyCreatedAt = "31 days ago",
                PublicKeyFingerprint = "SHA256:71b0:e5d2:88ac:119f",
                SyncStatus = "Retry Pending (Published Only)",
                LastSyncAt = "42 mins ago",
                ActiveFlows = 6,
                CpuPercent = 19,
                MemoryPercent = 81,
                LastHeartbeat = "18s ago",
                AssignedProjects = ["Procurement Portal", "Water Services"],
                SyncHistory =
                [
                    new RunnerSyncEvent { Timestamp = "08:56:10", ProjectName = "Procurement Portal", Status = "Warning", AssetsCount = 5, DurationMs = 2410, Message = "High memory pressure detected; retained last verified published pack (drafts excluded)." },
                    new RunnerSyncEvent { Timestamp = "Yesterday", ProjectName = "Water Services", Status = "Synced", AssetsCount = 5, DurationMs = 152, Message = "Disaster recovery mirror synced (published versions only)." }
                ]
            }
        ]);

        ApiIntegrations.Add(ApiIntegrationCatalogFactory.CreateSupplierApi(hasPendingUpgrade: true));

        Problems.AddRange(
        [
            new WorkbenchProblem
            {
                Severity = "Warning",
                Code = "DCN-204",
                AssetFile = "SupplierApi.dcn",
                Line = 4,
                Message = "OpenAPI source 'Supplier API' has a newer contract (2.4.0 → 2.5.0) ready for review."
            },
            new WorkbenchProblem
            {
                Severity = "Info",
                Code = "BPMN-108",
                AssetFile = "OrderFulfillment.bpmn",
                Line = 11,
                Message = "Draft v4 contains 1 unpublished gateway threshold change ($25,000)."
            },
            new WorkbenchProblem
            {
                Severity = "Info",
                Code = "UIN-012",
                AssetFile = "PurchaseRequest.uin",
                Line = 9,
                Message = "Phase 1 XML form validated against http://schemas.puya.studio/ui/2025/04."
            }
        ]);

        ConsoleLogs.AddRange(
        [
            new ConsoleLogEntry { Timestamp = "09:38:14", Source = "RunnerPool", Level = "INFO", Message = "Connected to 3 runners (Production Runner, Staging Test Runner, EU-West Runner)." },
            new ConsoleLogEntry { Timestamp = "09:38:12", Source = "Validator", Level = "INFO", Message = "Validated 6 project assets in 42ms (0 errors, 1 warning)." },
            new ConsoleLogEntry { Timestamp = "09:38:10", Source = "Workspace", Level = "INFO", Message = "Loaded project 'Procurement Portal' (procurement-portal)." }
        ]);

        AccessPolicies.AddRange(
        [
            new AccessPolicyRule
            {
                Id = "pol-architects",
                PolicyName = "Studio Architects Full Access",
                Role = "Studio Architects",
                Scope = "All Project Assets",
                Permissions = "Read, Write, Publish, Manage Runners",
                Effect = "Allow",
                ConditionExpression = "user.role in ['architect', 'owner']",
                Inherited = false,
                IsEnabled = true
            },
            new AccessPolicyRule
            {
                Id = "pol-buyers",
                PolicyName = "Procurement Buyers Runtime",
                Role = "Procurement Buyers",
                Scope = "Flows & Runtime Forms",
                Permissions = "Execute Flows, Submit Forms",
                Effect = "Allow",
                ConditionExpression = "claim.department == 'Procurement'",
                Inherited = false,
                IsEnabled = true
            },
            new AccessPolicyRule
            {
                Id = "pol-vp-threshold",
                PolicyName = "High-Value PO Approval Gate",
                Role = "VP Finance",
                Scope = "OrderFulfillment.bpmn#Task_VPApproval",
                Permissions = "Claim Task, Approve, Reject",
                Effect = "Allow",
                ConditionExpression = "data.EstimatedTotal > 25000",
                Inherited = false,
                IsEnabled = true
            },
            new AccessPolicyRule
            {
                Id = "pol-auditors",
                PolicyName = "Finance Auditors Read-Only",
                Role = "Finance Auditors",
                Scope = "Audit Logs & Published Versions",
                Permissions = "Read-Only",
                Effect = "Allow",
                ConditionExpression = "tenant.complianceAudit == true",
                Inherited = true,
                IsEnabled = true
            }
        ]);

        DiscoveryCatalog.AddRange(
        [
            new DiscoveryCatalogEntry
            {
                ServiceKey = "supplier-api",
                DisplayName = "Supplier Directory API",
                Category = "OpenAPI Integration",
                Protocol = "REST / OpenAPI 3.1",
                Endpoint = "https://api.suppliers.puya.internal",
                Visibility = "Authenticated",
                Version = "2.4.0",
                Description = "Vendor onboarding, compliance tier lookup, and SLA ratings.",
                Status = "Update 2.5.0"
            },
            new DiscoveryCatalogEntry
            {
                ServiceKey = "erp-inventory",
                DisplayName = "ERP Inventory SQL Cluster",
                Category = "Data Source",
                Protocol = "TDS / SQL Server",
                Endpoint = "sql-erp-01.corp.internal:1433",
                Visibility = "Runner Internal",
                Version = "v3",
                Description = "Stock reservation stored procedures and warehouse availability.",
                Status = "Healthy"
            },
            new DiscoveryCatalogEntry
            {
                ServiceKey = "notify-bus",
                DisplayName = "Enterprise Notification Bus",
                Category = "Messaging",
                Protocol = "Webhook / CloudEvents",
                Endpoint = "https://events.puya.internal/hooks",
                Visibility = "Authenticated",
                Version = "v2",
                Description = "Asynchronous email, Slack, and approval escalation notifications.",
                Status = "Healthy"
            },
            new DiscoveryCatalogEntry
            {
                ServiceKey = "order-portal-program",
                DisplayName = "Purchase Request Intake",
                Category = "Published Program",
                Protocol = "PuyaStudio Runner UI",
                Endpoint = "/programs/procurement-portal/purchase-request",
                Visibility = "Role-Scoped",
                Version = "v1",
                Description = "Discoverable end-user entry point for initiating purchase requests.",
                Status = "Healthy"
            }
        ]);

        Contributors.AddRange(
        [
            new ProjectContributorModel
            {
                Id = "contrib-1",
                DisplayName = "A. Rahimi",
                Email = "a.rahimi@puyastudio.dev",
                Role = ContributorRole.Owner,
                Department = "Platform Architecture",
                JoinedAt = "8 months ago",
                LastActive = "Online now"
            },
            new ProjectContributorModel
            {
                Id = "contrib-2",
                DisplayName = "Sara Karimi",
                Email = "s.karimi@puyastudio.dev",
                Role = ContributorRole.Editor,
                Department = "Process Engineering",
                JoinedAt = "5 months ago",
                LastActive = "14m ago"
            },
            new ProjectContributorModel
            {
                Id = "contrib-3",
                DisplayName = "Ali Mansouri",
                Email = "a.mansouri@puyastudio.dev",
                Role = ContributorRole.Editor,
                Department = "Integration & APIs",
                JoinedAt = "3 months ago",
                LastActive = "2h ago"
            },
            new ProjectContributorModel
            {
                Id = "contrib-4",
                DisplayName = "Nadia Farhadi",
                Email = "n.farhadi@puyastudio.dev",
                Role = ContributorRole.Viewer,
                Department = "Finance Compliance",
                JoinedAt = "1 month ago",
                LastActive = "Yesterday"
            }
        ]);

        Invitations.AddRange(
        [
            new ProjectInvitationModel
            {
                Id = "inv-01",
                Email = "m.hosseini@puyastudio.dev",
                Role = ContributorRole.Editor,
                Status = InvitationStatus.Pending,
                InvitedBy = "A. Rahimi",
                SentAt = "2 hours ago",
                ExpiresIn = "6 days"
            },
            new ProjectInvitationModel
            {
                Id = "inv-02",
                Email = "audit.external@partner.io",
                Role = ContributorRole.Viewer,
                Status = InvitationStatus.Expired,
                InvitedBy = "Sara Karimi",
                SentAt = "9 days ago",
                ExpiresIn = "Expired"
            }
        ]);
    }
}
