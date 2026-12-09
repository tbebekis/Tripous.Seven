using System.Text.Json;
using RegBuilder.Lib;
using Xunit;

namespace RegBuilder.Tests;

/// <summary>Checks the settings workflow shared by the terminal and the desktop application.</summary>
public sealed class SettingsGenerationTests
{
    /// <summary>Generates the sample into separate folders using paths relative to the settings file.</summary>
    [Fact]
    public void WritesProjectsToTheirConfiguredFolders()
    {
        DirectoryInfo Folder = Directory.CreateTempSubdirectory("regbuilder-tests-");
        try
        {
            string SettingsPath = WriteSettings(Folder, "First", "Second");
            IReadOnlyDictionary<string, string> Files = SettingsGeneration.Run(SettingsPath);

            Assert.Equal(16, Files.Count);
            foreach ((string PathName, string Content) in Files)
            {
                Assert.Equal(Content, File.ReadAllText(PathName));
            }

            Assert.Equal(8, Directory.GetFiles(Path.Combine(Folder.FullName, "First")).Length);
            Assert.Equal(8, Directory.GetFiles(Path.Combine(Folder.FullName, "Second")).Length);
        }
        finally
        {
            Folder.Delete(recursive: true);
        }
    }

    /// <summary>Reports conflicting destinations before replacing any existing output.</summary>
    [Fact]
    public void RejectsConflictingProjectsBeforeWriting()
    {
        DirectoryInfo Folder = Directory.CreateTempSubdirectory("regbuilder-tests-");
        try
        {
            string SettingsPath = WriteSettings(Folder, "Registry", "./Registry");
            DirectoryInfo Output = Folder.CreateSubdirectory("Registry");
            string ExistingFile = Path.Combine(Output.FullName, "SchemaVersion1.cs");
            File.WriteAllText(ExistingFile, "Original content");

            Assert.Throws<FormatException>(() => SettingsGeneration.Run(SettingsPath));
            Assert.Equal("Original content", File.ReadAllText(ExistingFile));
            Assert.Single(Output.GetFiles());
        }
        finally
        {
            Folder.Delete(recursive: true);
        }
    }

    /// <summary>Resolves tables from an external SQL file and writes only the selected artifacts.</summary>
    [Fact]
    public void UsesReferenceSchemasAndSelectedTargets()
    {
        DirectoryInfo Folder = Directory.CreateTempSubdirectory("regbuilder-tests-");
        try
        {
            string Sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"));
            int Split = Sql.IndexOf("/*" + Environment.NewLine + "Module:", StringComparison.Ordinal);
            if (Split < 0)
            {
                Split = Sql.IndexOf("/*", 2, StringComparison.Ordinal);
            }
            File.WriteAllText(Path.Combine(Folder.FullName, "Users.sql"), Sql[..Split].Replace("Reference", ""));
            File.WriteAllText(Path.Combine(Folder.FullName, "Schema1.sql"), Sql[Split..]);

            var Project = new SettingsGeneration.Project
            {
                SchemaFilePath = "Schema1.sql",
                NamespaceName = "RegBuilder.Sample",
                SchemaVersion = 1,
                OutputFolderPath = "Registry",
                TargetNames = ["Data"],
                ReferenceFilePaths = ["Users.sql"]
            };
            string SettingsPath = Path.Combine(Folder.FullName, "Settings.json");
            File.WriteAllText(SettingsPath, SettingsGeneration.Serialize(new SettingsGeneration.Settings { Projects = [Project] }));
            IReadOnlyDictionary<string, string> Files = SettingsGeneration.Run(SettingsPath);

            string Source = Files[Path.Combine(Folder.FullName, "Registry", "SchemaVersion1.cs")];
            Assert.Contains("REFERENCES SYS_APP_USER(Id)", Source);
            Assert.DoesNotContain("TableName = @\"SYS_APP_USER\";", Source);
            Assert.Equal(7, Files.Count);
            using (JsonDocument Output = JsonDocument.Parse(SettingsGeneration.DescribeOutputs(Project)))
            {
                string[] Names = Output.RootElement[0].GetProperty("Artifacts").EnumerateArray().Select(Name => Name.GetString()).ToArray();
                Assert.Equal(Files.Keys.Select(Path.GetFileName), Names);
            }
        }
        finally
        {
            Folder.Delete(recursive: true);
        }
    }

    /// <summary>Qualifies an enum from a reference assembly while keeping the lookup key from SQL.</summary>
    [Fact]
    public void ResolvesAnEnumFromAReferenceAssembly()
    {
        DirectoryInfo Folder = Directory.CreateTempSubdirectory("regbuilder-tests-");
        try
        {
            string Sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"));
            File.WriteAllText(Path.Combine(Folder.FullName, "Schema1.sql"), Sql.Replace("Enum ReservationStatus;", "Enum DayOfWeek;").Replace("EndsAt, ReservationStatus", "EndsAt, DayOfWeek"));
            var Project = new SettingsGeneration.Project
            {
                SchemaFilePath = "Schema1.sql",
                NamespaceName = "RegBuilder.Sample",
                SchemaVersion = 1,
                OutputFolderPath = "Registry",
                AssemblyFilePaths = [Path.GetRelativePath(Folder.FullName, typeof(DayOfWeek).Assembly.Location)]
            };
            string SettingsPath = Path.Combine(Folder.FullName, "Settings.json");
            File.WriteAllText(SettingsPath, SettingsGeneration.Serialize(new SettingsGeneration.Settings { Projects = [Project] }));
            IReadOnlyDictionary<string, string> Files = SettingsGeneration.Run(SettingsPath);

            string Registry = Path.Combine(Folder.FullName, "Registry", "RegistryVersion1");
            Assert.Contains("typeof(global::@System.@DayOfWeek).AssemblyQualifiedName", Files[Registry + ".Lookups.cs"]);
            Assert.Contains("TypeStore.Register(typeof(global::@System.@DayOfWeek))", Files[Registry + ".LookupSources.cs"]);
            Assert.Contains("AddOrUpdateLookup(@\"DayOfWeek\")", Files[Registry + ".Lookups.cs"]);
        }
        finally
        {
            Folder.Delete(recursive: true);
        }
    }

    /// <summary>Writes only WebDesk registrations when Web is the sole selected target.</summary>
    [Fact]
    public void WritesWebFormRegistrationsForTheWebTarget()
    {
        DirectoryInfo Folder = Directory.CreateTempSubdirectory("regbuilder-tests-");
        try
        {
            string Sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"))
                .Replace("Module: Reservation ReservationDataModule", "Module: Reservation ReservationDataModule\nWebForm: Booking /Views/WebForms/Booking.cshtml"
                    + "\nWebItemPage: /Views/WebForms/BookingItem.cshtml\nSecurityLevel: Admin\nIsReadOnly");
            File.WriteAllText(Path.Combine(Folder.FullName, "Schema1.sql"), Sql);
            var Project = new SettingsGeneration.Project
            {
                SchemaFilePath = "Schema1.sql",
                NamespaceName = "RegBuilder.Sample",
                SchemaVersion = 2,
                OutputFolderPath = "Registry",
                TargetNames = ["Web"]
            };
            string SettingsPath = Path.Combine(Folder.FullName, "Settings.json");
            File.WriteAllText(SettingsPath, SettingsGeneration.Serialize(new SettingsGeneration.Settings { Projects = [Project] }));
            var FileEntry = Assert.Single(SettingsGeneration.Run(SettingsPath));

            Assert.Equal("RegistryVersion2.WebForms.cs", Path.GetFileName(FileEntry.Key));
            Assert.Contains("public void RegisterWebForms()", FileEntry.Value);
            Assert.Contains("WebDeskRegistry.AddForm(@\"Booking\", TitleKey: @\"Booking\", Module: @\"Reservation\"", FileEntry.Value);
            Assert.Contains("ViewName: @\"/Views/WebForms/Booking.cshtml\", ItemViewName: @\"/Views/WebForms/BookingItem.cshtml\"", FileEntry.Value);
            Assert.Contains($"IsReadOnly: true, SecurityLevel: (UserLevel){(int)Tripous.UserLevel.Admin}", FileEntry.Value);
            Assert.Contains("ViewName: @\"/Views/WebForms/WebDataForm.cshtml\"", FileEntry.Value);
            Assert.Contains("JsFormClassType = \"tp.WebDataForm\";", FileEntry.Value);
            Assert.Contains("RegistryVersion2.WebForms.cs", SettingsGeneration.DescribeOutputs(Project));
        }
        finally
        {
            Folder.Delete(recursive: true);
        }
    }

    /// <summary>Creates a settings file referencing a local copy of the sample schema.</summary>
    static string WriteSettings(DirectoryInfo Folder, params string[] Destinations)
    {
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"), Path.Combine(Folder.FullName, "Schema1.sql"));
        string SettingsPath = Path.Combine(Folder.FullName, "Settings.json");
        var Projects = Destinations.Select(Destination => new
        {
            SchemaFilePath = "Schema1.sql",
            NamespaceName = "RegBuilder.Sample",
            SchemaVersion = 1,
            OutputFolderPath = Destination
        });
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(new { Projects }));
        return SettingsPath;
    }
}
