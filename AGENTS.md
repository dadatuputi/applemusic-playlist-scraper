# Notes for coding agents

Read the charter first: https://github.com/dadatuputi/tools/blob/main/charter/CHARTER.md (past work reviewed: v1.3.0)

Known exception (C2, ZT8): reading more than 300 songs and private playlists uses Apple's undocumented web-player API.
The documented Apple Music API needs a paid developer membership. The README lists the risks. Tracked in #11.

The target framework is .NET 8 because Lidarr 3, which loads the library through the plugin, runs on it. Move on when
the plugin drops Lidarr 3.

## Names

Names of commits, pull requests and issues, and release version numbers, follow the shared standards: https://github.com/dadatuputi/tools/blob/main/STANDARDS.md

## Cleanup

| What | Removed by |
|---|---|
| Merged branches | The repository setting "Automatically delete head branches", which is on |
| Workflow artifacts | `retention-days` on every upload, 7 days |
