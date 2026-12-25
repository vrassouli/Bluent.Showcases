# Bluent Showcases

Standalone, frontend-only Blazor WebAssembly showcase applications consuming the published **Bluent v3 (`3.0.0-beta.3`)** NuGet packages directly from NuGet.org.

## Showcases

### 1. Cashflow Studio (`src/CashflowStudio`)
A local-first financial & liquidity command center following **Microsoft Fluent 2 Design** principles with zero backend required (`localStorage` + JSON/CSV import-export, instant **Light / Dark / Brand** themes, and **English LTR ↔ Persian RTL** switching).

**Packages exercised (`3.0.0-beta.3`):**
- `Bluent.UI.Core`
- `Bluent.UI` (`NavList`, `Breadcrumb`, `TileLayout`, `Card`, `Badge`, `MessageBar`, `ProgressBar`, `ActionCard`, `DataGrid`, `DataPager`, `Toolbar`, `TextField`, `NumericField`, `DateField`, `TimeField`, `MaskedField`, `OtpField`, `SelectField`, `RadioGroup`, `Checkbox`, `Switch`, `Slider`, `RangeSlider`, `Tag`, `TabList`, `Accordion`, `Calendar`, `Wizard`, `Drawer`, `Dialog`, `Popover`, `Toast`, `Tree`, `FileSelect`, `Avatar`, `Skeleton`, `PropertyEditor`)
- `Bluent.UI.Charts` (`Chart`, `Dataset`, `Gauge`, `Legend`, `Title`, `Tooltip`)
- `Bluent.UI.Diagrams` (`Diagram`, `DrawingCanvas`, `DrawRectangleNodeTool`, `DrawCircleNodeTool`, `DrawDiagramConnectorTool`)
- `Bluent.UI.Utilities` (`AppBusyIndicator`)

### 2. Bluent Messenger (`src/Messenger`)
A modern, minimal messenger look-and-feel showcase powered purely by dummy in-memory data — designed to highlight **Bluent v3** surfaces, typography, presence, reactions, themes, and RTL ergonomics without backend complexity.

**Highlights:**
- Slim Fluent navigation rail (**Chats**, **Chat Rooms**, **Contacts**, **Settings**) with live unread badge
- Conversation list with instant search, filter chips (`All`, `Unread`, `Groups`, `Pinned`), compact density toggle, and typing/presence indicators
- Classic Yahoo-inspired **Chat Rooms** directory with category filters (`All`, `Lounge`, `Tech & Dev`, `Design`, `Music`, `Gaming`), join/leave flow, Create Room dialog, room topic banner, and live participant list with one-click private messaging
- Message thread with date dividers, bubbles, attachments, hover reactions, message pinning, emoji picker popover, sample file attach, and a classic **Buzz** shake button
- Toggleable Details pane (overview/mute/pin/pinned messages, shared files, members)
- Contacts directory & Appearance/Preferences page with instant **Light / Dark / Brand** themes and **English LTR ↔ Persian RTL**

### 3. PuyaStudio (`src/PuyaStudio`)
A desktop-first, strictly English/LTR low-code BPMN 2.0, Phase 1 XML UI (`.uin`), and Data Connector (`.dcn`) engineering IDE showcase built on **Bluent v3 (`3.0.0-beta.3`)** with pure in-memory mock data and a responsive **Mobile Companion Dashboard** on viewports `< 768px`.

**Highlights & Bluent v3 Components:**
- **Desktop IDE Shell**: `SplitPanelContainer` + `DockPanel` / `DockBar` / `DockContainer` (Pinned & Floating modes) for Project Explorer (`Tree` / `TreeItem`), Contextual Inspector (`PropertyEditor` with `CommandManager` Undo/Redo), and Bottom Workbench (`TabList` for Problems, Console, Output)
- **Multi-Document Workspace**: `MdiTabList` (`Reorderable="true"`), `IMdiService`, `IMdiDocument`, `Toolbar` (`SaveToolbarButton`, `UndoToolbarButton`, `RedoToolbarButton`, `MdiTabToolbarItem`), and `Ctrl+K` Command Palette (`Dialog`)
- **Mutually Exclusive Authoring Modes**: `[ Designer | XML ]` for BPMN 2.0 (`Bluent.UI.Diagrams`) and Data Connectors (with live test sandbox); `[ XML | Preview ]` for Phase 1 `.uin` forms (`http://schemas.puya.studio/ui/2025/04`) with interactive runtime preview
- **Operations & Governance**: Pending Publication queue (Publish / Revert / Publish All), OpenAPI Version Comparison (`Supplier API 2.4.0 → 2.5.0`), Execution Runners (`DataGrid` + Register Runner dialog), Discovery Catalog, Access Policies, and Light/Dark themes
- **Mobile Companion Dashboard (`MediaQuery`)**: Switches automatically on `< 768px` to an operational dashboard (Pending Publication, Runners, API Diff, interactive UIN Preview) instead of cramping desktop IDE/XML editors on phones

## Run Locally

```bash
dotnet run --project src/CashflowStudio/Bluent.CashflowStudio.csproj
dotnet run --project src/Messenger/Bluent.Messenger.csproj
dotnet run --project src/PuyaStudio/Bluent.PuyaStudio.csproj
```
