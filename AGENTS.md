# Notes for coding agents

Read the charter first: https://github.com/dadatuputi/tools/blob/main/charter/CHARTER.md

Known exception (C2, ZT8): reading more than 300 songs and private playlists uses Apple's undocumented web-player API.
The documented Apple Music API needs a paid developer membership. The README lists the risks.

The target framework is .NET 8 because Lidarr 3, which loads the library through the plugin, runs on it. Move on when
the plugin drops Lidarr 3.

## Names

Commit subjects and pull request titles follow [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/):
`type(scope): description`, at most 72 characters. The scope is optional. Mark a breaking change with `!` and a
`BREAKING CHANGE:` footer. Issue titles are plain sentences with no prefix. Nothing older is renamed.

Types: `feat` (new behaviour), `fix` (bug), `perf` (faster), `refactor` (same behaviour, new shape), `docs`, `test`,
`ci`, `build` (packaging and dependencies), `chore` (upkeep), `style` (formatting), `revert`.
