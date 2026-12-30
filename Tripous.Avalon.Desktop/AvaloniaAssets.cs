/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Handles Avalonia resources.
/// </summary>
static public class AvaloniaAssets
{
    const string Protocol = "avares://";
    /// <summary>
    /// Returns true if an asset resource path exists, e.g. <c>avares://Tripous.Avalon.Desktop/Images/MyImage.png</c>
    /// </summary>
    static public Uri FindUriByPath(string AssetPath)
    {
        if (System.Uri.TryCreate(AssetPath, UriKind.Absolute, out Uri Uri))
            if (AssetLoader.Exists(Uri))
                return Uri;
        return null;
    }
    
    /// <summary>
    /// Finds and returns the <see cref="Uri"/> of an asset, if any, else null.
    /// <para>Combines the specified folders and filename.</para>
    /// <para>NOTE: It searches the application assemblies too.</para>
    /// </summary>
    static public Uri FindUri(string[] Folders, string FileName)
    {
        void InsertToTop(Assembly A, List<Assembly> List)
        {
            List.Remove(A);
            List.Insert(0, A);
        }
        
        Uri Result = null;
        string AssetPath;

        string AssemblyName;
        
        List<Assembly> List = AppAssemblies.GetApplicationAssemblies(["SkiaSharp", "Tmds.DBus.Protocol", "HarfBuzzSharp", "FirebirdSql", "Npgsql", "MySql", "Oracle"]);
        InsertToTop(Assembly.GetEntryAssembly(), List);
        InsertToTop(Assembly.GetExecutingAssembly(), List);
        InsertToTop(typeof(AvaloniaAssets).Assembly, List);
        InsertToTop(Assembly.GetCallingAssembly(), List);
 
        foreach (Assembly A in List)
        {
            AssemblyName = A.GetName().Name;
            foreach (string Folder in Folders)
            {
                AssetPath = Combine(Protocol, AssemblyName, Folder, FileName);
                Result = FindUriByPath(AssetPath);
                if (Result != null)
                    return Result;
            }
        }

        return Result;
    }
    /// <summary>
    /// Finds and returns the <see cref="Uri"/> of an asset, if any, else null.
    /// <para>Combines a specified folder and filename.</para>
    /// <para>NOTE: It searches the application assemblies too.</para>
    /// </summary>
    static public Uri FindUri(string Folder, string FileName) => FindUri([Folder], FileName);
    /// <summary>
    /// Finds and returns the <see cref="Uri"/> of an asset, if any, else null.
    /// <para>Combines a number of folders and the specified filename.</para>
    /// <para>NOTE: It searches the application assemblies too.</para>
    /// </summary>
    static public Uri FindUri(string FileName) => FindUri(["Images32", "Images16", "Images", "Assets", "Binaries", "Files"], FileName);
    
    /// <summary>
    /// Combines parts into an Avalonia asset URI
    /// </summary>
    static public string Combine(string BasePath, params string[] Parts)
    {
        if (string.IsNullOrEmpty(BasePath))
            return string.Empty;

        string Combined = BasePath.IsSameText(Protocol) ? Protocol : BasePath.TrimEnd('/');

        foreach (string Part in Parts)
        {
            if (string.IsNullOrWhiteSpace(Part)) 
                continue;

            string CleanPart = Part.Trim('/');

            if (Combined.IsSameText(Protocol))
                Combined = $"{Combined}{CleanPart}";
            else
                Combined = $"{Combined}/{CleanPart}";
        }

        return Combined;
    }
    
    /// <summary>
    /// Creates an image of a specified size.
    /// </summary>
    static public Image CreateImage(ImageSizeType SizeType, Size? Size = null)
    {
        switch (SizeType)
        {
            case ImageSizeType.Icon16: return new Image() { Width = 16, Height = 16 }; 
            case ImageSizeType.Icon32: return new Image() { Width = 32, Height = 32 }; 
            case ImageSizeType.Defined:
                if (Size == null)
                    throw new ArgumentNullException(nameof(Size), "Image size not defined.");
                return new Image() { Width = Size.Value.Width, Height = Size.Value.Height }; 
            default: return new Image();
        }
    }

    /// <summary>
    /// Sets the <see cref="Image.Source"/> of a specified image.
    /// </summary>
    static public bool SetImage(Image Image, Uri Uri)
    {
        if (Image == null || Uri == null)
        {
            return false;
        }

        using (Stream Source = AssetLoader.Open(Uri))
        {
            Func<Stream> OpenDark = null;
            if (Uri.Host.Equals("Tripous.Avalon.Desktop", StringComparison.OrdinalIgnoreCase)
                && Uri.AbsolutePath.StartsWith("/Images16/", StringComparison.Ordinal))
            {
                Uri Variant = new(Uri, "dark/" + Uri.Segments[^1]);
                if (AssetLoader.Exists(Variant))
                {
                    OpenDark = () => AssetLoader.Open(Variant);
                }
            }
            SetSource(Image, Source, OpenDark);
        }
        return true;
    }
    /// <summary>
    /// Sets the <see cref="Image.Source"/> of a specified image.
    /// </summary>
    static public bool SetImage(Image Image, string FileName)
    {
        if (Image == null)
        {
            return false;
        }

        using (Stream Source = TripousImages.Open(FileName))
        {
            if (Source != null)
            {
                SetSource(Image, Source, () => TripousImages.Open(FileName, true));
                return true;
            }
        }
        return SetImage(Image, FindImageUri(FileName, Image.Width, Image.Height));
    }
    /// <summary>
    /// Identifies the palette owned by this loader among the image's other resources.
    /// </summary>
    sealed class IconResources : ResourceDictionary
    {
    }
    /// <summary>
    /// Replaces only the previous icon palette. Custom assets keep their own bitmap.
    /// </summary>
    static void SetSource(Image Image, Stream Source, Func<Stream> OpenDark)
    {
        Bitmap Light = new(Source);
        if (OpenDark == null)
        {
            RemoveIconResources(Image);
            Image.Source = Light;
            return;
        }

        Image.Bind(Image.SourceProperty, IconBinding(Image, Light, OpenDark));
    }
    /// <summary>
    /// Drops the old variant resources when a button changes its command image.
    /// </summary>
    static void RemoveIconResources(Image Image)
    {
        var Dictionaries = Image.Resources.MergedDictionaries;
        IconResources Previous = Dictionaries.OfType<IconResources>().FirstOrDefault();
        if (Previous != null)
        {
            Dictionaries.Remove(Previous);
        }
    }
    /// <summary>
    /// Binds the icon to the actual theme of its control. Decode the dark image only on first use.
    /// </summary>
    static internal Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension IconBinding(Image Image, Bitmap Light, Func<Stream> OpenDark)
    {
        const string Key = "Tripous.IconSource";
        IconResources Resources = new();
        Resources.ThemeDictionaries[ThemeVariant.Default] = new ResourceDictionary
        {
            [Key] = Light
        };
        ResourceDictionary Dark = new();
        Dark.AddDeferred(Key, Services =>
        {
            using (Stream Source = OpenDark())
            {
                return Source == null ? Light : new Bitmap(Source);
            }
        });
        Resources.ThemeDictionaries[ThemeVariant.Dark] = Dark;
        RemoveIconResources(Image);
        Image.Resources.MergedDictionaries.Add(Resources);
        return new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension(Key);
    }

    /// <summary>
    /// Returns an image of a specified size, if found in assets, else null.
    /// <para>NOTE: It searches the application assemblies too.</para>
    /// </summary>
    static public Image FindImage(string FileName, ImageSizeType SizeType, Size? Size = null)
    {
        Image Result = CreateImage(SizeType, Size);
        return SetImage(Result, FileName) ? Result : null;
    }
    /// <summary>
    /// Returns an image of a specified size, if found in assets, else null.
    /// <para>NOTE: It searches the application assemblies too.</para>
    /// </summary>
    static public Image FindImage16(string FileName) => FindImage(FileName, ImageSizeType.Icon16);
    /// <summary>
    /// Returns an image of a specified size, if found in assets, else null.
    /// <para>NOTE: It searches the application assemblies too.</para>
    /// </summary>
    static public Image FindImage32(string FileName) => FindImage(FileName, ImageSizeType.Icon32);
    /// <summary>
    /// Returns an image of a specified size, if found in assets, else null.
    /// <para>NOTE: It searches the application assemblies too.</para>
    /// </summary>
    static public Image FindImage(string FileName, Size Size) => FindImage(FileName, ImageSizeType.Defined, Size);
    /// <summary>
    /// Returns an image of any size, if found in assets, else null.
    /// <para>NOTE: It searches the application assemblies too.</para>
    /// </summary>
    static public Image FindImage(string FileName) => FindImage(FileName, ImageSizeType.Undefined);

    /// <summary>
    /// Finds and returns an asset as a stream, if any, else null.
    /// <para>Checks the common Tripous icons before looking for Avalonia assets.</para>
    /// <para>WARNING: The returned stream should be disposed by the caller.</para>
    /// </summary>
    static public Stream FindAsset(string FileName)
    {
        Stream Icon = TripousImages.Open(FileName);
        if (Icon != null)
        {
            return Icon;
        }
        Uri Uri = FindUri(FileName);
        return Uri == null ? null : AssetLoader.Open(Uri);
    }
    /// <summary>
    /// Prefers the requested icon size across assemblies before falling back.
    /// Other sizes retain the ordinary asset search order.
    /// </summary>
    static Uri FindImageUri(string FileName, double Width, double Height)
    {
        if (Width == Height && Width is 16 or 32)
        {
            return FindUri(Width == 16 ? "Images16" : "Images32", FileName)
                ?? FindUri(Width == 16 ? "Images32" : "Images16", FileName)
                ?? FindUri(["Images", "Assets", "Binaries", "Files"], FileName);
        }
        return FindUri(FileName);
    }
}
