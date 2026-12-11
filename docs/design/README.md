# Design

| Folder | What it is |
|---|---|
| `ui-kit/` | **The BeeSample UI Kit on Bootstrap 5.3.** `css/beesample-theme.css` is the theme to copy into `wwwroot/css/`. `index.html` shows every shared component and the app shell, including the parts the old app didn't have: environment badge and border, global search, breadcrumb, pager, footer, `dd-MMM-yyyy` dates. It becomes the `/Dev/UiKit` page. |
| `design-export/` | Static copy of the old Next.js BeeSample screens (fake data). The visual reference for every screen. Its `theme.css` is **not** used in the app. |

Fonts (Inter, Space Grotesk) are under the SIL Open Font License 1.1: add `OFL.txt` next to them in `wwwroot/fonts/` before release.
The logo JPGs are temporary until marketing provides SVG or transparent PNG versions.
