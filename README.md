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

### 2. Bluent Messenger (`src/Messenger`)
A modern, minimal messenger look-and-feel showcase powered purely by dummy in-memory data — designed to highlight **Bluent v3** surfaces, typography, presence, reactions, themes, and RTL ergonomics without backend complexity.

**Highlights:**
- Slim Fluent navigation rail (**Chats**, **Chat Rooms**, **Contacts**, **Settings**) with live unread badge
- Conversation list with instant search, filter chips (`All`, `Unread`, `Groups`, `Pinned`), compact density toggle, and typing/presence indicators
- Classic Yahoo-inspired **Chat Rooms** directory with category filters (`All`, `Lounge`, `Tech & Dev`, `Design`, `Music`, `Gaming`), join/leave flow, Create Room dialog, room topic banner, and live participant list with one-click private messaging
- Message thread with date dividers, bubbles, attachments, hover reactions, message pinning, emoji picker popover, sample file attach, and a classic **Buzz** shake button
- Toggleable Details pane (overview/mute/pin/pinned messages, shared files, members)
- Contacts directory & Appearance/Preferences page with instant **Light / Dark / Brand** themes and **English LTR ↔ Persian RTL**

## Run Locally

```bash
dotnet run --project src/CashflowStudio/Bluent.CashflowStudio.csproj
dotnet run --project src/Messenger/Bluent.Messenger.csproj
```
