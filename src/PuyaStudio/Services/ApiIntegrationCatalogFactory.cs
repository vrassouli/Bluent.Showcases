using Bluent.PuyaStudio.Models;

namespace Bluent.PuyaStudio.Services;

public static class ApiIntegrationCatalogFactory
{
    public static ApiIntegrationModel CreateSupplierApi(bool hasPendingUpgrade = true)
    {
        var version = hasPendingUpgrade ? "2.4.0" : "2.5.0";
        return new ApiIntegrationModel
        {
            Id = "api-supplier",
            Name = "Supplier API",
            Description = "Vendor registration, compliance tier verification, tax profile validation, and SLA rating endpoints.",
            BaseUrl = "https://api.suppliers.puya.internal",
            SourceUrl = "https://api.suppliers.puya.internal/openapi/v2/spec.json",
            AuthScheme = "OAuth2 Client Credentials",
            CurrentVersion = version,
            AvailableVersion = "2.5.0",
            HasPendingUpgrade = hasPendingUpgrade,
            SpecFormat = "OpenAPI 3.1",
            ImportedAt = "5 days ago",
            LastCheckedAt = "2 mins ago",
            SpecHash = hasPendingUpgrade ? "sha256:4a91f0...7c2e" : "sha256:9c20b8...4e11",
            UpdateReleaseNotes =
            [
                "Added optional taxRegion field to POST /suppliers for EU/APAC compliance invoicing.",
                "Added complianceTier and esgScore properties to GET /suppliers/{supplierId} response payload.",
                "Introduced GET /suppliers/{supplierId}/rating for real-time delivery SLA and reliability scoring.",
                "Removed deprecated DELETE /suppliers/{supplierId}/legacy-contact endpoint (superseded by /contacts)."
            ],
            Operations =
            [
                new ApiOperationSpec
                {
                    OperationId = "CreateSupplier",
                    Method = "POST",
                    Path = "/suppliers",
                    Tag = "Onboarding",
                    Summary = "Register a new supplier record",
                    Description = "Creates a vendor profile and initiates automated tax/compliance screening.",
                    AuthScheme = "OAuth2ClientCredentials",
                    DefaultDcnName = "CreateSupplier",
                    DefaultUinName = "SupplierOnboarding",
                    Parameters =
                    [
                        new ApiParameterSpec { Name = "X-Idempotency-Key", Location = "Header", Type = "string (uuid)", Required = false, Description = "Prevents duplicate supplier registrations on retry." }
                    ],
                    RequestSchemaJson = """
{
  "legalName": "Nordic Hardware GmbH",
  "taxId": "DE-298412004",
  "countryCode": "DE",
  "taxRegion": "EU-DE",
  "contactEmail": "orders@nordichardware.de",
  "paymentTerms": "Net30"
}
""",
                    ResponseSchemaJson = """
{
  "id": "SUP-4091",
  "status": "PendingReview",
  "tier": "Tier-2-Standard",
  "createdAt": "2026-12-27T11:15:00Z"
}
""",
                    LinkedAssets = ["CreateSupplier.dcn", "SupplierOnboarding.uin"]
                },
                new ApiOperationSpec
                {
                    OperationId = "GetSupplierById",
                    Method = "GET",
                    Path = "/suppliers/{supplierId}",
                    Tag = "Directory",
                    Summary = "Fetch supplier profile and risk metadata",
                    Description = "Retrieves legal details, payment terms, risk score, and compliance tier for a supplier.",
                    AuthScheme = "OAuth2ClientCredentials",
                    DefaultDcnName = "GetSupplierProfile",
                    DefaultUinName = "SupplierProfileView",
                    Parameters =
                    [
                        new ApiParameterSpec { Name = "supplierId", Location = "Path", Type = "string", Required = true, Description = "Unique supplier identifier (e.g. SUP-1042)." },
                        new ApiParameterSpec { Name = "includeCompliance", Location = "Query", Type = "boolean", Required = false, Description = "Include extended ESG and audit tier attributes." }
                    ],
                    RequestSchemaJson = "// GET request — parameters supplied in path and query string",
                    ResponseSchemaJson = """
{
  "id": "SUP-1042",
  "legalName": "Nordic Hardware GmbH",
  "taxId": "DE-298412004",
  "riskScore": 0.14,
  "tier": "Tier-1-Approved",
  "complianceTier": "ISO-27001",
  "esgScore": 88.5
}
""",
                    LinkedAssets = ["SupplierApi.dcn", "SupplierDetails.uin"]
                },
                new ApiOperationSpec
                {
                    OperationId = "ListSuppliers",
                    Method = "GET",
                    Path = "/suppliers",
                    Tag = "Directory",
                    Summary = "Search and page active suppliers",
                    Description = "Returns a paged list of suppliers filtered by compliance tier or country.",
                    AuthScheme = "OAuth2ClientCredentials",
                    DefaultDcnName = "ListSuppliers",
                    DefaultUinName = "SupplierDirectory",
                    Parameters =
                    [
                        new ApiParameterSpec { Name = "tier", Location = "Query", Type = "string", Required = false, Description = "Filter by Tier-1-Approved or Tier-2-Standard." },
                        new ApiParameterSpec { Name = "pageSize", Location = "Query", Type = "integer", Required = false, Description = "Maximum records returned per page (1..100)." }
                    ],
                    RequestSchemaJson = "// GET request — optional query filters",
                    ResponseSchemaJson = """
{
  "totalCount": 124,
  "items": [
    { "id": "SUP-1042", "legalName": "Nordic Hardware GmbH", "tier": "Tier-1-Approved" },
    { "id": "SUP-2088", "legalName": "Pacific Components Ltd", "tier": "Tier-1-Approved" }
  ]
}
""",
                    LinkedAssets = ["PurchaseRequest.uin"]
                },
                new ApiOperationSpec
                {
                    OperationId = "UpdateSupplier",
                    Method = "PUT",
                    Path = "/suppliers/{supplierId}",
                    Tag = "Onboarding",
                    Summary = "Update supplier banking and legal metadata",
                    Description = "Replaces editable contact, payment terms, and compliance fields.",
                    AuthScheme = "OAuth2ClientCredentials",
                    DefaultDcnName = "UpdateSupplier",
                    DefaultUinName = "EditSupplierForm",
                    Parameters =
                    [
                        new ApiParameterSpec { Name = "supplierId", Location = "Path", Type = "string", Required = true, Description = "Supplier identifier to update." }
                    ],
                    RequestSchemaJson = """
{
  "legalName": "Nordic Hardware GmbH",
  "paymentTerms": "Net45",
  "contactEmail": "finance@nordichardware.de"
}
""",
                    ResponseSchemaJson = """
{
  "id": "SUP-1042",
  "updatedAt": "2026-12-27T11:20:00Z",
  "revision": 7
}
""",
                    LinkedAssets = []
                },
                new ApiOperationSpec
                {
                    OperationId = "GetSupplierRating",
                    Method = "GET",
                    Path = "/suppliers/{supplierId}/rating",
                    Tag = "Analytics",
                    Summary = "Retrieve real-time SLA and delivery reliability score",
                    Description = "Added in v2.5.0. Exposes rolling 90-day on-time fulfillment rate and defect index.",
                    AuthScheme = "OAuth2ClientCredentials",
                    DefaultDcnName = "SupplierRating",
                    DefaultUinName = "SupplierRatingCard",
                    Parameters =
                    [
                        new ApiParameterSpec { Name = "supplierId", Location = "Path", Type = "string", Required = true, Description = "Unique supplier identifier." },
                        new ApiParameterSpec { Name = "windowDays", Location = "Query", Type = "integer", Required = false, Description = "Rolling evaluation window (30, 90, 365)." }
                    ],
                    RequestSchemaJson = "// GET request — path + optional windowDays query",
                    ResponseSchemaJson = """
{
  "supplierId": "SUP-1042",
  "onTimeRate": 0.984,
  "defectRate": 0.004,
  "slaGrade": "A+",
  "evaluatedOrders": 68
}
""",
                    LinkedAssets = []
                }
            ],
            Diffs =
            [
                new ApiEndpointDiff
                {
                    Method = "POST",
                    Path = "/suppliers",
                    ChangeType = ApiDiffChangeType.Modified,
                    Summary = "Added optional taxRegion field to request schema.",
                    ImpactedAsset = "CreateSupplier.dcn, SupplierOnboarding.uin",
                    SchemaChanges =
                    [
                        "+ request.body.taxRegion (string, optional, enum: EU-DE | EU-FR | US-CA | APAC)"
                    ]
                },
                new ApiEndpointDiff
                {
                    Method = "GET",
                    Path = "/suppliers/{supplierId}",
                    ChangeType = ApiDiffChangeType.Modified,
                    Summary = "Added complianceTier and esgScore response properties.",
                    ImpactedAsset = "SupplierApi.dcn",
                    SchemaChanges =
                    [
                        "+ response.200.complianceTier (string)",
                        "+ response.200.esgScore (number, 0..100)"
                    ]
                },
                new ApiEndpointDiff
                {
                    Method = "PUT",
                    Path = "/suppliers/{supplierId}",
                    ChangeType = ApiDiffChangeType.Unchanged,
                    Summary = "Signature unchanged from 2.4.0.",
                    ImpactedAsset = "—",
                    SchemaChanges = ["No request or response schema delta."]
                },
                new ApiEndpointDiff
                {
                    Method = "GET",
                    Path = "/suppliers/{supplierId}/rating",
                    ChangeType = ApiDiffChangeType.Added,
                    Summary = "New real-time supplier reliability & SLA rating endpoint.",
                    ImpactedAsset = "OrderFulfillment.bpmn (optional enhancement)",
                    SchemaChanges =
                    [
                        "+ GET /suppliers/{supplierId}/rating",
                        "+ response.200: { onTimeRate, defectRate, slaGrade, evaluatedOrders }"
                    ]
                },
                new ApiEndpointDiff
                {
                    Method = "DELETE",
                    Path = "/suppliers/{supplierId}/legacy-contact",
                    ChangeType = ApiDiffChangeType.Breaking,
                    Summary = "Removed deprecated legacy-contact endpoint (migrate to /contacts).",
                    ImpactedAsset = "None in current project",
                    SchemaChanges =
                    [
                        "- DELETE /suppliers/{supplierId}/legacy-contact (removed in 2.5.0)"
                    ]
                }
            ],
            ImpactedAssets = CreateSupplierImpactedAssets()
        };
    }

    public static ApiIntegrationModel CreateWarehouseApi()
    {
        return new ApiIntegrationModel
        {
            Id = "api-warehouse",
            Name = "Warehouse API",
            Description = "Real-time bin inventory lookup, stock reservation holds, and outbound shipment tracking across fulfillment centers.",
            BaseUrl = "https://api.warehouse.puya.internal",
            SourceUrl = "https://api.warehouse.puya.internal/openapi/v1/spec.json",
            AuthScheme = "Bearer Token",
            CurrentVersion = "1.2.0",
            AvailableVersion = "1.2.0",
            HasPendingUpgrade = false,
            SpecFormat = "OpenAPI 3.1",
            ImportedAt = "Just now",
            LastCheckedAt = "Just now",
            SpecHash = "sha256:31f8d4...a209",
            Operations =
            [
                new ApiOperationSpec
                {
                    OperationId = "ListWarehouses",
                    Method = "GET",
                    Path = "/warehouses",
                    Tag = "Facilities",
                    Summary = "List active fulfillment centers and capacity",
                    Description = "Returns operational warehouses, region codes, and cold-chain capabilities.",
                    AuthScheme = "BearerToken",
                    DefaultDcnName = "ListWarehouses",
                    DefaultUinName = "WarehouseDirectory",
                    Parameters =
                    [
                        new ApiParameterSpec { Name = "region", Location = "Query", Type = "string", Required = false, Description = "Filter facilities by region code (US-EAST, EU-WEST)." }
                    ],
                    RequestSchemaJson = "// GET request — optional region query parameter",
                    ResponseSchemaJson = """
{
  "warehouses": [
    { "code": "WH-EAST-01", "city": "Newark", "utilizationPct": 72 },
    { "code": "WH-WEST-02", "city": "Reno", "utilizationPct": 54 }
  ]
}
"""
                },
                new ApiOperationSpec
                {
                    OperationId = "GetInventoryBySku",
                    Method = "GET",
                    Path = "/inventory/{sku}",
                    Tag = "Inventory",
                    Summary = "Check real-time available stock by SKU",
                    Description = "Returns on-hand, reserved, and immediately allocatable units across bins.",
                    AuthScheme = "BearerToken",
                    DefaultDcnName = "GetInventoryBySku",
                    DefaultUinName = "InventoryLookup",
                    Parameters =
                    [
                        new ApiParameterSpec { Name = "sku", Location = "Path", Type = "string", Required = true, Description = "Catalog SKU code (e.g. HW-WS-4090)." },
                        new ApiParameterSpec { Name = "warehouseCode", Location = "Query", Type = "string", Required = false, Description = "Scope query to a single facility." }
                    ],
                    RequestSchemaJson = "// GET request — sku path parameter required",
                    ResponseSchemaJson = """
{
  "sku": "HW-WS-4090",
  "availableUnits": 46,
  "reservedUnits": 12,
  "primaryBin": "B-14-08",
  "warehouseCode": "WH-WEST-02"
}
"""
                },
                new ApiOperationSpec
                {
                    OperationId = "CreateStockReservation",
                    Method = "POST",
                    Path = "/reservations",
                    Tag = "Reservations",
                    Summary = "Reserve inventory units for a purchase order",
                    Description = "Places a TTL-backed hold on requested SKU units prior to order dispatch.",
                    AuthScheme = "BearerToken",
                    DefaultDcnName = "CreateStockReservation",
                    DefaultUinName = "StockReservationForm",
                    Parameters = [],
                    RequestSchemaJson = """
{
  "orderId": "PO-2026-8841",
  "sku": "HW-WS-4090",
  "quantity": 4,
  "warehouseCode": "WH-WEST-02",
  "holdMinutes": 60
}
""",
                    ResponseSchemaJson = """
{
  "reservationId": "RES-90214",
  "status": "Confirmed",
  "expiresAt": "2026-12-27T12:30:00Z"
}
"""
                },
                new ApiOperationSpec
                {
                    OperationId = "ReleaseReservation",
                    Method = "DELETE",
                    Path = "/reservations/{reservationId}",
                    Tag = "Reservations",
                    Summary = "Cancel an active stock hold",
                    Description = "Immediately releases reserved stock back into available inventory.",
                    AuthScheme = "BearerToken",
                    DefaultDcnName = "ReleaseReservation",
                    DefaultUinName = "CancelReservationModal",
                    Parameters =
                    [
                        new ApiParameterSpec { Name = "reservationId", Location = "Path", Type = "string", Required = true, Description = "Reservation identifier to release." }
                    ],
                    RequestSchemaJson = "// DELETE request — reservationId path parameter",
                    ResponseSchemaJson = """
{
  "reservationId": "RES-90214",
  "status": "Released"
}
"""
                },
                new ApiOperationSpec
                {
                    OperationId = "GetShipmentTracking",
                    Method = "GET",
                    Path = "/shipments/{trackingNo}",
                    Tag = "Dispatch",
                    Summary = "Track outbound parcel status and milestones",
                    Description = "Retrieves carrier scan milestones, ETA, and proof-of-delivery link.",
                    AuthScheme = "BearerToken",
                    DefaultDcnName = "ShipmentTracking",
                    DefaultUinName = "ShipmentStatusCard",
                    Parameters =
                    [
                        new ApiParameterSpec { Name = "trackingNo", Location = "Path", Type = "string", Required = true, Description = "Carrier tracking number." }
                    ],
                    RequestSchemaJson = "// GET request — trackingNo path parameter",
                    ResponseSchemaJson = """
{
  "trackingNo": "TRK-77102944",
  "carrier": "DHL Express",
  "status": "InTransit",
  "eta": "2026-12-29"
}
"""
                }
            ]
        };
    }

    public static ApiIntegrationModel CreateCustomApi(string name, string version, string baseUrl, string sourceUrl, string authScheme)
    {
        var cleanId = new string(name.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
        if (string.IsNullOrWhiteSpace(cleanId)) cleanId = Guid.NewGuid().ToString("N")[..6];

        return new ApiIntegrationModel
        {
            Id = $"api-{cleanId}",
            Name = name.Trim(),
            Description = $"Imported OpenAPI 3.1 integration for {name.Trim()}.",
            BaseUrl = baseUrl.Trim().TrimEnd('/'),
            SourceUrl = string.IsNullOrWhiteSpace(sourceUrl) ? $"{baseUrl.Trim().TrimEnd('/')}/openapi.json" : sourceUrl.Trim(),
            AuthScheme = authScheme,
            CurrentVersion = string.IsNullOrWhiteSpace(version) ? "1.0.0" : version.Trim(),
            AvailableVersion = string.IsNullOrWhiteSpace(version) ? "1.0.0" : version.Trim(),
            HasPendingUpgrade = false,
            SpecFormat = "OpenAPI 3.1",
            ImportedAt = "Just now",
            LastCheckedAt = "Just now",
            SpecHash = $"sha256:{Guid.NewGuid().ToString("N")[..6]}...{Guid.NewGuid().ToString("N")[..4]}",
            Operations =
            [
                new ApiOperationSpec
                {
                    OperationId = "GetResources",
                    Method = "GET",
                    Path = "/v1/resources",
                    Tag = "Resources",
                    Summary = $"List resources from {name.Trim()}",
                    Description = "Returns paged collection from imported specification.",
                    AuthScheme = authScheme.Replace(" ", string.Empty),
                    DefaultDcnName = $"{cleanId.Replace("-", string.Empty)}List",
                    DefaultUinName = $"{cleanId.Replace("-", string.Empty)}ListView",
                    ResponseSchemaJson = """
{
  "items": [
    { "id": "RES-001", "name": "Primary Record", "status": "Active" }
  ]
}
"""
                },
                new ApiOperationSpec
                {
                    OperationId = "CreateResource",
                    Method = "POST",
                    Path = "/v1/resources",
                    Tag = "Resources",
                    Summary = $"Create a resource in {name.Trim()}",
                    Description = "Submits a new record to the upstream REST API.",
                    AuthScheme = authScheme.Replace(" ", string.Empty),
                    DefaultDcnName = $"Create{cleanId.Replace("-", string.Empty)}",
                    DefaultUinName = $"Create{cleanId.Replace("-", string.Empty)}Form",
                    RequestSchemaJson = """
{
  "name": "New Record",
  "category": "Standard"
}
""",
                    ResponseSchemaJson = """
{
  "id": "RES-002",
  "created": true
}
"""
                }
            ]
        };
    }

    public static List<ApiImpactedAssetChange> CreateSupplierImpactedAssets()
    {
        return
        [
            new ApiImpactedAssetChange
            {
                Id = "impact-create-supplier-dcn",
                AssetFileName = "CreateSupplier.dcn",
                Kind = AssetKind.Dcn,
                Severity = "Review Required",
                Summary = "Adds optional taxRegion request parameter mapping and bumps OpenApiRef to supplier-api@2.5.0.",
                TriggeringEndpoint = "POST /suppliers",
                AddedLines = 2,
                ModifiedLines = 1,
                Decision = AssetChangeDecision.Pending,
                BeforeXml = """
<?xml version="1.0" encoding="UTF-8"?>
<DataConnector xmlns="http://schemas.puya.studio/dcn/2025/04"
               Name="CreateSupplier"
               Protocol="REST"
               OpenApiRef="supplier-api@2.4.0">
  <Connection BaseUrl="https://api.suppliers.puya.internal" Auth="OAuth2ClientCredentials" TimeoutMs="8000" />
  <Operations>
    <Operation Id="CreateSupplier" Method="POST" Path="/suppliers">
      <Body Format="Json">
        <Map Source="LegalName" Target="$.legalName" Required="true" />
        <Map Source="TaxId" Target="$.taxId" Required="true" />
        <Map Source="ContactEmail" Target="$.contactEmail" Required="true" />
      </Body>
      <Response Entity="SupplierCreatedResponse">
        <Map Source="$.id" Target="SupplierId" />
        <Map Source="$.status" Target="OnboardingStatus" />
      </Response>
    </Operation>
  </Operations>
</DataConnector>
""",
                AfterXml = """
<?xml version="1.0" encoding="UTF-8"?>
<DataConnector xmlns="http://schemas.puya.studio/dcn/2025/04"
               Name="CreateSupplier"
               Protocol="REST"
               OpenApiRef="supplier-api@2.5.0">
  <Connection BaseUrl="https://api.suppliers.puya.internal" Auth="OAuth2ClientCredentials" TimeoutMs="8000" />
  <Operations>
    <Operation Id="CreateSupplier" Method="POST" Path="/suppliers">
      <Body Format="Json">
        <Map Source="LegalName" Target="$.legalName" Required="true" />
        <Map Source="TaxId" Target="$.taxId" Required="true" />
        <Map Source="TaxRegion" Target="$.taxRegion" Required="false" />
        <Map Source="ContactEmail" Target="$.contactEmail" Required="true" />
      </Body>
      <Response Entity="SupplierCreatedResponse">
        <Map Source="$.id" Target="SupplierId" />
        <Map Source="$.status" Target="OnboardingStatus" />
      </Response>
    </Operation>
  </Operations>
</DataConnector>
"""
            },
            new ApiImpactedAssetChange
            {
                Id = "impact-supplier-onboarding-uin",
                AssetFileName = "SupplierOnboarding.uin",
                Kind = AssetKind.Uin,
                Severity = "Review Required",
                Summary = "Adds Tax Region select control bound to TaxRegion for POST /suppliers v2.5.0 schema alignment.",
                TriggeringEndpoint = "POST /suppliers",
                AddedLines = 1,
                ModifiedLines = 1,
                Decision = AssetChangeDecision.Pending,
                BeforeXml = """
<?xml version="1.0" encoding="UTF-8"?>
<Page xmlns="http://schemas.puya.studio/ui/2025/04"
      Id="SupplierOnboardingPage"
      Title="Supplier Onboarding"
      ConnectorRef="CreateSupplier.dcn">
  <Section Title="Vendor Registration" Columns="2">
    <TextField Binding="LegalName" Label="Legal Entity Name" Required="true" />
    <TextField Binding="TaxId" Label="Tax Identifier" Required="true" />
    <TextField Binding="ContactEmail" Label="Primary Contact Email" Required="true" />
  </Section>
  <Actions>
    <Button Text="Register Supplier" Appearance="Primary" Action="CompleteTask" />
  </Actions>
</Page>
""",
                AfterXml = """
<?xml version="1.0" encoding="UTF-8"?>
<Page xmlns="http://schemas.puya.studio/ui/2025/04"
      Id="SupplierOnboardingPage"
      Title="Supplier Onboarding"
      ConnectorRef="CreateSupplier.dcn"
      SchemaSyncVersion="supplier-api@2.5.0">
  <Section Title="Vendor Registration" Columns="2">
    <TextField Binding="LegalName" Label="Legal Entity Name" Required="true" />
    <TextField Binding="TaxId" Label="Tax Identifier" Required="true" />
    <SelectField Binding="TaxRegion" Label="Tax Region" Options="EU-DE,EU-FR,US-CA,APAC" />
    <TextField Binding="ContactEmail" Label="Primary Contact Email" Required="true" />
  </Section>
  <Actions>
    <Button Text="Register Supplier" Appearance="Primary" Action="CompleteTask" />
  </Actions>
</Page>
"""
            },
            new ApiImpactedAssetChange
            {
                Id = "impact-supplier-api-dcn",
                AssetFileName = "SupplierApi.dcn",
                Kind = AssetKind.Dcn,
                Severity = "Auto-Safe",
                Summary = "Maps new complianceTier and esgScore fields from GET /suppliers/{supplierId} response.",
                TriggeringEndpoint = "GET /suppliers/{supplierId}",
                AddedLines = 2,
                ModifiedLines = 1,
                Decision = AssetChangeDecision.Approved,
                BeforeXml = """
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
""",
                AfterXml = """
<?xml version="1.0" encoding="UTF-8"?>
<DataConnector xmlns="http://schemas.puya.studio/dcn/2025/04"
               Name="SupplierApi"
               Protocol="REST"
               OpenApiRef="supplier-api@2.5.0">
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
        <Map Source="$.complianceTier" Target="ComplianceTier" />
        <Map Source="$.esgScore" Target="EsgScore" />
      </Response>
    </Operation>
  </Operations>
</DataConnector>
"""
            }
        ];
    }

    public static string GenerateDcnXml(ApiIntegrationModel api, ApiOperationSpec op, string assetName)
    {
        var paramLines = op.Parameters.Count == 0
            ? string.Empty
            : "\n      <Parameters>\n" +
              string.Join("\n", op.Parameters.Select(p =>
                  $"        <Param Name=\"{p.Name}\" In=\"{p.Location}\" Type=\"{p.Type}\" Required=\"{(p.Required ? "true" : "false")}\" />")) +
              "\n      </Parameters>";

        return $"""
<?xml version="1.0" encoding="UTF-8"?>
<DataConnector xmlns="http://schemas.puya.studio/dcn/2025/04"
               Name="{assetName}"
               Protocol="REST"
               OpenApiRef="{api.Id}@{api.CurrentVersion}">
  <Connection BaseUrl="{api.BaseUrl}" Auth="{op.AuthScheme}" TimeoutMs="5000" />
  <Operations>
    <Operation Id="{op.OperationId}" Method="{op.Method}" Path="{op.Path}">{paramLines}
      <Response Entity="{op.OperationId}Result" />
    </Operation>
  </Operations>
</DataConnector>
""";
    }

    public static string GenerateUinXml(ApiIntegrationModel api, ApiOperationSpec op, string assetName)
    {
        var connectorRef = string.IsNullOrWhiteSpace(op.DefaultDcnName) ? $"{op.OperationId}.dcn" : $"{op.DefaultDcnName}.dcn";
        return $"""
<?xml version="1.0" encoding="UTF-8"?>
<Page xmlns="http://schemas.puya.studio/ui/2025/04"
      Id="{assetName}Page"
      Title="{op.Summary}"
      ConnectorRef="{connectorRef}"
      OpenApiRef="{api.Id}@{api.CurrentVersion}">
  <Section Title="{op.Tag} Details" Columns="2">
    <TextField Binding="ReferenceId" Label="Reference ID" Required="true" />
    <TextField Binding="DisplayName" Label="Name / Title" Required="true" />
    <TextField Binding="Notes" Label="Notes" Rows="2" />
  </Section>
  <Actions>
    <Button Text="Save Draft" Appearance="Secondary" Action="SaveDraft" />
    <Button Text="Submit" Appearance="Primary" Action="CompleteTask" />
  </Actions>
</Page>
""";
    }
}
