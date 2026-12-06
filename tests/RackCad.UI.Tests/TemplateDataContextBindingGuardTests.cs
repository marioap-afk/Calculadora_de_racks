using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Xunit;

namespace RackCad.UI.Tests
{
    /// <summary>
    /// I-72 (R-1, decisions §32) — in a template, WPF applies the bindings of ONE element in the order in which their dependency
    /// properties were registered in the process, not in the order they are written. So an element that binds its
    /// <c>DataContext</c> and, with it, another property that reads that context can have the other binding resolved first, against
    /// the context it inherits: a binding error that depends on which type of WPF the process touched first. That was the
    /// intermittent failure of the tests that count the binding errors of the table of «Seguridad»
    /// (<c>RackCadSafetyTableView.xaml</c>: <c>DataContext="{Binding Length}"</c> with <c>Text="{Binding Error}"</c> on one
    /// <c>TextBlock</c>, red when the first type of the process was <c>TextBlock</c>).
    /// <para>
    /// The cure is one of two: the context goes on an element of its own (a parent is always applied before its children), or the
    /// binding names the whole path. A binding with a source of its own (<c>ElementName</c>, <c>RelativeSource</c>,
    /// <c>Source</c>) does not read the context and is not counted. Outside a template the attributes are applied as written.
    /// </para>
    /// </summary>
    public sealed class TemplateDataContextBindingGuardTests
    {
        private static readonly string[] Templates = { "DataTemplate", "ControlTemplate", "HierarchicalDataTemplate", "ItemsPanelTemplate" };

        private static readonly Regex OwnSource = new Regex(@"\b(ElementName|RelativeSource|Source)\s*=", RegexOptions.CultureInvariant);

        private static DirectoryInfo RepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RackCad.sln"))) dir = dir.Parent;
            Assert.True(dir != null, "repo root (RackCad.sln) not found");
            return dir!;
        }

        private static bool IsBinding(string value) => value != null && value.TrimStart().StartsWith("{Binding", StringComparison.Ordinal);

        private static bool ReadsTheContext(string binding) => IsBinding(binding) && !OwnSource.IsMatch(binding);

        private static bool InATemplate(XElement element)
            => element.Ancestors().Any(ancestor => Templates.Contains(ancestor.Name.LocalName, StringComparer.Ordinal));

        // The properties of the element that are bound to its context: as attributes, and as property elements (<TextBox.Text><Binding …/>).
        private static IEnumerable<string> ContextReaders(XElement element)
        {
            foreach (var attribute in element.Attributes())
            {
                if (attribute.Name.LocalName != "DataContext" && ReadsTheContext(attribute.Value)) yield return attribute.Name.LocalName;
            }

            foreach (var property in element.Elements().Where(child => child.Name.LocalName.StartsWith(element.Name.LocalName + ".", StringComparison.Ordinal)))
            {
                var binding = property.Elements().FirstOrDefault(child => child.Name.LocalName == "Binding");
                if (binding == null || property.Name.LocalName.EndsWith(".DataContext", StringComparison.Ordinal)) continue;
                if (!binding.Attributes().Any(a => a.Name.LocalName is "ElementName" or "RelativeSource" or "Source")) yield return property.Name.LocalName;
            }
        }

        /// <summary>The elements of the templates of a XAML document that bind their <c>DataContext</c> and read it on themselves.</summary>
        internal static IReadOnlyList<string> Find(XDocument document, string name)
        {
            var found = new List<string>();
            foreach (var element in document.Descendants().Where(InATemplate))
            {
                if (!element.Attributes().Any(a => a.Name.LocalName == "DataContext" && IsBinding(a.Value))) continue;
                var readers = ContextReaders(element).ToList();
                if (readers.Count == 0) continue;
                var line = ((IXmlLineInfo)element).HasLineInfo() ? ((IXmlLineInfo)element).LineNumber : 0;
                found.Add(name + ":" + line + " <" + element.Name.LocalName + "> DataContext + " + string.Join(", ", readers));
            }

            return found;
        }

        [Fact]
        public void No_element_of_a_template_binds_its_DataContext_and_another_property_that_reads_it()
        {
            var ui = Path.Combine(RepoRoot().FullName, "src", "RackCad.UI");
            var files = Directory.EnumerateFiles(ui, "*.xaml", SearchOption.AllDirectories)
                .Where(path =>
                {
                    var parts = Path.GetRelativePath(ui, path).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    return !parts.Contains("bin", StringComparer.OrdinalIgnoreCase) && !parts.Contains("obj", StringComparer.OrdinalIgnoreCase);
                })
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();
            Assert.True(files.Count > 20, "XAML files found under src/RackCad.UI: " + files.Count);

            var found = files
                .SelectMany(file => Find(XDocument.Load(file, LoadOptions.SetLineInfo), Path.GetRelativePath(ui, file).Replace('\\', '/')))
                .ToList();

            Assert.True(
                found.Count == 0,
                "In a template, these elements bind their DataContext and another property that reads it (WPF may resolve the other one " +
                "first, against the inherited context). Put the DataContext on an element of its own, or name the whole path:\n" +
                string.Join("\n", found));
        }

        [Fact]
        public void The_guard_sees_the_pattern_in_a_template_and_nothing_else()
        {
            const string head = "<UserControl xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" " +
                                "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\">";
            static IReadOnlyList<string> In(string body) => Find(XDocument.Parse(head + body + "</UserControl>", LoadOptions.SetLineInfo), "sample");

            // The defect, as it was written, and the same with a property element.
            Assert.Equal(
                new[] { "sample:1 <TextBlock> DataContext + Text" },
                In("<UserControl.Resources><DataTemplate x:Key=\"T\"><TextBlock DataContext=\"{Binding Length}\" Text=\"{Binding Error}\" /></DataTemplate></UserControl.Resources>"));
            Assert.Equal(
                new[] { "sample:1 <ComboBox> DataContext + ItemsSource, AutomationProperties.Name" },
                In("<ItemsControl><ItemsControl.ItemTemplate><DataTemplate><ComboBox DataContext=\"{Binding Choice}\" ItemsSource=\"{Binding Options}\" " +
                   "AutomationProperties.Name=\"{Binding Label}\" Visibility=\"{Binding DataContext.HasChoice, RelativeSource={RelativeSource AncestorType=StackPanel}}\" />" +
                   "</DataTemplate></ItemsControl.ItemTemplate></ItemsControl>"));
            Assert.Equal(
                new[] { "sample:1 <TextBox> DataContext + TextBox.Text" },
                In("<UserControl.Resources><ControlTemplate x:Key=\"T\"><TextBox DataContext=\"{Binding Length}\"><TextBox.Text><Binding Path=\"Text\" /></TextBox.Text></TextBox>" +
                   "</ControlTemplate></UserControl.Resources>"));

            // The two cures, a binding with a source of its own, a context alone, and the same pattern outside a template.
            Assert.Empty(In("<UserControl.Resources><DataTemplate x:Key=\"T\"><StackPanel>" +
                            "<TextBlock Text=\"{Binding Length.Error}\" />" +
                            "<Border DataContext=\"{Binding Length}\"><TextBox Text=\"{Binding Text, Mode=TwoWay}\" /></Border>" +
                            "<StackPanel DataContext=\"{Binding Boots}\" Visibility=\"{Binding DataContext.Shows, RelativeSource={RelativeSource AncestorType=UserControl}}\" />" +
                            "<TextBlock DataContext=\"{Binding Length}\" Text=\"{Binding Text, ElementName=Other}\" />" +
                            "</StackPanel></DataTemplate></UserControl.Resources>"));
            Assert.Empty(In("<Border DataContext=\"{Binding ActiveDraft}\" Visibility=\"{Binding IsConfirmingDiscard}\" />"));
        }
    }
}
