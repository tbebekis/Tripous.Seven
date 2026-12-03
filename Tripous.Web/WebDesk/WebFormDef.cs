/*
 * Tripous.Avalon
 * Copyright (c) Theo Bebekis
 *
 * Licensed under the Tripous License.
 * See License.txt for details.
 */

using Tripous.Data;

namespace Tripous.WebDesk;

/// <summary>
/// Describes a WebDesk form, such as a standard data form, a custom page, or a dialog.
/// </summary>
/// <remarks>
/// A standard data form uses always a DataModule and defaults to a module with the same name as the form.
/// A custom form can set <see cref="IsCustom"/> and leave <see cref="Module"/> empty.
/// Its markup can come from <see cref="ViewName"/> or a registered form provider.
/// The WebDesk client factory requires a JavaScript class derived from tp.WebForm.
/// The caller chooses whether to host the form in a tab or a dialog.
/// </remarks>
public class WebFormDef : BaseDef
{
    /// <summary>
    /// Default Razor view name for standard WebDesk data-entry forms.
    /// </summary>
    public const string DefaultViewName = "WebDataForm";
    /// <summary>
    /// Default Razor partial view name for standard WebDesk item pages.
    /// </summary>
    public const string DefaultItemViewName = "WebItemPage";

    // ● private fields
    string fViewName;
    string fItemViewName;
    string fModule;
    string fGroup;
    string fJsFormClassType;
    string fJsDataModuleClassType;
    bool fIsReadOnly;
    bool fIsCustom;
    UserLevel fSecurityLevel;
    DefList<ItemFactBoxDef> fFactBoxes;

    // ● private
    /// <summary>
    /// Checks the minimum role using the same role hierarchy as desktop forms.
    /// </summary>
    bool IsAllowed(UserLevel UserLevel)
    {
        if (SecurityLevel == UserLevel.None)
            return true;
        if ((UserLevel & UserLevel.God) == UserLevel.God)
            return true;
        if ((UserLevel & UserLevel.Admin) == UserLevel.Admin)
            return SecurityLevel == UserLevel.Admin || SecurityLevel == UserLevel.User || SecurityLevel == UserLevel.Guest;
        if ((UserLevel & UserLevel.User) == UserLevel.User)
            return SecurityLevel == UserLevel.User || SecurityLevel == UserLevel.Guest;
        if ((UserLevel & UserLevel.Guest) == UserLevel.Guest)
            return SecurityLevel == UserLevel.Guest;
        return (UserLevel & SecurityLevel) == SecurityLevel;
    }

    // ● protected
    /// <summary>
    /// Returns the title key for this instance.
    /// </summary>
    protected override string GetTitleKey()
    {
        string TitleKey = base.GetTitleKey();
        if (IsCustom && !IsTitleKeyEmpty)
        {
            return TitleKey;
        }

        return string.Join(" ", TitleKey.ToPlural().SplitToWordList());
    }

    // ● public
    /// <summary>
    /// Validates the definition after the application has registered its modules and providers.
    /// </summary>
    public override void CheckDescriptor()
    {
        base.CheckDescriptor();
        if (!Enum.IsDefined(DefaultDisplayMode))
        {
            throw new InvalidOperationException($"Web form '{Name}' has an invalid default display mode.");
        }
        if (!string.IsNullOrWhiteSpace(Module) && DataRegistry.Modules.Find(Module) == null)
        {
            throw new InvalidOperationException($"Web form '{Name}' refers to an unregistered DataModule '{Module}'.");
        }
        if (IsCustom && string.IsNullOrWhiteSpace(fViewName) && !WebFormProviders.HasCustomProvider(Name))
        {
            throw new InvalidOperationException($"Custom web form '{Name}' requires a Razor view or a registered provider.");
        }
    }

    /// <summary>
    /// Returns true when the specified user may access this web form.
    /// </summary>
    public bool CanAccess(AppUser User)
    {
        UserLevel UserLevel = User != null ? User.UserLevel : UserLevel.None;
        return IsAllowed(UserLevel);
    }

    // ● properties
    /// <summary>
    /// Specifies the display mode to use when automatically generating a command for this form.
    /// Explicitly defined commands can specify their own display mode.
    /// </summary>
    public CommandDisplayMode DefaultDisplayMode { get; set; } = CommandDisplayMode.TabPage;

    /// <summary>
    /// The Razor view name or path of the main web form view.
    /// </summary>
    public string ViewName
    {
        get => !string.IsNullOrWhiteSpace(fViewName) ? fViewName : DefaultViewName;
        set
        {
            if (fViewName != value)
            {
                fViewName = value;
                NotifyPropertyChanged(nameof(ViewName));
            }
        }
    }
    /// <summary>
    /// The optional Razor partial view name or path for the item page of a standard DataForm backed by a DataModule.
    /// When omitted, standard forms use <see cref="DefaultItemViewName"/> and custom forms have no default item view.
    /// </summary>
    public string ItemViewName
    {
        get => !string.IsNullOrWhiteSpace(fItemViewName) ? fItemViewName : (IsCustom ? string.Empty : DefaultItemViewName);
        set
        {
            if (fItemViewName != value)
            {
                fItemViewName = value;
                NotifyPropertyChanged(nameof(ItemViewName));
            }
        }
    }
    /// <summary>
    /// The registration name of the DataModule used by the form. When omitted, standard forms
    /// use <see cref="BaseDef.Name"/> and custom forms have no module.
    /// </summary>
    public string Module
    {
        get => !string.IsNullOrWhiteSpace(fModule) ? fModule : (IsCustom ? string.Empty : Name);
        set
        {
            if (fModule != value)
            {
                fModule = value;
                NotifyPropertyChanged(nameof(Module));
            }
        }
    }
    /// <summary>
    /// The group this web form belongs to.
    /// </summary>
    public string Group
    {
        get => !string.IsNullOrWhiteSpace(fGroup) ? fGroup : "General Forms";
        set
        {
            if (fGroup != value)
            {
                fGroup = value;
                NotifyPropertyChanged(nameof(Group));
            }
        }
    }
    /// <summary>
    /// When true then no edits are allowed.
    /// </summary>
    public bool IsReadOnly
    {
        get => fIsReadOnly;
        set
        {
            if (fIsReadOnly != value)
            {
                fIsReadOnly = value;
                NotifyPropertyChanged(nameof(IsReadOnly));
            }
        }
    }
    /// <summary>
    /// Marks a custom form. Its module and item view are optional.
    /// </summary>
    public bool IsCustom
    {
        get => fIsCustom;
        set
        {
            if (fIsCustom != value)
            {
                fIsCustom = value;
                NotifyPropertyChanged(nameof(IsCustom));
            }
        }
    }
    /// <summary>
    /// Gets or sets the JavaScript class type that handles this form on the client.
    /// </summary>
    public string JsFormClassType
    {
        get => !string.IsNullOrWhiteSpace(fJsFormClassType) ? fJsFormClassType : string.Empty;
        set
        {
            if (fJsFormClassType != value)
            {
                fJsFormClassType = value;
                NotifyPropertyChanged(nameof(JsFormClassType));
            }
        }
    }
    /// <summary>
    /// Gets or sets the JavaScript data module class type that handles this form data on the client.
    /// </summary>
    public string JsDataModuleClassType
    {
        get => !string.IsNullOrWhiteSpace(fJsDataModuleClassType) ? fJsDataModuleClassType : string.Empty;
        set
        {
            if (fJsDataModuleClassType != value)
            {
                fJsDataModuleClassType = value;
                NotifyPropertyChanged(nameof(JsDataModuleClassType));
            }
        }
    }
    /// <summary>
    /// Gets or sets the minimum user level required to access this web form.
    /// </summary>
    public UserLevel SecurityLevel
    {
        get => fSecurityLevel;
        set
        {
            if (fSecurityLevel != value)
            {
                fSecurityLevel = value;
                NotifyPropertyChanged(nameof(SecurityLevel));
            }
        }
    }
    /// <summary>
    /// Gets the extra CSS files this web form requires.
    /// </summary>
    public List<string> CssFiles { get; } = new();
    /// <summary>
    /// Gets the extra JavaScript files this web form requires.
    /// </summary>
    public List<string> JavaScriptFiles { get; } = new();
    /// <summary>
    /// The custom FactBoxes displayed by the item page of this web form.
    /// </summary>
    public DefList<ItemFactBoxDef> FactBoxes
    {
        get
        {
            fFactBoxes ??= new();
            return fFactBoxes;
        }
    }
}
