using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text.Json;

[assembly: DoNotParallelize]

namespace Logos.Tests;

[TestClass]
public class BibleParserTests
{
    [DataTestMethod]
    [DataRow("約 3:16", true, false, "約 Jn 3")]
    [DataRow("(約 3:16) 神愛世人", false, true, "約 3:16")]
    [DataRow("  創 1:1-3", true, true, "創 Ge 1:1")]
    [DataRow("約二 1:3", true, false, "約貳 2Jn")]
    [DataRow("約參 1:6", false, true, "約參 1:6")]
    [DataRow("詩 119:105", false, false, "詩 119")]
    public void FormatsFirstReference(string input, bool bilingual, bool verse, string expected)
    {
        Assert.IsTrue(BibleParser.TryFormat(input, bilingual, verse, out var text));
        Assert.AreEqual(expected, text);
    }

    [DataTestMethod]
    [DataRow("約 今天 12:30")]
    [DataRow("未知 6:8")]
    [DataRow("猶 2:1")]
    [DataRow("約 0:1")]
    [DataRow("約 1:0")]
    [DataRow("")]
    public void RejectsInvalidReferences(string input) =>
        Assert.IsFalse(BibleParser.TryFormat(input, true, true, out _));
}

[TestClass]
public class SettingsTests
{
    [DataTestMethod]
    [DataRow("{")]
    [DataRow("null")]
    [DataRow("{}")]
    [DataRow("{\"fontSize\":\"bad\"}")]
    public void BadOrMissingValuesUseDefaults(string content)
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.FilePath, content);
        var settings = new SettingsService(folder.FilePath).Load();
        Assert.AreEqual(96d, settings.FontSize);
        Assert.AreEqual(5, settings.PenWidth);
        Assert.IsTrue(settings.AutoDetect);
        Assert.IsFalse(settings.ClearClipboard);
        Assert.AreEqual(new DisplayPosition(0.5, 0), settings.DisplayPosition);
    }

    [TestMethod]
    public void LastDisplayPositionSurvivesReload()
    {
        using var folder = new TestFolder();
        var store = new SettingsService(folder.FilePath);
        var settings = new AppSettings { DisplayPosition = new(0.25, 0.75) };
        Assert.IsTrue(store.TrySave(settings));
        settings.DisplayPosition = new(0.125, 0.625);
        Assert.IsTrue(store.TrySave(settings));
        Assert.AreEqual(settings.DisplayPosition, store.Load().DisplayPosition);
    }

    [DataTestMethod]
    [DataRow(250, 800, 200, 250)]
    [DataRow(750, 800, 200, 600)]
    [DataRow(-50, 800, 200, 0)]
    [DataRow(-500, 800, 1200, -400)]
    [DataRow(-100, 800, 1200, -100)]
    public void DisplayPositionStaysReachable(int offset, int surface, int text, int expected) =>
        Assert.AreEqual((double)expected, DisplayPosition.Constrain(offset, surface, text));

    [TestMethod]
    public void PartialSettingsKeepOldNamesAndValidateRanges()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.FilePath, """
            {"theme":"Old","ceCompare":false,"fontColor":"bad","fontSize":-10,"penWidth":999}
            """);
        var settings = new SettingsService(folder.FilePath).Load();
        Assert.AreEqual(AppTheme.System, settings.Theme);
        Assert.IsFalse(settings.CECompare);
        Assert.AreEqual("Red", settings.FontColor);
        Assert.AreEqual(AppSettings.MinimumFontSize, settings.FontSize);
        Assert.AreEqual(50, settings.PenWidth);
    }

    [TestMethod]
    public void InvalidJsonIsPreservedForRecovery()
    {
        using var folder = new TestFolder();
        File.WriteAllText(folder.FilePath, "{");
        var store = new SettingsService(folder.FilePath);
        Assert.IsTrue(store.TrySave(store.Load()));
        Assert.AreEqual("{", File.ReadAllText(folder.FilePath + ".invalid"));
    }

    [TestMethod]
    public void SaveFailureDoesNotThrow()
    {
        using var folder = new TestFolder();
        Directory.CreateDirectory(folder.FilePath);
        Assert.IsFalse(new SettingsService(folder.FilePath).TrySave(new()));
    }

    [TestMethod]
    public void SaveAndReload()
    {
        using var folder = new TestFolder();
        var store = new SettingsService(folder.FilePath);
        foreach (var theme in Enum.GetValues<AppTheme>())
        {
            Assert.IsTrue(store.TrySave(new AppSettings { Theme = theme, ClearClipboard = true, Monitor = "test" }));
            var restored = store.Load();
            Assert.AreEqual(theme, restored.Theme);
            Assert.AreEqual("test", restored.Monitor);
            Assert.IsTrue(restored.ClearClipboard);
            using var doc = JsonDocument.Parse(File.ReadAllText(folder.FilePath));
            Assert.IsTrue(doc.RootElement.GetProperty("ceCompare").GetBoolean());
            Assert.AreEqual(theme.ToString(), doc.RootElement.GetProperty("theme").GetString());
        }
    }

    private sealed class TestFolder : IDisposable
    {
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory();
        public string FilePath => Path.Combine(directory.FullName, "LOGOS.json");
        public void Dispose() => directory.Delete(true);
    }
}

[TestClass]
public class PresentationTests
{
    private sealed class FakePresentation : IPresentationService
    {
        public event Action? Dismissed;
        public int Opened { get; private set; }
        public void ShowText(MainViewModel model) => Opened++;
        public Task StartDrawingAsync(AppSettings settings) => Task.CompletedTask;
        public void Dismiss() => Dismissed?.Invoke();
    }

    [TestMethod]
    public void ClipboardDoesNotDependOnTextPage()
    {
        var service = new FakePresentation();
        var model = new MainViewModel(new(), service, message => Assert.Fail(message), () => "");
        Assert.IsFalse(model.HandleClipboard("約 今天 12:30"));
        Assert.IsFalse(model.IsTextDisplay);
        Assert.IsFalse(model.HandleClipboard("約 3:16"));
        Assert.IsTrue(model.IsTextDisplay);
        Assert.IsFalse(model.DrawCommand.CanExecute(null));
        model.Settings.ClearClipboard = true;
        Assert.IsTrue(model.HandleClipboard("創 1:1"));
        Assert.AreEqual("創 Ge 1", model.TextString);
        Assert.AreEqual(1, service.Opened);
        service.Dismiss();
        Assert.IsTrue(model.DrawCommand.CanExecute(null));
        Assert.IsFalse(model.IsTextDisplay);
    }

    [TestMethod]
    public void ManualPasteFormatsWithoutAutoProjection()
    {
        var service = new FakePresentation();
        var model = new MainViewModel(new() { AutoDetect = false }, service,
            message => Assert.Fail(message), () => "約 3:16");
        Assert.IsFalse(model.HandleClipboard("創 1:1"));
        model.PasteCommand.Execute(null);
        Assert.AreEqual("約 Jn 3", model.TextString);
        Assert.IsFalse(model.IsTextDisplay);
        model.ShowTextCommand.Execute(null);
        model.ToggleDisplayCommand.Execute(null);
        Assert.AreEqual(1, service.Opened);
        Assert.IsFalse(model.IsTextDisplay);
    }

    [TestMethod]
    public async Task DrawingBlocksAutoProjectionUntilDismissed()
    {
        var service = new FakePresentation();
        var model = new MainViewModel(new(), service, message => Assert.Fail(message), () => "");
        await model.DrawCommand.ExecuteAsync(null);
        Assert.IsTrue(model.IsDrawing);
        Assert.IsFalse(model.HandleClipboard("約 3:16"));
        Assert.AreEqual(0, service.Opened);
        service.Dismiss();
        Assert.IsFalse(model.IsDrawing);
    }
}

