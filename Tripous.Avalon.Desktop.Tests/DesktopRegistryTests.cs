using Xunit;

namespace Tripous.Avalon.Desktop.Tests;

/// <summary>
/// Exercises the short form registration overloads and their shared validation.
/// </summary>
[Collection("Desktop session")]
public class DesktopRegistryTests
{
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
