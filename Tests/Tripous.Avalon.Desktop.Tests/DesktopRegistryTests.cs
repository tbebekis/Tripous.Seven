using Xunit;

namespace Tripous.Avalon.Desktop.Tests;

/// <summary>
/// Exercises the short form registration overloads and their shared validation.
/// </summary>
[Collection("Desktop session")]
public class DesktopRegistryTests
{
    /// <summary>
    /// Translates only the original resource key.
    /// </summary>
    sealed class FormLocalizer : ILocalizer
    {
        /// <inheritdoc />
        public string GetText(string Key)
        {
            return GetText(Key, null);
        }
        /// <inheritdoc />
        public string GetText(string Key, string Default)
        {
            return GetText(null, Key, Default);
        }
        /// <inheritdoc />
        public string GetText(string LangId, string Key, string Default)
        {
            return Key == "ToDo" ? "Εργασίες" : Default;
        }
    }

    /// <summary>
    /// Keeps explicit keys intact and formats only names without a key.
    /// </summary>
    [Theory]
    [InlineData("Person", "People", "People")]
    [InlineData("SalesPerson", "Salespeople", "Salespeople")]
    [InlineData("UnitOfMeasure", "Units of Measure", "Units of Measure")]
    [InlineData("SysLog", "System log", "System log")]
    [InlineData("TodoTask", "ToDo", "ToDo")]
    [InlineData("SalesOrder", "SalesOrder", "SalesOrder")]
    [InlineData("SalesOrder", "  SalesOrder  ", "  SalesOrder  ")]
    [InlineData("SalesOrder", null, "Sales Orders")]
    [InlineData("ProductCategory", "", "Product Categories")]
    [InlineData("TaskStatus", "  ", "Task Statuses")]
    public void ResolvesFormTitleKey(string Name, string Key, string Expected)
    {
        FormDef Form = new() { Name = Name, TitleKey = Key };
        Assert.Equal(Expected, Form.TitleKey);
        Assert.Equal(Expected, Form.CreateShowCommand().TitleKey);
        FormDef Copy = Json.Deserialize<FormDef>(Json.Serialize(Form));
        Assert.Equal(Expected, Copy.TitleKey);
    }

    /// <summary>
    /// Looks up the original key after JSON transfer even when display fallback splits words.
    /// </summary>
    [Fact]
    public void LocalizesOriginalFormKey()
    {
        ILocalizer Previous = Texts.Current;
        bool PreviousSplit = Texts.SplitKeys;
        try
        {
            Texts.SplitKeys = true;
            FormDef Form = new() { Name = "TodoTask", TitleKey = "ToDo" };
            FormDef Copy = Json.Deserialize<FormDef>(Json.Serialize(Form));
            Texts.Current = new FormLocalizer();
            Assert.Equal("Εργασίες", Copy.Title);
            Assert.Equal("Εργασίες", Copy.CreateShowCommand().Title);
            Texts.Current = null;
            Assert.Equal("To Do", Copy.Title);
            Assert.Equal("ToDo", Copy.TitleKey);
        }
        finally
        {
            Texts.Current = Previous;
            Texts.SplitKeys = PreviousSplit;
        }
    }

    /// <summary>
    /// Verifies argument order, defaults, duplicate detection and desktop packet serialization.
    /// </summary>
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void RegistersFormOnce(int ArgumentCount)
    {
        string Name = $"TestForm{ArgumentCount}";
        FormDef Register()
        {
            return ArgumentCount switch
            {
                3 => DesktopRegistry.AddForm(Name, "Sales", "Trade"),
                4 => DesktopRegistry.AddForm(Name, "Sales", "OrderForm", "Trade"),
                5 => DesktopRegistry.AddForm(Name, "Sales", "OrderForm", "Orders", "Trade"),
                _ => throw new ArgumentOutOfRangeException(nameof(ArgumentCount))
            };
        }

        FormDef Form = Register();
        try
        {
            Assert.Same(Form, DesktopRegistry.Forms.Get(Name));
            Assert.Equal(ArgumentCount < 5, Form.IsTitleKeyEmpty);
            Assert.Throws<InvalidOperationException>(() => Register());
            DesktopRegistryPacket Packet = Json.Deserialize<DesktopRegistryPacket>(DesktopRegistryPacket.ExportLocalJson());
            FormDef Copy = Assert.Single(Packet.Forms, Item => Item.Name == Name);
            Assert.Equal("Sales", Copy.Module);
            Assert.Equal("Trade", Copy.Group);
            Assert.Equal(ArgumentCount == 3 ? typeof(DataForm).FullName : "OrderForm", Copy.ClassName);
            Assert.Equal(ArgumentCount == 5 ? "Orders" : Form.TitleKey, Copy.TitleKey);
            Assert.Equal(UserLevel.None, Copy.SecurityLevel);
            Assert.False(Copy.IsReadOnly);
        }
        finally
        {
            DesktopRegistry.Forms.Remove(Form);
        }
    }
}
