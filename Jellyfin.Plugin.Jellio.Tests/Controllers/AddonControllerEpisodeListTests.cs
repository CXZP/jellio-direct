using Jellyfin.Plugin.JellioDirect.Controllers;
using Jellyfin.Plugin.JellioDirect.Models;
using MediaBrowser.Model.Dto;

namespace Jellyfin.Plugin.JellioDirect.Tests.Controllers;

public class AddonControllerEpisodeListTests
{
    private static readonly Guid SeriesId = Guid.Parse("84361359-e8ec-3b25-750d-1e525cb9f155");

    private static BaseItemDto Series(string? imdbId) => new()
    {
        Id = SeriesId,
        Name = "There's No Freaking Way I'll Be Your Lover! Unless...",
        ProviderIds = imdbId == null
            ? new Dictionary<string, string>()
            : new Dictionary<string, string> { ["Imdb"] = imdbId },
    };

    [Theory]
    [InlineData(null, "cinemeta")]
    [InlineData("", "cinemeta")]
    [InlineData("cinemeta", "cinemeta")]
    [InlineData("jellyfin", "jellyfin")]
    [InlineData("tvdb", "cinemeta")]
    public void NormalizeEpisodeListSource_DefaultsToCinemeta(string? source, string expected)
    {
        Assert.Equal(expected, AddonController.NormalizeEpisodeListSource(source));
    }

    [Fact]
    public void MapToMeta_UsesImdbIdByDefault()
    {
        var meta = AddonController.MapToMeta(Series("tt36592708"), StremioType.Series, "https://example.ts.net");

        Assert.Equal("tt36592708", meta.Id);
    }

    [Fact]
    public void MapToMeta_UseJellyfinId_IgnoresImdbId()
    {
        var meta = AddonController.MapToMeta(
            Series("tt36592708"), StremioType.Series, "https://example.ts.net", useJellyfinId: true);

        Assert.Equal($"jelliopp:{SeriesId}", meta.Id);
    }

    [Fact]
    public void MapToMeta_WithoutImdbId_UsesJellyfinId()
    {
        var meta = AddonController.MapToMeta(Series(null), StremioType.Series, "https://example.ts.net");

        Assert.Equal($"jelliopp:{SeriesId}", meta.Id);
    }

    [Fact]
    public void MapToMeta_UseJellyfinId_StillPassesTheImdbIdOn()
    {
        var with = AddonController.MapToMeta(Series("tt2321542"), StremioType.Series, "https://jf", useJellyfinId: true);
        var without = AddonController.MapToMeta(Series(null), StremioType.Series, "https://jf", useJellyfinId: true);

        Assert.Contains("\"imdb_id\":\"tt2321542\"", System.Text.Json.JsonSerializer.Serialize(with));
        Assert.DoesNotContain("imdb_id", System.Text.Json.JsonSerializer.Serialize(without));
    }

    [Theory]
    [InlineData("Continuing", null, "2012-")]
    [InlineData("Ended", null, "2012")]
    [InlineData(null, null, "2012")]
    [InlineData("Ended", 2012, "2012")]
    [InlineData("Ended", 2014, "2012-2014")]
    [InlineData(null, 2014, "2012-2014")]
    public void MapToMeta_YearsOfASeries(string? status, int? endYear, string expected)
    {
        var series = Series("tt2321542");
        series.PremiereDate = new DateTime(2012, 10, 4, 0, 0, 0, DateTimeKind.Utc);
        series.Status = status;
        series.EndDate = endYear is { } year ? new DateTime(year, 12, 20, 0, 0, 0, DateTimeKind.Utc) : null;

        Assert.Equal(expected, AddonController.MapToMeta(series, StremioType.Series, "https://jf").ReleaseInfo);
    }
}
