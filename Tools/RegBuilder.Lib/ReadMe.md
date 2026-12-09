# RegBuilder.Lib

Shared parser and C# source generator behind RegBuilder terminal mode and the Avalonia editor.

## Entry points

- [SourceGenerator.cs](SourceGenerator.cs) takes SQL, namespace and version and returns generated source by filename. The default preview emits Data and Desktop output.
- [SettingsGeneration.cs](SettingsGeneration.cs) runs the selected targets for all projects and writes their generated files.
- [SchemaParser.cs](SchemaParser.cs) reads table definitions and resolves schema references.

See the [settings guide](../RegBuilder/ReadMe.md#settings-file), [syntax reference](../RegBuilder/RegBuilderSyntax.md) and [test project](../RegBuilder.Tests/ReadMe.md).

## Build

From the repository root with the .NET 10 SDK:

```bash
dotnet build "Tools/RegBuilder.Lib"
```
