# Bluent Showcases

Standalone, frontend-only Blazor WebAssembly showcase applications consuming the published **Bluent v3 (`3.0.0-beta.2`)** NuGet packages directly from NuGet.org.

## Showcases

### 1. Cashflow Studio (`src/CashflowStudio`)
A local-first financial & liquidity command center following **Microsoft Fluent 2 Design** principles with zero backend required (`localStorage` + JSON/CSV import-export, instant **Light / Dark / Brand** themes, and **English LTR ↔ Persian RTL** switching).

**Packages exercised (`3.0.0-beta.2`):**
- `Bluent.UI.Core`
- `Bluent.UI` (`NavList`, `Breadcrumb`, `TileLayout`, `Card`, `Badge`, `MessageBar`, `ProgressBar`, `ActionCard`, `DataGrid`, `DataPager`, `Toolbar`, `TextField`, `NumericField`, `DateField`, `TimeField`, `MaskedField`, `OtpField`, `SelectField`, `RadioGroup`, `Checkbox`, `Switch`, `Slider`, `RangeSlider`, `Tag`, `TabList`, `Accordion`, `Calendar`, `Wizard`, `Drawer`, `Dialog`, `Popover`, `Toast`, `Tree`, `FileSelect`, `Avatar`, `Skeleton`, `PropertyEditor`)
- `Bluent.UI.Charts` (`Chart`, `Dataset`, `Gauge`, `Legend`, `Title`, `Tooltip`)
- `Bluent.UI.Diagrams` (`Diagram`, `DrawingCanvas`, `DrawRectangleNodeTool`, `DrawCircleNodeTool`, `DrawDiagramConnectorTool`)
- `Bluent.UI.Utilities` (`AppBusyIndicator`)

## Run Locally

```bash
dotnet run --project src/CashflowStudio/Bluent.CashflowStudio.csproj
```
