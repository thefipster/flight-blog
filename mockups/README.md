# Flog mockups

Three mockups for the new flog, made for [#41](https://github.com/thefipster/flight-blog/issues/41). This branch is never
merged, and the code in it is thrown away later. Use the mockups for look, layout and behaviour only.

| Mockup | Status |
|---|---|
| `map.html` | **Chosen** |
| `logbook.html` | Not chosen |
| `journal.html` | Not chosen |

Nothing is taken over from Logbook or Journal.

## Open a mockup

Download the file and open it in a browser. Each file contains all its screens; `map.html` also loads satellite images
from Esri. Light and dark follow the system setting.

| Screen | Address |
|---|---|
| Home | `#/` |
| Flight log | `#/log` |
| Flight page, here leg 52 | `#/leg/52` |
| An early leg without screenshots, video or timeline | `#/leg/1` |
| World map | `#/map` |

## What is not real

- The landing replay doesn't play.
- Leg 52 has all its screenshots in reduced size. Other legs have one at most.
- Aircraft, Statistics and Airports are placeholders that only show their place in the navigation.
- Some place names were shortened by hand, such as "Glasgow" for "Paisley, Renfrewshire".

## Sources

The flight data and screenshots are the ones the flog shows. Coastlines and borders are from Natural Earth (public
domain). The fonts B612, Archivo and Literata are under the SIL Open Font License, and OpenLayers is under the BSD
2-Clause License.
