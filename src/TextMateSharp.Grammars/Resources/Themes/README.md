# Themes

Where the bundled themes come from, and their licenses. Only the `.json` files are embedded in TextMateSharp.Grammars.

## Themes from VS Code

These come from [microsoft/vscode](https://github.com/microsoft/vscode), which is under the MIT license, below. VS Code credits the third-party themes some of them are based on, such as Monokai, Solarized, Kimbie and Tomorrow, in its [ThirdPartyNotices.txt](https://github.com/microsoft/vscode/blob/main/ThirdPartyNotices.txt).

| File | `ThemeName` | Source in microsoft/vscode |
| --- | --- | --- |
| `dark_vs.json` | `Dark` | [`extensions/theme-defaults/themes/dark_vs.json`](https://github.com/microsoft/vscode/blob/main/extensions/theme-defaults/themes/dark_vs.json) |
| `dark_plus.json` | `DarkPlus` | [`extensions/theme-defaults/themes/dark_plus.json`](https://github.com/microsoft/vscode/blob/main/extensions/theme-defaults/themes/dark_plus.json) |
| `light_vs.json` | `Light` | [`extensions/theme-defaults/themes/light_vs.json`](https://github.com/microsoft/vscode/blob/main/extensions/theme-defaults/themes/light_vs.json) |
| `light_plus.json` | `LightPlus` | [`extensions/theme-defaults/themes/light_plus.json`](https://github.com/microsoft/vscode/blob/main/extensions/theme-defaults/themes/light_plus.json) |
| `hc_black.json` | `HighContrastDark` | [`extensions/theme-defaults/themes/hc_black.json`](https://github.com/microsoft/vscode/blob/main/extensions/theme-defaults/themes/hc_black.json) |
| `hc_light.json` | `HighContrastLight` | [`extensions/theme-defaults/themes/hc_light.json`](https://github.com/microsoft/vscode/blob/main/extensions/theme-defaults/themes/hc_light.json) |
| `abyss-color-theme.json` | `Abbys` | [`extensions/theme-abyss`](https://github.com/microsoft/vscode/tree/main/extensions/theme-abyss) |
| `dimmed-monokai-color-theme.json` | `DimmedMonokai` | [`extensions/theme-monokai-dimmed`](https://github.com/microsoft/vscode/tree/main/extensions/theme-monokai-dimmed) |
| `kimbie-dark-color-theme.json` | `KimbieDark` | [`extensions/theme-kimbie-dark`](https://github.com/microsoft/vscode/tree/main/extensions/theme-kimbie-dark) |
| `monokai-color-theme.json` | `Monokai` | [`extensions/theme-monokai`](https://github.com/microsoft/vscode/tree/main/extensions/theme-monokai) |
| `quietlight-color-theme.json` | `QuietLight` | [`extensions/theme-quietlight`](https://github.com/microsoft/vscode/tree/main/extensions/theme-quietlight) |
| `Red-color-theme.json` | `Red` | [`extensions/theme-red`](https://github.com/microsoft/vscode/tree/main/extensions/theme-red) |
| `solarized-dark-color-theme.json` | `SolarizedDark` | [`extensions/theme-solarized-dark`](https://github.com/microsoft/vscode/tree/main/extensions/theme-solarized-dark) |
| `solarized-light-color-theme.json` | `SolarizedLight` | [`extensions/theme-solarized-light`](https://github.com/microsoft/vscode/tree/main/extensions/theme-solarized-light) |
| `tomorrow-night-blue-color-theme.json` | `TomorrowNightBlue` | [`extensions/theme-tomorrow-night-blue`](https://github.com/microsoft/vscode/tree/main/extensions/theme-tomorrow-night-blue) |

## Themes added in 2025

These six were added in May 2025, in [#87](https://github.com/danipen/TextMateSharp/pull/87), [#89](https://github.com/danipen/TextMateSharp/pull/89), [#91](https://github.com/danipen/TextMateSharp/pull/91), [#95](https://github.com/danipen/TextMateSharp/pull/95) and [#96](https://github.com/danipen/TextMateSharp/pull/96). They aren't copies of the themes they are named after: all six have the same layout, 203 lines with the same workbench colors and the same 19 token rules, filled in with each theme's colors, so there is no upstream file or commit they were taken from. Their colors come from these themes:

| File | `ThemeName` | Name in the file | Colors from | License |
| --- | --- | --- | --- | --- |
| `onedark-color-theme.json` | `OneDark` | OneDark | Atom's One Dark: [one-dark-syntax](https://github.com/atom/atom/tree/master/packages/one-dark-syntax) and [one-dark-ui](https://github.com/atom/atom/tree/master/packages/one-dark-ui). The same hex values are in [One Dark Pro](https://github.com/Binaryify/OneDark-Pro), its port to VS Code. | MIT |
| `atom-one-dark-color-theme.json` | `AtomOneDark` | One Dark | The same as `onedark-color-theme.json`, which it matches except for its name. | MIT |
| `atom-one-light-color-theme.json` | `AtomOneLight` | One Light | Atom's One Light: [one-light-syntax](https://github.com/atom/atom/tree/master/packages/one-light-syntax). | MIT |
| `dracula-color-theme.json` | `Dracula` | Dracula Official | Dracula's VS Code theme, [dracula/visual-studio-code](https://github.com/dracula/visual-studio-code), whose extension is named Dracula Theme Official; its terminal colors are that theme's. | MIT |
| `visual-studio-dark-theme.json` | `VisualStudioDark` | Visual Studio Dark | VS Code's Dark+, [`dark_plus.json`](https://github.com/microsoft/vscode/blob/main/extensions/theme-defaults/themes/dark_plus.json), whose token colors it uses. | MIT |
| `visual-studio-light-theme.json` | `VisualStudioLight` | Visual Studio Light | VS Code's Light+, [`light_plus.json`](https://github.com/microsoft/vscode/blob/main/extensions/theme-defaults/themes/light_plus.json), whose token colors it uses. | MIT |

Atom's repository, [atom/atom](https://github.com/atom/atom), is archived, so its `master` branch no longer changes.

## Licenses

### microsoft/vscode

From [`LICENSE.txt`](https://github.com/microsoft/vscode/blob/main/LICENSE.txt), for the themes from VS Code and for `visual-studio-dark-theme.json` and `visual-studio-light-theme.json`.

```text
MIT License

Copyright (c) 2015 - present Microsoft Corporation

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

### Atom: one-dark-syntax and one-light-syntax

From [`packages/one-dark-syntax/LICENSE.md`](https://github.com/atom/atom/blob/master/packages/one-dark-syntax/LICENSE.md) and [`packages/one-light-syntax/LICENSE.md`](https://github.com/atom/atom/blob/master/packages/one-light-syntax/LICENSE.md), which have the same text, for `onedark-color-theme.json`, `atom-one-dark-color-theme.json` and `atom-one-light-color-theme.json`.

```text
Copyright (c) 2016 GitHub Inc.

Permission is hereby granted, free of charge, to any person obtaining
a copy of this software and associated documentation files (the
"Software"), to deal in the Software without restriction, including
without limitation the rights to use, copy, modify, merge, publish,
distribute, sublicense, and/or sell copies of the Software, and to
permit persons to whom the Software is furnished to do so, subject to
the following conditions:

The above copyright notice and this permission notice shall be
included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
```

### Atom: one-dark-ui

From [`packages/one-dark-ui/LICENSE.md`](https://github.com/atom/atom/blob/master/packages/one-dark-ui/LICENSE.md), for `onedark-color-theme.json` and `atom-one-dark-color-theme.json`.

```text
Copyright (c) 2014 GitHub Inc.

Permission is hereby granted, free of charge, to any person obtaining
a copy of this software and associated documentation files (the
"Software"), to deal in the Software without restriction, including
without limitation the rights to use, copy, modify, merge, publish,
distribute, sublicense, and/or sell copies of the Software, and to
permit persons to whom the Software is furnished to do so, subject to
the following conditions:

The above copyright notice and this permission notice shall be
included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
```

### One Dark Pro

From [`LICENSE.txt`](https://github.com/Binaryify/OneDark-Pro/blob/master/LICENSE.txt), for `onedark-color-theme.json` and `atom-one-dark-color-theme.json`.

```text
The MIT License (MIT)

Copyright (c) 2013-2022 Binaryify

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in
all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
THE SOFTWARE.
```

### Dracula for Visual Studio Code

From [`LICENSE`](https://github.com/dracula/visual-studio-code/blob/main/LICENSE), for `dracula-color-theme.json`.

```text
The MIT License (MIT)

Copyright (c) 2016 Dracula Theme

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
