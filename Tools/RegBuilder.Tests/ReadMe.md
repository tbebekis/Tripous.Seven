# RegBuilder.Tests

Tests for the RegBuilder parser, source generation and settings workflow.

## Coverage

- [SchemaParserTests.cs](SchemaParserTests.cs) checks schema parsing and relationships.
- [RegistrySourceGeneratorTests.cs](RegistrySourceGeneratorTests.cs) and [SchemaSourceGeneratorTests.cs](SchemaSourceGeneratorTests.cs) check the emitted C#.
- [SettingsGenerationTests.cs](SettingsGenerationTests.cs) checks output paths, references, enum resolution and targets in isolated temporary folders.

The project also uses the real [sample schema](../RegBuilder.Sample/Schema1.sql).

## Run the tests

From the repository root with the .NET 10 SDK:

```bash
dotnet test "Tools/RegBuilder.Tests"
```
