# Componentes de terceros

| Componente | Versión | Origen | Licencia | Archivo |
|---|---|---|---|---|
| WebView2, núcleo | 1.0.4443.33 | [NuGet, Microsoft](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4443.33) | Microsoft | `lib/Microsoft.Web.WebView2.Core.dll` |
| WebView2, ventanas | 1.0.4443.33 | El mismo paquete | Microsoft | `lib/Microsoft.Web.WebView2.WinForms.dll` |
| WebView2, cargador | 1.0.4443.33 | El mismo paquete | Microsoft | `lib/WebView2Loader.dll` |
| ical.js | 2.2.1 | [npm](https://www.npmjs.com/package/ical.js/v/2.2.1), `dist/ical.es5.min.cjs` | MPL 2.0 | `web/ical.js` |

`python componentes.py` los compara con los oficiales y avisa si hay una versión más nueva. Corre antes de armar cada versión: si un archivo no coincide, no se publica.

La versión de Ubuntu usa los paquetes del sistema, que actualiza Ubuntu.
