using C300.Models;
using C300.Utils;

namespace C300.Tests;

public class CustomFieldsTests
{
    [Fact]
    public void Parse_ReadsKeyValueLinesAndIgnoresBlankLines()
    {
        var values = CustomFields.Parse("Department: Library\n\nCost centre: CC-100\nInvalid line");

        Assert.Equal(2, values.Count);
        Assert.Equal("Department", values[0].Key);
        Assert.Equal("Library", values[0].Value);
        Assert.Equal("Cost centre", values[1].Key);
        Assert.Equal("CC-100", values[1].Value);
    }

    [Fact]
    public void RoundTrip_PreservesCustomFields()
    {
        var values = new List<CustomFieldValue>
        {
            new() { Key = "Department", Value = "Library" },
            new() { Key = "Cost centre", Value = "CC-100" }
        };

        var roundTripped = CustomFields.FromJson(CustomFields.ToJson(values));

        Assert.Equal(values.Count, roundTripped.Count);
        Assert.Equal(values[0].Key, roundTripped[0].Key);
        Assert.Equal(values[0].Value, roundTripped[0].Value);
        Assert.Equal(values[1].Key, roundTripped[1].Key);
        Assert.Equal(values[1].Value, roundTripped[1].Value);
    }

    [Fact]
    public void FromJson_InvalidJson_ReturnsEmpty()
    {
        Assert.Empty(CustomFields.FromJson("not json"));
    }
}