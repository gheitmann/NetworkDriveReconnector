# NetworkDriveReconnector for MediaPortal 1.39

## Original project

- Original repository: https://www.team-mediaportal.com/extensions/plugins/system-utilities/utilities/networkdrivereconnector
- Original author(s): FreakyJ
- Licence: GNU General Public License (per the original extension listing).
- This repository is an unofficial MediaPortal 1.39 port maintained by the
  Mediaportal-Plugin-Team. All credit for the original work remains with its authors.

A MediaPortal **process plugin** that reconnects mapped network drives when
MediaPortal starts (Windows often loses drive mappings after sleep/standby or
a logon with different credentials). For every configured drive it checks
whether the drive letter is still connected (`WNetGetConnection`) and, if not,
re-maps it with `WNetAddConnection2` (optional per-drive user and password).

This is a **clean-room rebuild** of the old plugin "Network Drive Reconnector"
0.5 (FreakyJ, 2012; source not available) for MediaPortal 1.39.

## Version and package

| Item | Value |
|---|---|
| Version | **0.5.999** |
| Package | `dist/NetworkDriveReconnector-0.5.999-MP139.mpe1` - 1 payload file, 8.247 B |
| Plugin | `%Plugins%\Process\NetworkDriveReconnector.dll` - AnyCPU, 13.312 B, .NET Framework 4.7.2 |

## Configuration

`%Config%\NetworkDriveReconnector.xml` (created/edited in the plugin's setup
dialog, *MediaPortal Configuration > Plugins > Network Drive Reconnector*):

```xml
<NetworkDriveReconnector>
  <Drive Letter="Z" Remote="\\nas\media" User="nas\user" Password="secret" />
  <Drive Letter="Y" Remote="\\server\share" User="" Password="" />
</NetworkDriveReconnector>
```

- `User`/`Password` empty = the Windows credentials of the MediaPortal process.
- The setup dialog shows one line per mapping: `LETTER=Remote;User;Password`,
  with **Save** and **Reconnect now** buttons.

## Runtime behaviour

`Start()` (called by the PluginManager at MediaPortal startup) logs
`NetworkDriveReconnector: starting (MediaPortal 1.39 rebuild 0.5.999)`, reads
the config and logs for every drive either
`drive X: is already connected` or
`reconnected X: -> \\server\share` / `reconnect X: -> \\server\share failed (error N)`
(Win32 error code of `WNetAddConnection2`). `ShowPlugin()` opens the setup dialog.

## Verification

| Check | Result |
|---|---|
| Build x64 / x86 (MSBuild, Build Tools 18) | 0 errors (4 / 6 warnings), AnyCPU 13.312 B |
| Client x64 | `Plugin: '...\Plugins\process\NetworkDriveReconnector.dll' / Version: 0.5.999.0`; `Begin starting 'NetworkDriveReconnector.NetworkDriveReconnectorPlugin'`; `starting (MediaPortal 1.39 rebuild 0.5.999)`; with a test mapping `Q=\\127.0.0.1\hermes_test`: `reconnect Q: -> \\127.0.0.1\hermes_test failed (error 67)` (ERROR_NETNAME_DELETED - expected for a nonexistent share), no exceptions |
| Client x86 | same log sequence |
| Package install (x64) | 2 files written; loads and starts from the package |

Not verified: a successful reconnect against an existing share (no share with
credentials was available on the test machine; the negative path proves the
Win32 call and logging work).

Origin: see `NOTICE.md`.
