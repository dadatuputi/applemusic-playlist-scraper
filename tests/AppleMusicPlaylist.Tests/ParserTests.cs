namespace AppleMusicPlaylist.Tests;

public class PlaylistUrlTests
{
    [Theory]
    [InlineData("https://music.apple.com/us/playlist/favorite-songs/pl.u-EXAMPLE12345", "us", "pl.u-EXAMPLE12345")]
    [InlineData("https://music.apple.com/gb/playlist/pl.f4d106fed2bd41149aaacabb233eb5eb?l=en", "gb", "pl.f4d106fed2bd41149aaacabb233eb5eb")]
    [InlineData("  https://MUSIC.apple.com/US/playlist/x/pl.abc  ", "us", "pl.abc")]
    [InlineData("https://embed.music.apple.com/us/playlist/x/pl.abc", "us", "pl.abc")]
    public void Parses_valid_urls(string url, string sf, string id)
    {
        Assert.True(PlaylistUrl.TryParse(url, out var s, out var i));
        Assert.Equal(sf, s);
        Assert.Equal(id, i);
    }

    [Theory]
    [InlineData("")]
    [InlineData("https://music.apple.com/us/album/x/123")]
    [InlineData("https://example.com/us/playlist/x/pl.abc")]
    public void Rejects_other_urls(string url) => Assert.False(PlaylistUrl.TryParse(url, out _, out _));
}

public class PageParserTests
{
    [Fact]
    public void Synthetic_server_data_yields_songs_header_and_next()
    {
        var page = PageParser.ParseServerData(Fixture.Read("synthetic-server-data.json"));

        Assert.Equal("Synthetic Playlist", page.Name);
        Assert.Equal("Test Curator", page.Curator);
        Assert.Equal(299, page.Tracks.Count); // 300 items, one music video skipped
        Assert.Equal(new PlaylistTrack("Song 1", "Artist 1", "Album 1"), page.Tracks[0]);
        Assert.Null(page.Tracks.Single(t => t.Title == "Song 5").AlbumName);
        Assert.DoesNotContain(page.Tracks, t => t.Title == "Song 10" || t.Title == "Other Playlist");
        Assert.Equal("/v1/catalog/us/playlists/pl.synthetic/tracks?l=en-US&offset=300", page.NextPath);
    }

    [Fact]
    public void ParsePage_reads_html()
    {
        var page = PageParser.ParsePage(Fixture.WrapPage(Fixture.Read("synthetic-server-data.json")));
        Assert.Equal("Synthetic Playlist", page.Name);
        Assert.Equal(299, page.Tracks.Count);
    }

    [Fact]
    public void ParsePage_without_server_data_throws()
    {
        Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParsePage("<html><body>nope</body></html>"));
    }

    [Theory]
    [InlineData("\"contentDescriptor\"", "\"renamedDescriptor\"")]
    [InlineData("\"title\"", "\"renamedTitle\"")]
    public void Changed_page_format_throws_instead_of_reading_as_empty(string from, string to)
    {
        var json = Fixture.Read("synthetic-server-data.json").Replace(from, to);
        Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParseServerData(json));
    }

    [Fact]
    public void Playlist_of_only_music_videos_reads_as_empty()
    {
        var json = Fixture.Read("synthetic-server-data.json").Replace("\"song\"", "\"musicVideo\"");
        Assert.Empty(PageParser.ParseServerData(json).Tracks);
    }

    [Fact]
    public void Playlist_that_says_it_is_empty_reads_as_empty()
    {
        const string page = """{"sections":[{"id":"playlist-detail-header-section","items":[{"title":"New","trackCount":COUNT}]}]}""";
        Assert.Empty(PageParser.ParseServerData(page.Replace("COUNT", "0")).Tracks);
        Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParseServerData(page.Replace("COUNT", "12")));

        var suggestions = page.Replace("COUNT", "0").Replace("}]}]}", """}]},{"id":"suggested","items":[{"title":"S","artistName":"A","contentDescriptor":{"kind":"song"}}]}]}""");
        Assert.Empty(PageParser.ParseServerData(suggestions).Tracks);
        // The songs of another page, or of a playlist whose list has a new name.
        Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParseServerData(suggestions.Replace("0}", "12}")));
        Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParseServerData("""{"sections":[{"id":"suggested","items":[{"title":"S","artistName":"A","contentDescriptor":{"kind":"song"}}]}]}"""));
    }

    [Fact]
    public void Collaborator_without_a_name_falls_back_to_the_combined_name()
    {
        const string page = """
            {"sections":[{"id":"track-list - x","items":[{"title":"S","artistName":"A, B & C","contentDescriptor":{"kind":"song"},
             "subtitleLinks":[{"title":"A"},{"title":"B"},{}]}]}]}
            """;
        Assert.Null(PageParser.ParseServerData(page).Tracks[0].Artists);
    }

    [Theory]
    [InlineData("<html>error</html>")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{}")]
    public void Unexpected_api_answers_throw_scrape_exception(string body)
    {
        Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParseTracksApi(body));
        Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParseLibraryPlaylists(body));
    }

    [Fact]
    public void Tracks_api_reads_each_artist_of_a_collaboration()
    {
        static string Song(string artistName, string artists) =>
            """{"data":[{"type":"songs","attributes":{"name":"S","artistName":"NAME"},"relationships":{"artists":{"data":[LIST]}}}]}"""
                .Replace("NAME", artistName).Replace("LIST", artists);
        const string a = """{"attributes":{"name":"A"}}""", b = """{"attributes":{"name":"B"}}""";

        Assert.Equal(new[] { "A", "B" }, PageParser.ParseTracksApi(Song("A & B", $"{a},{b}")).Tracks[0].Artists);
        Assert.Null(PageParser.ParseTracksApi(Song("A", a)).Tracks[0].Artists);
        Assert.Null(PageParser.ParseTracksApi(Song("A & B & C", a + "," + b + """,{"id":"3"}""")).Tracks[0].Artists);
    }

    [Fact]
    public void Tracks_api_with_unreadable_songs_throws()
    {
        Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParseTracksApi("""{"data":[{"type":"songs","attributes":{"title":"S"}}]}"""));
        Assert.Empty(PageParser.ParseTracksApi("""{"data":[{"type":"music-videos","attributes":{"name":"V"}}]}""").Tracks);
        Assert.Empty(PageParser.ParseTracksApi("""{"data":[]}""").Tracks);
        Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParseTracksApi("""{"data":[{"type":"library-tracks","attributes":{"name":"S","artistName":"A"}}]}"""));
        Assert.Equal("S", PageParser.ParseTracksApi("""{"data":[{"type":"songs","attributes":{"name":"\ud83d","artistName":"A"}},{"type":"songs","attributes":{"name":"S","artistName":"A"}}]}""").Tracks.Single().Title);
        Assert.Empty(PageParser.ParseTracksApi("""{"data":[{"id":"1","type":"songs"}]}""").Tracks); // no longer on Apple Music
        Assert.Empty(PageParser.ParseTracksApi("""{"data":[{"type":"songs","attributes":{"name":"S","artistName":""}}]}""").Tracks);
        Assert.Empty(PageParser.ParseTracksApi("""{"data":[{"type":"library-songs","attributes":{"name":"Own upload"}}]}""").Tracks);
        Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParseTracksApi("""{"data":[{"type":"library-songs","attributes":{"title":"S"}}]}"""));
    }

    [Theory]
    [InlineData(1, 9, "", "", true)]
    [InlineData(9, 1, null, "A", true)]
    [InlineData(1, 9, null, "A", false)]
    [InlineData(1, 9, "S", null, false)]
    public void Mostly_unreadable_songs_mean_that_the_format_changed(int good, int bad, string? title, string? artist, bool ok)
    {
        // A null is left out of the JSON.
        static string Field(string name, string? value) => value is null ? "" : $",\"{name}\":\"{value}\"";
        string List(Func<string?, string?, string> song) =>
            string.Join(",", Enumerable.Repeat(song("S", "A"), good).Concat(Enumerable.Repeat(song(title, artist), bad)));
        var api = "{\"data\":[" + List((t, a) => "{\"type\":\"songs\",\"attributes\":{\"url\":\"u\"" + Field("name", t) + Field("artistName", a) + "}}") + "]}";
        var page = "{\"sections\":[{\"id\":\"track-list - x\",\"items\":["
            + List((t, a) => "{\"contentDescriptor\":{\"kind\":\"song\"}" + Field("title", t) + Field("artistName", a) + "}") + "]}]}";

        if (ok)
        {
            Assert.Equal(good, PageParser.ParseTracksApi(api).Tracks.Count);
            Assert.Equal(good, PageParser.ParseServerData(page).Tracks.Count);
        }
        else
        {
            Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParseTracksApi(api));
            Assert.Throws<AppleMusicScrapeException>(() => PageParser.ParseServerData(page));
        }
    }

    [Fact]
    public void Tracks_api_page_parses_songs_and_next()
    {
        var page = PageParser.ParseTracksApi(Fixture.Read("synthetic-api-300.json"));
        Assert.Equal(100, page.Tracks.Count);
        Assert.Equal(new PlaylistTrack("Paged 300", "Artist 0", "Album 0"), page.Tracks[0]);
        Assert.Equal("/v1/catalog/us/playlists/pl.synthetic/tracks?offset=400", page.NextPath);

        var last = PageParser.ParseTracksApi(Fixture.Read("synthetic-api-400.json"));
        Assert.Equal(13, last.Tracks.Count);
        Assert.Null(last.NextPath);
    }

    [Fact]
    public void Finds_bundle_path()
    {
        Assert.Equal("/assets/index~abc123.js", PageParser.FindBundlePath(Fixture.WrapPage("{}")));
        Assert.Null(PageParser.FindBundlePath("<html></html>"));
    }

    [Fact]
    public void Finds_unexpired_web_play_token()
    {
        var now = DateTimeOffset.UtcNow;
        var expired = Fixture.FakeJwt("WebPlayKid", "AMPWebPlay", now.AddDays(-1));
        var other = Fixture.FakeJwt("OtherKid", "SomeoneElse", now.AddDays(30));
        var good = Fixture.FakeJwt("WebPlayKid", "AMPWebPlay", now.AddDays(30));
        var milliseconds = Fixture.FakeJwt("OtherKid", "SomeoneElse", now).Split('.');
        milliseconds[1] = Convert.ToBase64String("""{"exp":1790000000000000}"""u8).TrimEnd('=');
        var js = $"var z=\"{string.Join('.', milliseconds)}\";var a=\"{expired}\";var b='{other}';const c=\"{good}\";";

        Assert.Equal(good, PageParser.FindWebPlayToken(js, now));
        Assert.Null(PageParser.FindWebPlayToken($"x=\"{expired}\";y=\"{other}\"", now));
    }

    [Fact]
    public void Falls_back_to_issuer_when_kid_differs()
    {
        var now = DateTimeOffset.UtcNow;
        var byIss = Fixture.FakeJwt("NewKid", "AMPWebPlay", now.AddDays(30));
        Assert.Equal(byIss, PageParser.FindWebPlayToken($"t=\"{byIss}\"", now));
    }
}
