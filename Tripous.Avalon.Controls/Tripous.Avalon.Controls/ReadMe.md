# Tripous.Avalon.Controls

Three controls for Avalonia applications targeting .NET 10. The library depends on Avalonia 12.0.4 and can be used independently of the Tripous framework.

- [GroupGrid](https://github.com/tbebekis/Tripous.Seven/blob/main/Tripous.Avalon.Controls/Docs/GroupGrid-Concepts.md) supports data entry, grouping and summaries.
- [PivotGrid](https://github.com/tbebekis/Tripous.Seven/blob/main/Tripous.Avalon.Controls/Docs/PivotGrid-Concepts.md) summarizes data across rows and columns.
- [ChartControl](https://github.com/tbebekis/Tripous.Seven/blob/main/Tripous.Avalon.Controls/Docs/ChartControl-Concepts.md) plots aggregated data.

## Add the styles

In App.axaml, add the styles for the controls you use inside the existing `Application.Styles` element, after your application theme.

```xml
<StyleInclude Source="avares://Tripous.Avalon.Controls/Themes/GroupGrid.axaml" />
<StyleInclude Source="avares://Tripous.Avalon.Controls/Themes/PivotGrid.axaml" />
<StyleInclude Source="avares://Tripous.Avalon.Controls/Themes/ChartControl.axaml" />
```

## Show a table in GroupGrid

Add this namespace to your window in MainWindow.axaml.

```xml
xmlns:controls="clr-namespace:Avalonia.Controls;assembly=Tripous.Avalon.Controls"
```

Place the grid inside the window.

```xml
<controls:GroupGrid x:Name="ProductsGrid" AutoGenerateColumns="True" />
```

In the window constructor, add the following code after `InitializeComponent()`. The grid generates columns from the table schema.

```csharp
var tblProducts = new System.Data.DataTable("Products");
tblProducts.Columns.Add("Product", typeof(string));
tblProducts.Columns.Add("Quantity", typeof(int));
tblProducts.Rows.Add("Coffee", 1);
tblProducts.Rows.Add("Tea", 2);
ProductsGrid.ItemsSource = tblProducts;
```

See the [controls guide and demo projects](https://github.com/tbebekis/Tripous.Seven/tree/main/Tripous.Avalon.Controls) for interactive examples, theme customization and tests.
