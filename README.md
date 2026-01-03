# Type Browser (WPF)

Type Browser is a **.NET 8 WPF desktop tool** for exploring large .NET type libraries.

It takes a flat text file of **fully-qualified .NET type names** (one per line) and turns it into an **interactive, searchable tree** of namespaces → types → nested types. It’s built to stay responsive with **tens of thousands** of entries.

## Why

Many tools can *dump* a list of types (reflection, PowerShell, etc.), but it’s hard to:

- see the **namespace hierarchy** in context
- quickly **search** and keep results grouped under their namespaces
- **reuse fully-qualified names** in other tools or configuration

Type Browser is meant to be a small “sidecar” app you keep open while working—browse, search, and copy type names as you go.

## Features

- **Hierarchical TreeView** from a flat list of type names (namespaces → types → nested types)
- **Incremental search** that filters while preserving hierarchy (matches + ancestors)
- **Virtualized UI** for large trees (recycling virtualization enabled)
- **Pretty generics** option: renders `Dictionary<TKey,TValue>` instead of `Dictionary`2
- **Copy to clipboard**: double-click a type to copy its fully-qualified name
- **Drag & drop** type names as plain text (useful for node editors / config tools)
- **Auto-reload**: watches the source file with `FileSystemWatcher` and refreshes with a debounce

## Getting started

### Prerequisites

- Windows 10/11
- **.NET 8 SDK** (or Visual Studio 2022 with the .NET desktop workload)
- Visual Studio 2022 17.8+ recommended for development

### Build & run

**Visual Studio**
1. Open `TypeBrowser.sln`
2. Set `TypeBrowser.Wpf` as the startup project
3. Press **F5**

**CLI**
```bash
cd TypeBrowser.Wpf
dotnet build
dotnet run
```

> WPF apps require Windows; `dotnet run` must be executed on a Windows machine.

## Input file

### File format

A plain text file with **one fully-qualified type name per line**, for example:

```text
System.String
System.Collections.Generic.Dictionary`2
System.Text.Json.Serialization.JsonConverter`1+Factory
```

Notes:
- Nested types use `+` (matching `Type.FullName` conventions).
- Generic arity is represented with a backtick: ``Foo`3``.
- The parser also strips common backslash escaping (for example: `\+`, `\\_`, or a backslash before other symbols) to make it friendlier to certain PowerShell/text export pipelines.

### Where the app looks

By default, the app loads `cscls.txt` from the application base directory:

```csharp
// ViewModels/MainViewModel.cs
new TypeLibraryService(Path.Combine(AppContext.BaseDirectory, "cscls.txt"))
```

This repo includes a sample file at:

- `TypeBrowser.Wpf/Data/cscls.txt`

If you want the sample file to “just work” without changing code, set its output name to `cscls.txt`:

```xml
<!-- TypeBrowser.Wpf/TypeBrowser.Wpf.csproj -->
<ItemGroup>
  <None Include="Data\cscls.txt">
    <CopyToOutputDirectory>Always</CopyToOutputDirectory>
    <TargetPath>cscls.txt</TargetPath>
  </None>
</ItemGroup>
```

Alternatively, point `MainViewModel` at `Data\cscls.txt` for local debugging.

### Generating a type list (PowerShell)

Dump public types from a single assembly:

```powershell
$asm = [System.Reflection.Assembly]::LoadFrom("path\to\YourLibrary.dll")
$asm.GetTypes() |
  Where-Object { $_.FullName } |
  Select-Object -ExpandProperty FullName |
  Sort-Object -Unique |
  Set-Content -Encoding UTF8 types.txt
```

If you have multiple assemblies, you can iterate over a folder of DLLs and merge the results:

```powershell
$types =
  Get-ChildItem -Path ".\bin\Release" -Filter *.dll -Recurse |
  ForEach-Object {
    try {
      $a = [System.Reflection.Assembly]::LoadFrom($_.FullName)
      $a.GetTypes()
    } catch { @() }
  } |
  Where-Object { $_.FullName } |
  Select-Object -ExpandProperty FullName

$types | Sort-Object -Unique | Set-Content -Encoding UTF8 types.txt
```

## Using the app

- **Search**: type into the search box to filter the tree (case-insensitive substring match).
- **Pretty generics**: toggles display formatting for generic arity (`Foo`2 → `Foo<T1,T2>`).
- **Copy**: double-click a type node to copy the fully-qualified name to the clipboard.
- **Drag & drop**: drag a type node to other apps as plain text.
  - The drag behavior is implemented in `MainWindow.xaml.cs`. If you customize the XAML, ensure the `TreeView` has `MouseMove="Tree_MouseMove"` wired up.
- **Auto reload**: update the input file and the UI refreshes automatically after a short debounce.

## Architecture

The project follows a simple MVVM structure:

- **Models**
  - `TypeNode`: in-memory representation of a namespace/type node
- **Services**
  - `TypeTreeParser`: parses and builds the hierarchical tree efficiently
  - `TypeLibraryService`: file-backed loader + `FileSystemWatcher` with debounced reloads
- **ViewModels**
  - `MainViewModel`: owns the full model + filtered view, debounced search via `DispatcherTimer`
  - `TypeNodeViewModel`: UI-facing wrapper with display name formatting and expansion state
- **Views**
  - `MainWindow.xaml`: virtualized `TreeView` with a hierarchical data template

## Project layout

```text
TypeBrowser.sln
TypeBrowser.Wpf/
  App.xaml
  MainWindow.xaml
  Data/
    cscls.txt
  Models/
  Services/
  Utilities/
  ViewModels/
```

## Roadmap ideas

- File picker / MRU list for switching between type lists
- Better generic pretty-printing (real generic parameter names where possible)
- Regex / tokenized search modes
- Context menu actions (copy full name, copy namespace, copy simple name)
- Persist UI state (expanded nodes, last search term, window layout)

## Contributing

Issues and pull requests are welcome. If you have a performance-heavy type library and can share an anonymized type list, it’s especially helpful for testing.

## License

No license file is included yet. If you intend to open-source this repository, add a `LICENSE` file (MIT/Apache-2.0 are common choices) and update this section.
