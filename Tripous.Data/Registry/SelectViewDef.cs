namespace Tripous.Data;

/// <summary>
/// Describes a read-only query view shared by application hosts.
/// </summary>
public class SelectViewDef : BaseDef
{
    // ● public
    /// <summary>
    /// Checks the query and its registered filters.
    /// </summary>
    public override void CheckDescriptor()
    {
        base.CheckDescriptor();
        if (Select == null || string.IsNullOrWhiteSpace(Select.SqlText))
        {
            throw new InvalidOperationException($"Select view '{Name}' requires a SELECT statement.");
        }

        Select.CheckDescriptor();
    }
    /// <summary>
    /// Checks the required role using the data module role hierarchy.
    /// </summary>
    public bool CanAccess(AppUser User)
    {
        UserLevel Level = User?.UserLevel ?? UserLevel.None;
        if ((Level & UserLevel.God) != 0)
        {
            return true;
        }
        if ((Level & UserLevel.Admin) != 0)
        {
            Level |= UserLevel.User;
        }
        if ((Level & UserLevel.User) != 0)
        {
            Level |= UserLevel.Guest;
        }

        return (Level & SecurityLevel) == SecurityLevel;
    }
    /// <summary>
    /// Creates the configured view implementation.
    /// </summary>
    public SelectView Create()
    {
        return Create(null);
    }
    /// <summary>
    /// Creates the configured view for the supplied session or request.
    /// </summary>
    public SelectView Create(UserContext Context)
    {
        if (!CanAccess(Context?.CurrentUser))
        {
            throw new UnauthorizedAccessException($"Access denied to select view '{Name}'.");
        }

        CheckDescriptor();
        SelectView Result = string.IsNullOrWhiteSpace(ClassName)
            ? new SelectView() : TypeStore.CreateInstance<SelectView>(ClassName);
        Result.Definition = this;
        return Result;
    }

    // ● properties
    /// <summary>
    /// Gets or sets the minimum security level required to open the view.
    /// </summary>
    public UserLevel SecurityLevel { get; set; }
    /// <summary>
    /// Gets or sets the query and its filter definitions.
    /// </summary>
    public SelectDef Select { get; set; }
    /// <summary>
    /// Gets or sets the optional SelectView implementation class.
    /// </summary>
    public string ClassName { get; set; }
    /// <summary>
    /// Gets or sets the connection name. An empty name uses the default connection.
    /// </summary>
    public string ConnectionName { get; set; }
}
