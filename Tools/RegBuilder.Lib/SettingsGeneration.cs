using System.Text.Json;
using System.Text.Json.Serialization;

namespace RegBuilder.Lib;

/// <summary>
/// Generates and writes application files described by a RegBuilder settings file.
/// </summary>
static public class SettingsGeneration
{
    static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true
    };

    /// <summary>
    /// Resolves paths relative to the settings file and generates all projects before writing any files.
    /// </summary>
    static public IReadOnlyDictionary<string, string> Run(string SettingsFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(SettingsFilePath);
        SettingsFilePath = Path.GetFullPath(SettingsFilePath);
        string DirectoryPath = Path.GetDirectoryName(SettingsFilePath);
        Settings Settings = Read(File.ReadAllText(SettingsFilePath));

        Dictionary<string, string> Files = new(OperatingSystem.IsWindows()
            ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        foreach (Project Project in Settings.Projects)
        {
            string SchemaPath = Path.GetFullPath(Project.SchemaFilePath, DirectoryPath);
            string Destination = Path.GetFullPath(Project.OutputFolderPath, DirectoryPath);
            string[] References = (Project.ReferenceFilePaths ?? [])
                .Select(PathName => File.ReadAllText(Path.GetFullPath(PathName, DirectoryPath))).ToArray();
            ReferenceEnums Enums = new((Project.AssemblyFilePaths ?? [])
                .Select(PathName => Path.GetFullPath(PathName, DirectoryPath)));
            foreach ((string Name, string Source) in SourceGenerator.Generate(
                File.ReadAllText(SchemaPath), Project.NamespaceName, Project.SchemaVersion, References, GetTargets(Project), Enums))
            {
                string FilePath = Path.Combine(Destination, Name);
                if (!Files.TryAdd(FilePath, Source))
                {
                    throw new FormatException($"Multiple projects generate '{FilePath}'.");
                }
            }
        }

        WriteFiles(Files);
        return Files;
    }

    /// <summary>Reads the settings document using the same JSON format as terminal generation.</summary>
    static public Settings Read(string Json)
    {
        Settings Document = JsonSerializer.Deserialize<Settings>(Json, Options)
            ?? throw new FormatException("The settings file is empty.");
        Validate(Document);
        return Document;
    }

    /// <summary>Serializes a valid settings document for saving.</summary>
    static public string Serialize(Settings Document)
    {
        Validate(Document);
        return JsonSerializer.Serialize(Document, Options) + Environment.NewLine;
    }

    /// <summary>Describes the files that the selected targets will produce.</summary>
    static public string DescribeOutputs(Project Project)
    {
        var Artifacts = SourceGenerator.GetArtifacts(Project.SchemaVersion);
        return JsonSerializer.Serialize(GetTargets(Project).Select(Target => new
        {
            TargetName = Target,
            Project.OutputFolderPath,
            Artifacts = Artifacts.Where(Artifact => string.Equals(Artifact.Target, Target, StringComparison.OrdinalIgnoreCase))
                .Select(Artifact => Artifact.FileName).ToArray()
        }), Options);
    }

    /// <summary>Uses the original Data and Desktop output set for settings saved before targets were introduced.</summary>
    static string[] GetTargets(Project Project)
    {
        return Project.TargetNames ?? ["Data", "Desktop"];
    }

    /// <summary>Checks the required fields in each project.</summary>
    static void Validate(Settings Document)
    {
        if (Document.Projects == null || Document.Projects.Length == 0)
        {
            throw new FormatException("The settings file must contain at least one project.");
        }

        foreach (Project Project in Document.Projects)
        {
            if (Project == null || string.IsNullOrWhiteSpace(Project.SchemaFilePath)
                || string.IsNullOrWhiteSpace(Project.OutputFolderPath)
                || string.IsNullOrWhiteSpace(Project.NamespaceName) || Project.SchemaVersion < 1)
            {
                throw new FormatException("Each project needs a schema file, output folder, namespace and positive schema version.");
            }

            string[] Targets = GetTargets(Project);
            if (Targets.Length == 0 || Targets.Any(Target => !new[] { "Data", "Desktop", "Web" }.Contains(Target, StringComparer.OrdinalIgnoreCase))
                || Targets.Distinct(StringComparer.OrdinalIgnoreCase).Count() != Targets.Length)
            {
                throw new FormatException("Select one or more unique output targets: Data, Desktop, Web.");
            }

            if (Project.ReferenceFilePaths?.Any(string.IsNullOrWhiteSpace) == true
                || Project.AssemblyFilePaths?.Any(string.IsNullOrWhiteSpace) == true)
            {
                throw new FormatException("Reference file paths cannot be empty.");
            }
        }
    }

    /// <summary>
    /// Stages output files beside their destinations before replacing the generated files.
    /// </summary>
    static void WriteFiles(Dictionary<string, string> Files)
    {
        List<(string Temporary, string Destination)> Staged = [];
        try
        {
            foreach ((string PathName, string Content) in Files)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PathName));
                string Temporary = PathName + "." + Guid.NewGuid().ToString("N") + ".tmp";
                Staged.Add((Temporary, PathName));
                File.WriteAllText(Temporary, Content);
            }

            foreach ((string Temporary, string Destination) in Staged)
            {
                File.Move(Temporary, Destination, overwrite: true);
            }
        }
        finally
        {
            foreach (var FilePair in Staged)
            {
                File.Delete(FilePair.Temporary);
            }
        }
    }

    /// <summary>The list of projects in a settings file.</summary>
    public sealed class Settings
    {
        /// <summary>The projects to generate.</summary>
        public Project[] Projects { get; set; }
    }

    /// <summary>The input and output configuration for one project.</summary>
    public sealed class Project
    {
        /// <summary>The path of the schema to read.</summary>
        public string SchemaFilePath { get; set; }

        /// <summary>The namespace emitted in each generated file.</summary>
        public string NamespaceName { get; set; }

        /// <summary>The version number emitted in the filenames and classes.</summary>
        public int SchemaVersion { get; set; }

        /// <summary>The selected output targets. An omitted value selects Data and Desktop.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[] TargetNames { get; set; }

        /// <summary>The external SQL schema files used to resolve references.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[] ReferenceFilePaths { get; set; }

        /// <summary>The .NET assemblies used to resolve short enum names during generation.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string[] AssemblyFilePaths { get; set; }

        /// <summary>The destination folder for the generated files.</summary>
        public string OutputFolderPath { get; set; }
    }
}
