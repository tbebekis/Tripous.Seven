namespace DesktopShellDemo;

/// <summary>
/// Demonstrates the same AppForm hosted in either a tab or a modal dialog.
/// </summary>
public class DemoForm : AppForm
{
    // ● overrides
    /// <summary>
    /// Shows the current hosting mode and provides a close button.
    /// </summary>
    protected override void FormInitialize()
    {
        TitleText = "Demo form";
        Button CloseButton = new() { Content = "Close" };
        CloseButton.Click += (_, _) => CloseForm();

        StackPanel Panel = new() { Margin = new Thickness(24), Spacing = 12 };
        Panel.Children.Add(new TextBlock
        {
            Text = Context.DisplayMode == FormDisplayMode.Dialog ? "This AppForm is hosted in an AppFormDialog." : "This AppForm is hosted in a tab.",
        });
        Panel.Children.Add(CloseButton);
        Content = Panel;
    }
}
