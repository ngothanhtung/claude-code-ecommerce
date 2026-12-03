using System.Collections.Generic;
using System.Text.Json;
using VibeCommerce.Infrastructure.Json;
using Xunit;

namespace VibeCommerce.Infrastructure.Tests;

/// <summary>System.Text.Json settings keep the input leniency and output shape the admin relied on with Newtonsoft.</summary>
public class VibeJsonTests
{
    private enum Color { Red = 1, Green = 2 }

    private sealed class Sample
    {
        public string Code { get; set; }

        public int Count { get; set; }

        public decimal? Price { get; set; }

        public bool Active { get; set; }

        public Color Color { get; set; }

        public Color? OptionalColor { get; set; }

        public Dictionary<string, string> Labels { get; set; }
    }

    [Fact]
    public void Reads_values_the_way_newtonsoft_accepted_them()
    {
        var json = """{ "code": 123, "COUNT": "4", "price": "", "active": "true", "color": "green", "optionalColor": 1, "labels": { "Key": "v" } }""";
        var value = JsonSerializer.Deserialize<Sample>(json, VibeJson.Web);

        Assert.Equal("123", value.Code);
        Assert.Equal(4, value.Count);
        Assert.Null(value.Price);
        Assert.True(value.Active);
        Assert.Equal(Color.Green, value.Color);
        Assert.Equal(Color.Red, value.OptionalColor);
    }

    [Fact]
    public void Web_output_is_camel_case_with_numeric_enums_and_camel_case_dictionary_keys()
    {
        var json = JsonSerializer.Serialize(new Sample { Code = "A", Color = Color.Green, Labels = new() { ["FirstKey"] = "x" } }, VibeJson.Web);

        Assert.Contains("\"code\":\"A\"", json);
        Assert.Contains("\"color\":2", json);
        Assert.Contains("\"firstKey\":\"x\"", json);
    }

    [Fact]
    public void Stored_json_keeps_declared_names_and_unescaped_vietnamese()
    {
        var json = VibeJson.Serialize(new Sample { Code = "Nón cói" });

        Assert.Contains("\"Code\":\"Nón cói\"", json);
        Assert.Equal("Nón cói", VibeJson.Deserialize<Sample>("""{"code":"Nón cói"}""").Code);
        Assert.Null(VibeJson.Deserialize<Sample>(" "));
    }
}
