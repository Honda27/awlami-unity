# رخص الأصوات والتكستشرات — كله CC0 1.0

القاعدة: كل ملف هنا رخصته **CC0 صريحة** على صفحة مصدره. اللي كان CC-BY أو GPL اترفض ومش موجود هنا.

## نصوص الرخصة زي ما هي على المصدر

**OpenGameArt** — كل صفحة من الخمسة دي فيها حقل `License(s):` وقيمته **CC0**:
- https://opengameart.org/content/amb-rain-loop-1
- https://opengameart.org/content/amb-rain-loop-2
- https://opengameart.org/content/rain-gutter-loop
- https://opengameart.org/content/rain-long-thunder
- https://opengameart.org/content/storm-arwen-2022
- https://opengameart.org/content/windy-ambient-noise
- https://opengameart.org/content/wind-whoosh-loop
- https://opengameart.org/content/particle-pack-80-sprites
- https://opengameart.org/content/water-drop-particle

**Kenney Particle Pack** — `License.txt` جوّه الباكد نفسه:
> «License: (Creative Commons Zero, CC0) http://creativecommons.org/publicdomain/zero/1.0/ — You can use this content for personal, educational, and commercial purposes.»

**Poly Haven** — https://polyhaven.com/license :
> «Our assets are all licensed as CC0»

## اللي اترفض (مش CC0 — مرفوض ولو مجاني)
| الأصل | الرخصة | القرار |
|---|---|---|
| `thunder` | CC-BY 3.0 | مرفوض |
| `thunder-very-close-rain-01` | CC-BY 3.0 | مرفوض |
| `rain-and-thunder-loop` | CC-BY 3.0 | مرفوض |
| `thunder-lightning-ambience-field-recording` | CC-BY 4.0 | مرفوض |
| `thunder-rain-and-wind` | GPL 2.0 / 3.0 | مرفوض |
| `rain-on-window-loop` | CC0 + CC-BY 3.0/4.0 + OGA-BY | مرفوض — رخصة مختلطة |

## تعديلات اتعملت على الملفات (مسجّلة)
- `rain_heavy_loop.ogg`: الأصل OGG q4 بحجم 19.0 ميجا → أعيد ترميزه **q1** = 6.78 ميجا (نفس المدة 733 ثانية).
- `wind_loop.ogg`: الأصل 8.25 ميجا → **q2** = 1.91 ميجا.
- `thunder_02_storm.ogg`: الأصل FLAC 22.8 ميجا → **OGG q4** = 2.24 ميجا.
- `rain_gutter_loop.ogg`: الأصل MP3 → **OGG q5** = 1.14 ميجا.
- `dust_dirt_01/02.png`: كانوا palette (P) → اتحوّلوا **RGBA**.
- **5 تكستشرات من Kenney كانت أبيض على أسود بدون قناة شفافية** — ده بيدّي مربعات سودة في يونيتي. اتحوّلت: السطوع بقى قناة alpha والـRGB أبيض. النتيجة: `rain_trace_01` شفاف 68.4% · `rain_trace_03` 67.0% · `dust_dirt_01` 82.3% · `dust_dirt_02` 79.5% · `dust_smoke_04` 39.7%. اتفحصت بالعين مركّبة على خلفية ملوّنة.
- `raindrop_sprite_1/2.png`: **شيت 4×3** (12 قطرة 64×64 في صورة 256×192) — محتاج تقطيع في يونيتي.
- **مفيش ملف اتقص** — كل المدد زي المصدر بالظبط.
