# OpenRA.Eluant — vendored Eluant with the UTF-8 fix

This directory contains the source of [OpenRA/Eluant](https://github.com/OpenRA/Eluant) (MIT),
taken from the `openra` branch that the `OpenRA-Eluant` NuGet package is built from
(package version 1.0.22), so that it can be built with the encoding fix described below.

`OpenRA.Game` references this project instead of the package's managed assembly. The package is
still referenced for its **native `lua51` binaries only** (`ExcludeAssets="compile;runtime"`),
so nothing else about the Lua setup changes.

## What was fixed

`LuaApi.cs` marshalled every string argument as `[MarshalAs(UnmanagedType.LPStr)]`, i.e. with the
**process ANSI codepage**, while `LuaString` converts .NET strings with **UTF-8**. The two
disagree for any non-ASCII text. The visible effects on a Chinese Windows (codepage 936):

* text inside a Lua chunk was silently corrupted (`print("中文")` logged `���Ĳ���`);
* some hanzi are two GBK bytes whose trail byte is a Lua metacharacter (`\`, `"`, `'`) — for
  example `乗` is `81 5C` — so the chunk no longer compiled at all and the Lua sandbox died with
  `unfinished string near '<eof>'`, ending the game.

The fix converts strings explicitly with `Encoding.UTF8` and passes an explicit byte length:

* `luaL_loadstring` / `luaL_loadbuffer` now hand the chunk to Lua as UTF-8 bytes
  (`LuaRuntime.LoadBuffer` also forwards the chunk name, so errors name the real script);
* `lua_getfield` / `lua_setfield` / `luaL_newmetatable` / `lua_typename` likewise use UTF-8.

## Updating

When `OpenRA-Eluant` is upgraded: re-copy the `Eluant/` folder from the matching revision of
<https://github.com/OpenRA/Eluant>, keep the `Utf8Z` conversions in `LuaApi.cs` applied, and bump
the package version in `OpenRA.Game.csproj`.
