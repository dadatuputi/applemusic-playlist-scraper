namespace AppleMusicPlaylist;

/// <summary>One song in an Apple Music playlist.</summary>
/// <param name="Title">Song title.</param>
/// <param name="ArtistName">Apple's display artist; a duet reads "A &amp; B".</param>
/// <param name="AlbumName">Album title, or null if Apple gives none.</param>
/// <param name="AlbumArtistName">
/// The album's artist when known. Only songs read through the paging API (past the first 300) have it;
/// songs from the HTML page leave it null. Use <c>AlbumArtistName ?? ArtistName</c> for album lookups.
/// </param>
public sealed record PlaylistTrack(string Title, string ArtistName, string? AlbumName, string? AlbumArtistName = null)
{
    /// <summary>
    /// The credited artists of a collaboration, one by one ("A", "B" when <see cref="ArtistName"/> is
    /// "A &amp; B"). Null for a single artist, and when Apple gives only the combined name (library playlists).
    /// Record equality compares this list by reference.
    /// </summary>
    public IReadOnlyList<string>? Artists { get; init; }
}

/// <summary>Why a playlist has more tracks than were returned.</summary>
public enum TruncationCause
{
    /// <summary>The playlist was read to its end.</summary>
    None = 0,

    /// <summary><see cref="AppleMusicPlaylistOptions.FetchAllPages"/> is off.</summary>
    PagingDisabled,

    /// <summary><see cref="AppleMusicPlaylistOptions.MaxTracks"/> was reached.</summary>
    MaxTracks,

    /// <summary>Reading past the first page failed. Trying again may give the whole playlist.</summary>
    ReadFailed,
}

/// <summary>A public Apple Music playlist as read from music.apple.com.</summary>
public sealed record Playlist
{
    /// <summary>Playlist id, e.g. <c>pl.u-EXAMPLE12345</c> or <c>pl.f4d1...</c>.</summary>
    public required string Id { get; init; }

    /// <summary>Two-letter storefront from the URL, e.g. <c>us</c>.</summary>
    public required string Storefront { get; init; }

    public required string Name { get; init; }

    /// <summary>Curator or owner name when the page exposes one.</summary>
    public string? Curator { get; init; }

    public required string Url { get; init; }

    /// <summary>
    /// Songs in playlist order. Left out without notice: music videos, songs Apple no longer offers, and those without a
    /// title or an artist, such as some of the user's own uploads.
    /// </summary>
    public required IReadOnlyList<PlaylistTrack> Tracks { get; init; }

    /// <summary>
    /// Why the playlist has more tracks than were returned. The page holds only 300; reading past that
    /// can fail, be disabled, or hit <see cref="AppleMusicPlaylistOptions.MaxTracks"/>.
    /// </summary>
    public TruncationCause TruncationCause { get; init; }

    /// <summary>True when the playlist has more tracks than were returned.</summary>
    public bool Truncated => TruncationCause != TruncationCause.None;

    /// <summary><see cref="TruncationCause"/> in words, with the error if there was one; null when not truncated.</summary>
    public string? TruncationReason { get; init; }
}

public sealed class AppleMusicPlaylistOptions
{
    /// <summary>Read past the first 300 tracks with Apple's web-player API. Default true.</summary>
    public bool FetchAllPages { get; set; } = true;

    /// <summary>Hard stop on track count. Default 5000.</summary>
    public int MaxTracks { get; set; } = 5000;

    /// <summary>Page size for the paging API (Apple allows up to 100). Default 100.</summary>
    public int PageSize { get; set; } = 100;

    /// <summary>Browser-like User-Agent; music.apple.com serves the full page only to browsers.</summary>
    public string UserAgent { get; set; } =
        "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36";

    /// <summary>Language passed to the API as <c>l=</c>. Default en-US.</summary>
    public string Language { get; set; } = "en-US";
}

/// <summary>A playlist in the signed-in user's own library (id like <c>p.xxxx</c>).</summary>
public sealed record LibraryPlaylist(string Id, string Name);

/// <summary>
/// Thrown when Apple rejects the Music User Token (HTTP 401 or 403), usually because it expired.
/// The message never contains the token.
/// </summary>
public sealed class AppleMusicAuthException : Exception
{
    public AppleMusicAuthException(string message) : base(message) { }
}

/// <summary>Thrown when the page or API no longer has the shape this library expects.</summary>
public sealed class AppleMusicScrapeException : Exception
{
    public AppleMusicScrapeException(string message, Exception? inner = null) : base(message, inner) { }
}
