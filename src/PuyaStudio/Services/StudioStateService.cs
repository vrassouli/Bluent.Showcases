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
    public List<StudioAsset> Assets { get; } = [];
    public List<RunnerNodeModel> Runners { get; } = [];
    public List<ApiIntegrationModel> ApiIntegrations { get; } = [];
    public List<WorkbenchProblem> Problems { get; } = [];
    public List<ConsoleLogEntry> ConsoleLogs { get; } = [];
    public List<AccessPolicyRule> AccessPolicies { get; } = [];
    public List<DiscoveryCatalogEntry> DiscoveryCatalog { get; } = [];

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

    public StudioAsset? GetAsset(string id) => Assets.FirstOrDefault(a => a.Id == id);

    public void NavigateToSection(StudioAppSection section)
    {
        CurrentSection = section;
        if (section == StudioAppSection.Projects)
        {
            ActiveAssetId = null;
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
            asset.DraftVersion = IncrementVersion(asset.Version);
        }

        asset.ModifiedAt = "Just now";
        AddConsoleLog("Editor", "INFO", $"Updated draft buffer for {asset.FileName}.");
        NotifyChanged();
    }

    public void PublishAsset(string assetId)
    {
        var asset = GetAsset(assetId);
        if (asset is null) return;

        if (asset.DraftVersion is not null)
        {
            asset.Version = asset.DraftVersion;
            asset.DraftVersion = null;
        }

        asset.PublishedXmlContent = asset.XmlContent;
        asset.Lifecycle = AssetLifecycle.Published;
        asset.ModifiedAt = "Published just now";
        AddConsoleLog("Publish", "INFO", $"Published {asset.FileName} ({asset.Version}) to {ProjectProperties.DefaultRunnerPool}.");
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
            if (asset.DraftVersion is not null)
            {
                asset.Version = asset.DraftVersion;
                asset.DraftVersion = null;
            }

            asset.PublishedXmlContent = asset.XmlContent;
            asset.Lifecycle = AssetLifecycle.Published;
            asset.ModifiedAt = "Published just now";
        }

        AddConsoleLog("Publish", "INFO", $"Published {drafts.Count} pending asset(s) to {ProjectProperties.DefaultRunnerPool}.");
        NotifyChanged();
    }

    public StudioAsset CreateAsset(string name, AssetKind kind, string summary)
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
            Version = "v1",
            DraftVersion = "v1",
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

    public RunnerNodeModel RegisterRunner(string name, string region, string environment)
    {
        var runner = new RunnerNodeModel
        {
            Id = $"runner-{Guid.NewGuid().ToString("N")[..6]}",
            Name = string.IsNullOrWhiteSpace(name) ? "Custom Runner" : name.Trim(),
            Region = string.IsNullOrWhiteSpace(region) ? "us-west-2" : region.Trim(),
            Environment = string.IsNullOrWhiteSpace(environment) ? "Staging" : environment.Trim(),
            Version = "2.8.4",
            Status = RunnerStatus.Online,
            ActiveFlows = 0,
            CpuPercent = 12,
            MemoryPercent = 28,
            LastHeartbeat = "1s ago"
        };

        Runners.Add(runner);
        AddConsoleLog("Runners", "INFO", $"Registered runner '{runner.Name}' ({runner.Region} / {runner.Environment}).");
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

    public void ApplyApiUpgrade(string integrationId)
    {
        var api = ApiIntegrations.FirstOrDefault(a => a.Id == integrationId);
        if (api is null || !api.HasPendingUpgrade) return;

        api.CurrentVersion = api.AvailableVersion;
        api.HasPendingUpgrade = false;
        Problems.RemoveAll(p => p.Code == "DCN-204");
        AddConsoleLog("API Sync", "INFO", $"Upgraded {api.Name} contract to v{api.CurrentVersion}. Updated SupplierApi.dcn schema bindings.");
        NotifyChanged();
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

        Assets.AddRange(
        [
            new StudioAsset
            {
                Id = "bpmn-order-fulfillment",
                Name = "OrderFulfillment",
                Extension = ".bpmn",
                Kind = AssetKind.Bpmn,
                Version = "v3",
                DraftVersion = "v4",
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
                Name = "InvoiceApproval",
                Extension = ".bpmn",
                Kind = AssetKind.Bpmn,
                Version = "v2",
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
                Name = "PurchaseRequest",
                Extension = ".uin",
                Kind = AssetKind.Uin,
                Version = "v1",
                DraftVersion = "v2",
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
                Name = "SupplierDetails",
                Extension = ".uin",
                Kind = AssetKind.Uin,
                Version = "v1",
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
                Name = "SupplierApi",
                Extension = ".dcn",
                Kind = AssetKind.Dcn,
                Version = "v1",
                DraftVersion = "v1",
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
                Name = "ErpInventoryDb",
                Extension = ".dcn",
                Kind = AssetKind.Dcn,
                Version = "v3",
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
                Environment = "Production",
                Version = "2.8.4",
                Status = RunnerStatus.Online,
                ActiveFlows = 42,
                CpuPercent = 34,
                MemoryPercent = 58,
                LastHeartbeat = "1s ago"
            },
            new RunnerNodeModel
            {
                Id = "runner-stage-01",
                Name = "Staging Test Runner",
                Region = "us-west-2",
                Environment = "Staging",
                Version = "2.8.4",
                Status = RunnerStatus.Busy,
                ActiveFlows = 11,
                CpuPercent = 67,
                MemoryPercent = 62,
                LastHeartbeat = "2s ago"
            },
            new RunnerNodeModel
            {
                Id = "runner-eu-01",
                Name = "EU-West Runner",
                Region = "eu-west-1",
                Environment = "Production (DR)",
                Version = "2.8.3",
                Status = RunnerStatus.Degraded,
                ActiveFlows = 6,
                CpuPercent = 19,
                MemoryPercent = 81,
                LastHeartbeat = "18s ago"
            }
        ]);

        ApiIntegrations.Add(new ApiIntegrationModel
        {
            Id = "api-supplier",
            Name = "Supplier API",
            BaseUrl = "https://api.suppliers.puya.internal",
            CurrentVersion = "2.4.0",
            AvailableVersion = "2.5.0",
            HasPendingUpgrade = true,
            SpecFormat = "OpenAPI 3.1",
            Diffs =
            [
                new ApiEndpointDiff
                {
                    Method = "POST",
                    Path = "/suppliers",
                    ChangeType = ApiDiffChangeType.Modified,
                    Summary = "Added optional taxRegion field to request schema.",
                    ImpactedAsset = "SupplierApi.dcn"
                },
                new ApiEndpointDiff
                {
                    Method = "GET",
                    Path = "/suppliers/{supplierId}",
                    ChangeType = ApiDiffChangeType.Modified,
                    Summary = "Added complianceTier and esgScore response properties.",
                    ImpactedAsset = "SupplierApi.dcn"
                },
                new ApiEndpointDiff
                {
                    Method = "PUT",
                    Path = "/suppliers/{supplierId}",
                    ChangeType = ApiDiffChangeType.Unchanged,
                    Summary = "Signature unchanged from 2.4.0.",
                    ImpactedAsset = "—"
                },
                new ApiEndpointDiff
                {
                    Method = "GET",
                    Path = "/suppliers/{supplierId}/rating",
                    ChangeType = ApiDiffChangeType.Added,
                    Summary = "New real-time supplier reliability & SLA rating endpoint.",
                    ImpactedAsset = "OrderFulfillment.bpmn"
                },
                new ApiEndpointDiff
                {
                    Method = "DELETE",
                    Path = "/suppliers/{supplierId}/legacy-contact",
                    ChangeType = ApiDiffChangeType.Breaking,
                    Summary = "Removed deprecated legacy-contact endpoint (migrate to /contacts).",
                    ImpactedAsset = "None in current project"
                }
            ]
        });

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
            new AccessPolicyRule { Role = "Studio Architects", Scope = "All Project Assets", Permissions = "Read, Write, Publish, Manage Runners", Inherited = false },
            new AccessPolicyRule { Role = "Procurement Buyers", Scope = "Flows & Runtime Forms", Permissions = "Execute Flows, Submit Forms", Inherited = false },
            new AccessPolicyRule { Role = "Finance Auditors", Scope = "Audit Logs & Published Versions", Permissions = "Read-Only", Inherited = true }
        ]);

        DiscoveryCatalog.AddRange(
        [
            new DiscoveryCatalogEntry { ServiceKey = "supplier-api", DisplayName = "Supplier Directory API", Protocol = "REST / OpenAPI 3.1", Endpoint = "https://api.suppliers.puya.internal", Status = "Update 2.5.0" },
            new DiscoveryCatalogEntry { ServiceKey = "erp-inventory", DisplayName = "ERP Inventory SQL Cluster", Protocol = "TDS / SQL Server", Endpoint = "sql-erp-01.corp.internal:1433", Status = "Healthy" },
            new DiscoveryCatalogEntry { ServiceKey = "notify-bus", DisplayName = "Enterprise Notification Bus", Protocol = "Webhook / CloudEvents", Endpoint = "https://events.puya.internal/hooks", Status = "Healthy" }
        ]);
    }
}
