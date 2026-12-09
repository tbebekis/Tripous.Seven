using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace RegBuilder.Lib;

/// <summary>Resolves enum names from referenced .NET assembly metadata.</summary>
sealed class ReferenceEnums
{
    readonly Dictionary<string, SortedSet<string>> Names = new(StringComparer.Ordinal);

    /// <summary>Indexes public top-level enum declarations from the supplied assemblies.</summary>
    internal ReferenceEnums(IEnumerable<string> AssemblyPaths)
    {
        foreach (string AssemblyPath in AssemblyPaths)
        {
            using (FileStream Stream = File.OpenRead(AssemblyPath))
            using (PEReader Reader = new(Stream))
            {
                if (!Reader.HasMetadata || !Reader.GetMetadataReader().IsAssembly)
                {
                    throw new FormatException($"Reference assembly '{AssemblyPath}' must be a managed .NET assembly.");
                }

                MetadataReader Metadata = Reader.GetMetadataReader();
                foreach (TypeDefinitionHandle Handle in Metadata.TypeDefinitions)
                {
                    TypeDefinition Type = Metadata.GetTypeDefinition(Handle);
                    if ((Type.Attributes & System.Reflection.TypeAttributes.VisibilityMask) != System.Reflection.TypeAttributes.Public
                        || !IsEnum(Metadata, Type.BaseType))
                    {
                        continue;
                    }

                    string Name = Metadata.GetString(Type.Name);
                    string Namespace = Metadata.GetString(Type.Namespace);
                    string QualifiedName = string.IsNullOrEmpty(Namespace) ? Name : $"{Namespace}.{Name}";
                    if (!Names.TryGetValue(Name, out SortedSet<string> Matches))
                    {
                        Matches = new SortedSet<string>(StringComparer.Ordinal);
                        Names.Add(Name, Matches);
                    }

                    Matches.Add(QualifiedName);
                }
            }
        }
    }

    /// <summary>Checks the enum base type, including declarations in the core library itself.</summary>
    static bool IsEnum(MetadataReader Metadata, EntityHandle BaseType)
    {
        if (BaseType.IsNil)
        {
            return false;
        }

        (StringHandle Namespace, StringHandle Name) = BaseType.Kind switch
        {
            HandleKind.TypeReference => ReadTypeReference(Metadata.GetTypeReference((TypeReferenceHandle)BaseType)),
            HandleKind.TypeDefinition => ReadTypeDefinition(Metadata.GetTypeDefinition((TypeDefinitionHandle)BaseType)),
            _ => default
        };
        return Metadata.StringComparer.Equals(Namespace, "System") && Metadata.StringComparer.Equals(Name, "Enum");
    }

    /// <summary>Returns the name and namespace of an external base type.</summary>
    static (StringHandle Namespace, StringHandle Name) ReadTypeReference(TypeReference Type)
    {
        return (Type.Namespace, Type.Name);
    }

    /// <summary>Returns the name and namespace of a base type in the same assembly.</summary>
    static (StringHandle Namespace, StringHandle Name) ReadTypeDefinition(TypeDefinition Type)
    {
        return (Type.Namespace, Type.Name);
    }

    /// <summary>Qualifies a short enum name when a reference assembly defines it.</summary>
    internal string Resolve(string Name)
    {
        if (!Names.TryGetValue(Name.TrimStart('@'), out SortedSet<string> Matches))
        {
            return Name;
        }

        if (Matches.Count > 1)
        {
            throw new FormatException($"Enum '{Name}' is ambiguous in the reference assemblies. Use a qualified name: {string.Join(", ", Matches)}.");
        }

        string Qualified = Matches.Min;
        return "global::" + string.Join(".", Qualified.Split('.').Select(Part => "@" + Part));
    }
}
