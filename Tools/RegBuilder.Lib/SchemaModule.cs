using Tripous;

namespace RegBuilder.Lib;

/// <summary>
/// Retains the metadata belonging to one module header block.
/// </summary>
internal sealed class SchemaModule
{
    /// <summary>
    /// Creates a module with an optional application-specific data module class.
    /// </summary>
    internal SchemaModule(string ClassName)
    {
        this.ClassName = ClassName;
    }

    /// <summary>
    /// Reads supported header options belonging to this module block.
    /// </summary>
    internal void ReadOption(string Line)
    {
        int Separator = Line.IndexOf(':');
        if (Separator < 0)
        {
            return;
        }

        string Value = Line[(Separator + 1)..].Trim();
        switch (Line[..Separator].ToUpperInvariant())
        {
            case "APPMODULE":
                Group = Value;
                break;
            case "FILTERFIELDS":
                FilterFields = Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                break;
            case "LISTWHERE":
                ListWhere = Value;
                break;
            case "REQUIREROWVERSIONONDELETE":
                if (RequireRowVersionOnDelete.HasValue || !bool.TryParse(Value, out bool Required))
                {
                    throw new FormatException("RequireRowVersionOnDelete requires true or false and may be declared only once per module.");
                }
                RequireRowVersionOnDelete = Required;
                break;
            case "ROWVERSIONFIELDNAME":
                if (Value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length != 1 || RowVersionFieldName != null)
                {
                    throw new FormatException("RowVersionFieldName requires a single field name and may be declared only once per module.");
                }

                RowVersionFieldName = Value;
                break;
            case "FORM":
                string[] Parts = Value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (Parts.Length is 0 or > 2 || FormName != null)
                {
                    throw new FormatException("Form requires a name and an optional class name.");
                }

                FormName = Parts[0];
                FormClassName = Parts.Length == 2 ? Parts[1] : null;
                break;
            case "ITEMPAGE":
                if (string.IsNullOrWhiteSpace(Value) || ItemPageClassName != null)
                {
                    throw new FormatException("ItemPage requires a class name.");
                }

                ItemPageClassName = Value;
                break;
            case "WEBFORM":
                string[] WebParts = Value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (WebParts.Length is 0 or > 2 || WebFormName != null)
                {
                    throw new FormatException("WebForm requires a name and an optional view name.");
                }

                WebFormName = WebParts[0];
                WebViewName = WebParts.Length == 2 ? WebParts[1] : null;
                break;
            case "WEBITEMPAGE":
                if (Value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries).Length != 1 || WebItemViewName != null)
                {
                    throw new FormatException("WebItemPage requires a single view name.");
                }

                WebItemViewName = Value;
                break;
            case "SECURITYLEVEL":
                if (!Enum.TryParse(Value, ignoreCase: true, out UserLevel Level))
                {
                    throw new FormatException($"Invalid security level '{Value}'.");
                }

                SecurityLevel = Level;
                break;
        }
    }

    /// <summary>The resolved module name.</summary>
    internal string Name { get; set; }

    /// <summary>The configured class name, if specified.</summary>
    internal string ClassName { get; }

    /// <summary>The navigation group.</summary>
    internal string Group { get; private set; }

    /// <summary>The declared list filters in display order.</summary>
    internal string[] FilterFields { get; private set; } = [];

    /// <summary>The optional condition for the generated list SELECT.</summary>
    internal string ListWhere { get; private set; }

    /// <summary>The top table column used for optimistic concurrency.</summary>
    internal string RowVersionFieldName { get; private set; }

    /// <summary>
    /// Gets the optional delete policy for this module.
    /// </summary>
    internal bool? RequireRowVersionOnDelete { get; private set; }

    /// <summary>The configured desktop form name or default marker.</summary>
    internal string FormName { get; private set; }

    /// <summary>The application-specific desktop form class.</summary>
    internal string FormClassName { get; private set; }

    /// <summary>The class used for the desktop edit page.</summary>
    internal string ItemPageClassName { get; private set; }

    /// <summary>The configured web form name or default marker.</summary>
    internal string WebFormName { get; private set; }

    /// <summary>The Razor view for the web form.</summary>
    internal string WebViewName { get; private set; }

    /// <summary>The Razor partial for the web form’s edit page.</summary>
    internal string WebItemViewName { get; private set; }

    /// <summary>The security level required by this module and form.</summary>
    internal UserLevel SecurityLevel { get; private set; }

    /// <summary>The original Code options in this module header.</summary>
    internal string Code { get; set; }

    /// <summary>The resolved code provider used when inserting an item.</summary>
    internal string CodeProvider { get; set; }
}
