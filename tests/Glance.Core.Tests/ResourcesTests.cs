using System.Xml.Linq;

namespace Glance.Core.Tests;

/// <summary>
/// Catches XAML x:Uid / Resources.resw mismatches at test time: WinUI resolves x:Uid properties only when
/// Application.LoadComponent runs, so an invalid property (e.g. Button.Label after converting AppBarButton -> Button)
/// compiles cleanly but crashes the app at startup with XamlParseException.
/// </summary>
public sealed class ResourcesTests
{
    private static readonly XNamespace XamlNs = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static readonly HashSet<string> CommonUiProperties = new(StringComparer.Ordinal)
    {
        "[using:Microsoft.UI.Xaml.Controls]ToolTipService.ToolTip",
        "[using:Microsoft.UI.Xaml.Automation]AutomationProperties.Name",
    };

    private static readonly Dictionary<string, HashSet<string>> ElementProperties = new(StringComparer.Ordinal)
    {
        ["AppBarButton"] = new(["Label"], StringComparer.Ordinal),
        ["AppBarToggleButton"] = new(["Label"], StringComparer.Ordinal),
        ["Button"] = new(["Content"], StringComparer.Ordinal),
        ["CanvasControl"] = new([], StringComparer.Ordinal),
        ["ComboBox"] = new(["Header", "PlaceholderText"], StringComparer.Ordinal),
        ["DropDownButton"] = new(["Content"], StringComparer.Ordinal),
        ["GridView"] = new([], StringComparer.Ordinal),
        ["HyperlinkButton"] = new(["Content"], StringComparer.Ordinal),
        ["ListView"] = new([], StringComparer.Ordinal),
        ["MenuFlyoutItem"] = new(["Text"], StringComparer.Ordinal),
        ["MenuFlyoutSubItem"] = new(["Text"], StringComparer.Ordinal),
        ["Slider"] = new(["Header"], StringComparer.Ordinal),
        ["TextBlock"] = new(["Text"], StringComparer.Ordinal),
    };

    [Fact]
    public void All_resw_uid_properties_match_existing_xaml_elements_and_valid_properties()
    {
        var repoRoot = FindRepoRoot();
        var uidToElement = LoadXamlUids(Path.Combine(repoRoot, "src", "Glance.App"));
        Assert.NotEmpty(uidToElement);

        var reswFiles = Directory.GetFiles(Path.Combine(repoRoot, "src", "Glance.App", "Strings"), "Resources.resw", SearchOption.AllDirectories);
        Assert.NotEmpty(reswFiles);

        var keySets = new List<(string Path, HashSet<string> Keys)>();
        foreach (var file in reswFiles)
        {
            var keys = LoadReswKeys(file);
            keySets.Add((file, keys));

            var referencedUids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var key in keys)
            {
                var dot = key.IndexOf('.', StringComparison.Ordinal);
                if (dot < 0)
                    continue;

                var uid = key[..dot];
                var property = key[(dot + 1)..];
                referencedUids.Add(uid);

                Assert.True(uidToElement.TryGetValue(uid, out var elementName),
                    $"{file}: resource '{key}' references x:Uid '{uid}', which does not exist in XAML.");
                Assert.True(ElementProperties.TryGetValue(elementName!, out var allowed),
                    $"{file}: element <{elementName}> for x:Uid '{uid}' is not listed in ResourcesTests.ElementProperties.");
                Assert.True(CommonUiProperties.Contains(property) || allowed!.Contains(property),
                    $"{file}: property '{property}' (from '{key}') is not valid on <{elementName}>.");
            }

            foreach (var uid in uidToElement.Keys)
                Assert.True(referencedUids.Contains(uid), $"{file}: XAML x:Uid '{uid}' has no matching resource entries.");
        }

        var baseline = keySets[0];
        foreach (var other in keySets.Skip(1))
            Assert.True(baseline.Keys.SetEquals(other.Keys),
                $"Resource key mismatch between {baseline.Path} and {other.Path}.");
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Glance.slnx")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Could not locate repository root (Glance.slnx).");
    }

    private static Dictionary<string, string> LoadXamlUids(string appDir)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var file in Directory.GetFiles(appDir, "*.xaml", SearchOption.TopDirectoryOnly))
        {
            var doc = XDocument.Load(file);
            foreach (var elem in doc.Descendants())
            {
                var uid = elem.Attribute(XamlNs + "Uid")?.Value;
                if (!string.IsNullOrEmpty(uid))
                    map[uid] = elem.Name.LocalName;
            }
        }
        return map;
    }

    private static HashSet<string> LoadReswKeys(string path)
    {
        var doc = XDocument.Load(path);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var data in doc.Root!.Elements("data"))
        {
            var name = data.Attribute("name")?.Value;
            Assert.False(string.IsNullOrEmpty(name), $"{path}: <data> element is missing a name attribute.");
            Assert.True(keys.Add(name!), $"{path}: duplicate resource key '{name}'.");
        }
        return keys;
    }
}
