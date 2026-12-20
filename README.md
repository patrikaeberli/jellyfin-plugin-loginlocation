# Login nach Standort – Jellyfin-Plugin

Die Login-Seite zeigt nur die User des Standorts, von dem aus zugegriffen wird.
Beispiel: Familie A sieht auf ihrer Login-Seite nur ihre User, Familie B nur ihre.

Wirkt im Web und in den nativen Apps (Android TV / Swisscom-Box, Apple TV, Handy),
weil alle die Userliste vom Server (`/Users/Public`) holen und das Plugin genau diese Liste filtert.

> Kein Zugriffsschutz: „Manuelle Anmeldung“ mit Name und Passwort funktioniert weiterhin von überall.

## Installation

Dashboard → Plugins → Repositories → `+`:

```
https://raw.githubusercontent.com/patrikaeberli/jellyfin-plugin-loginlocation/main/manifest.json
```

Danach unter Katalog „Login nach Standort“ installieren und Jellyfin neu starten.

## Einstellungen

Dashboard → Plugins → Login nach Standort

- **Deine Adresse aus Sicht des Servers** – die Adresse, die du für deinen Standort einträgst.
- **Standort** – Name, Adressen (einzelne IP oder Netz, z.B. `100.64.0.3` oder `192.168.1.0/24`, mit Komma getrennt) und die User, die dort auf der Login-Seite erscheinen. Ein User darf an mehreren Standorten stehen.
- **Unbekannter Standort** – alle User zeigen (Standard) oder keine.

Solange kein Standort eingetragen ist, ändert das Plugin nichts.

## Wie der Standort erkannt wird

Massgebend ist die Adresse, von der die Verbindung beim Jellyfin-Server ankommt – bei einem
Reverse-Proxy pro Standort (z.B. nginx über Tailscale) also die Adresse dieses Proxys.
`X-Forwarded-For` wird bewusst ignoriert.

## Release

Tag `vX.Y.Z` pushen → GitHub Action baut das Zip, erstellt das Release und trägt die Version in `manifest.json` ein.
