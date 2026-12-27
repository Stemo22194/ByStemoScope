using System.Text;
using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.Tests;

public sealed class ModelTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), $"modelli-{Guid.NewGuid():N}");
    private ModelLibrary Library => new(_folder);
    public void Dispose() { if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true); }

    private static DocumentModel Mine() { var model = DocumentModel.Standard(); (model.Id, model.Name) = ("", "Studio: Rossi"); return model; }

    [Fact]
    public void The_brand_is_offered_only_to_its_owner()
    {
        Assert.DoesNotContain("stemo", DocumentModel.Standard().ToJson(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(new[] { DocumentModel.StandardId }, Library.List("Studio Rossi", null).Select(m => m.Id));
        Assert.Contains(Library.List("By Stemo", null), m => m.Id == DocumentModel.ByStemoId);
        Assert.Equal(DocumentModel.ByStemoId, ModelLibrary.FirstChoice("By Stemo"));
        Assert.Equal(DocumentModel.StandardId, ModelLibrary.FirstChoice("Studio Rossi"));
        Assert.Equal(DocumentModel.StandardId, Library.Get("sparito.modello").Id);
    }

    [Fact]
    public void A_model_comes_back_as_it_was_and_two_can_have_the_same_name()
    {
        var model = Mine();
        (model.Cover, model.Letterhead, model.NextSteps, model.TopMargin) = (CoverStyle.CartaIntestata, Encoding.UTF8.GetBytes("<svg/>"), new() { "Perché no?" }, 55);
        Library.Save(model);
        Assert.Equal("Studio- Rossi.modello", model.Id);
        Assert.Equal(model.ToJson(), Library.Get(model.Id).ToJson());
        var other = Mine();
        Library.Save(other);
        Assert.NotEqual(model.Id, other.Id);
        Library.Delete(other);
        Assert.Equal(2, Library.List(null, null).Count);
    }

    [Theory]
    [InlineData("non è json")] [InlineData("{}")] [InlineData("null")] [InlineData("{\"Name\":\"X\",\"Cover\":\"Altro\"}")] [InlineData("{\"Name\":\"X\",\"Cover\":\"CartaIntestata\"}")]
    [InlineData("{\"Name\":\"X\",\"Ink\":\"#111111\"}")] [InlineData("{\"Name\":\"X\",\"Ink\":\"#EEEEEE\",\"Paper\":\"#FFFFFF\",\"Accent\":\"#000000\"}")]
    [InlineData("{\"Name\":\"X\",\"Ink\":\"#111111\",\"Paper\":\"#FFFFFF\",\"Accent\":\"\\\"/><x\"}")] [InlineData("{\"Name\":\"X\",\"Logo\":\"AAAA\"}")]
    public void A_wrong_file_is_refused(string json)
    {
        Directory.CreateDirectory(_folder);
        var file = Path.Combine(_folder, "altro.modello");
        File.WriteAllText(file, json);
        Assert.Throws<ModelException>(() => Library.Import(file));
        Assert.Single(Library.List(null, null));
    }
}
